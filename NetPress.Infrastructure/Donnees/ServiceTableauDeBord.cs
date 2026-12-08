// Importe Entity Framework Core (AsNoTracking, CountAsync, SumAsync, ToListAsync, ToDictionaryAsync).
using Microsoft.EntityFrameworkCore;

// Importe le contrat ITableauDeBordService et les types d'indicateurs de la couche Application.
using NetPress.Application.TableauDeBord;

// Importe les énumérations du domaine (StatutCommande, StatutsPaiement).
using NetPress.Domain.Enums;

// Importe NetPressDbContext.
using NetPress.Infrastructure.Data;

// Définit l'espace de noms dans NetPress.Infrastructure.Donnees.
namespace NetPress.Infrastructure.Donnees;

/// <summary>Calcule les indicateurs du tableau de bord à partir des commandes, paiements et clients.</summary>
// sealed : empêche l'héritage de cette classe ; : ITableauDeBordService : implémente l'interface du contrat.
public sealed class ServiceTableauDeBord : ITableauDeBordService
{
    // Champ privé en lecture seule contenant le contexte EF Core de la requête courante (encapsulation).
    private readonly NetPressDbContext _contexte;

    /// <summary>Reçoit le contexte de données de la requête en cours.</summary>
    public ServiceTableauDeBord(NetPressDbContext contexte)
    {
        // Vérifie que contexte n'est pas null ; ?? = opérateur de coalescence nulle.
        _contexte = contexte ?? throw new ArgumentNullException(nameof(contexte));
    }

    /// <summary>Calcule les revenus confirmés, retards, impayés, clients par période et services populaires.</summary>
    // async Task<...> : méthode asynchrone ; CancellationToken : permet d'annuler l'opération si besoin.
    public async Task<IndicateursTableauDeBord> ObtenirIndicateursAsync(
        DateTime maintenantUtc,
        CancellationToken cancellationToken = default)
    {
        // Normalise l'instant de référence en UTC pour éviter toute ambiguïté de fuseau horaire.
        DateTime referenceUtc = maintenantUtc.Kind == DateTimeKind.Unspecified
            ? DateTime.SpecifyKind(maintenantUtc, DateTimeKind.Utc)
            : maintenantUtc.ToUniversalTime();

        // Début de la journée UTC de référence (00:00:00).
        DateTime debutJour = referenceUtc.Date;

        // Premier jour du mois UTC en cours à 00:00:00.
        DateTime debutMois = new(referenceUtc.Year, referenceUtc.Month, 1, 0, 0, 0, DateTimeKind.Utc);

        // Début de la fenêtre de 7 jours pour le graphique (aujourd'hui inclus + 6 jours précédents).
        DateTime debutGraphique = debutJour.AddDays(-6);

        // Requête filtrant uniquement les paiements confirmés ; AsNoTracking() évite le suivi inutile des entités.
        var paiementsConfirmes = _contexte.Paiements.AsNoTracking()
            .Where(p => p.StatutConfirmation == StatutsPaiement.Confirme);

        // Chiffre d'affaires du jour en FCFA (long? pour éviter le dépassement et gérer la somme vide -> ?? 0).
        long chiffreAffairesJour = await paiementsConfirmes
            .Where(p => p.DatePaiement >= debutJour && p.DatePaiement < debutJour.AddDays(1))
            .SumAsync(p => (long?)p.Montant, cancellationToken) ?? 0;

        // Chiffre d'affaires du mois en cours en FCFA.
        long chiffreAffairesMois = await paiementsConfirmes
            .Where(p => p.DatePaiement >= debutMois && p.DatePaiement <= referenceUtc)
            .SumAsync(p => (long?)p.Montant, cancellationToken) ?? 0;

        // Nombre de commandes non livrées dont la date prévue est dépassée.
        int commandesEnRetard = await _contexte.Commandes.AsNoTracking()
            .CountAsync(c => c.Statut != StatutCommande.Livre && c.DateLivraisonPrevue < referenceUtc, cancellationToken);

        // Nombre total de commandes non encore livrées.
        int commandesEnCours = await _contexte.Commandes.AsNoTracking()
            .CountAsync(c => c.Statut != StatutCommande.Livre, cancellationToken);

        // Nombre total de clients enregistrés.
        int nombreClients = await _contexte.Clients.AsNoTracking()
            .CountAsync(cancellationToken);

        // Charge uniquement Id et TotalNet (Total - Remise) de chaque commande pour calculer les impayés.
        var soldesCommandes = await _contexte.Commandes.AsNoTracking()
            .Select(c => new { c.Id, TotalNet = Math.Max(0, c.Total - c.Remise) })
            .ToListAsync(cancellationToken);

        // Regroupe les paiements confirmés par CommandeId et les convertit en dictionnaire.
        var paiementsParCommande = await paiementsConfirmes
            .GroupBy(p => p.CommandeId)
            .Select(g => new { CommandeId = g.Key, Montant = g.Sum(p => p.Montant) })
            .ToDictionaryAsync(l => l.CommandeId, l => l.Montant, cancellationToken);

        // Somme des soldes restants par commande, bornée à 0 minimum avec Math.Max.
        long montantImpaye = soldesCommandes.Sum(c =>
            Math.Max(0, c.TotalNet - paiementsParCommande.GetValueOrDefault(c.Id)));

        // Récupère les paiements confirmés sur les 7 derniers jours pour construire la courbe journalière.
        var paiementsGraphique = await paiementsConfirmes
            .Where(p => p.DatePaiement >= debutGraphique && p.DatePaiement < debutJour.AddDays(1))
            .Select(p => new { p.DatePaiement, p.Montant })
            .ToListAsync(cancellationToken);

        // Construit les 7 points de revenus journaliers (DateOnly + somme des paiements du jour).
        PointRevenuJournalier[] revenusParJour = Enumerable.Range(0, 7)
            .Select(i => DateOnly.FromDateTime(debutGraphique.AddDays(i)))
            .Select(date => new PointRevenuJournalier(
                date,
                paiementsGraphique
                    .Where(p => DateOnly.FromDateTime(p.DatePaiement) == date)
                    .Sum(p => p.Montant)))
            .ToArray();

        // Top 5 des services triés par quantité totale commandée décroissante.
        var servicesPopulaires = await _contexte.ArticlesCommande.AsNoTracking()
            .GroupBy(article => article.Service.Nom)
            .Select(g => new ServicePopulaire(g.Key, g.Sum(article => article.Quantite)))
            .OrderByDescending(service => service.Quantite)
            .Take(5)
            .ToListAsync(cancellationToken);

        // Construit et retourne l'objet IndicateursTableauDeBord attendu par ITableauDeBordService.
        return new IndicateursTableauDeBord(
            chiffreAffairesJour,
            chiffreAffairesMois,
            montantImpaye,
            commandesEnRetard,
            commandesEnCours,
            nombreClients,
            revenusParJour,
            servicesPopulaires);
    }
}