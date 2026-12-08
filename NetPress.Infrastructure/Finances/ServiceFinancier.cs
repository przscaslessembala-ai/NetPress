// Importe Entity Framework Core pour les requêtes asynchrones (AsNoTracking, Where, GroupBy, ToDictionaryAsync, SumAsync, AnyAsync, SaveChangesAsync).
using Microsoft.EntityFrameworkCore;

// Importe les modèles et contrats financiers de la couche Application (IServiceFinancier, RapportFinancier, EmployeFinancier, NouvelleDepenseFinanciere).
using NetPress.Application.Finances;

// Importe les entités du domaine (Depense, Employe).
using NetPress.Domain.Entities;

// Importe les énumérations du domaine (TypeDepense, StatutsPaiement).
using NetPress.Domain.Enums;

// Importe le contexte de base de données EF Core de l'infrastructure.
using NetPress.Infrastructure.Data;

// Déclare le namespace 'NetPress.Infrastructure.Finances' : regroupe l'implémentation financière de l'infrastructure.
namespace NetPress.Infrastructure.Finances;

/// <summary>Lit les recettes et dépenses et enregistre les mouvements financiers NetPress.</summary>
// 'sealed' empêche l'héritage de la classe ; ': IServiceFinancier' implémente le contrat financier de la couche Application.
public sealed class ServiceFinancier : IServiceFinancier
{
    // Champ privé en lecture seule '_contexte' : conserve la référence au NetPressDbContext de la requête courante.
    private readonly NetPressDbContext _contexte;

    /// <summary>Reçoit le contexte EF Core associé à la requête actuelle.</summary>
    public ServiceFinancier(NetPressDbContext contexte)
    {
        // Vérifie que 'contexte' n'est pas null et lève 'ArgumentNullException' le cas échéant.
        _contexte = contexte ?? throw new ArgumentNullException(nameof(contexte));
    }

    /// <summary>Regroupe les paiements confirmés, les dépenses et la masse salariale de la période.</summary>
    public async Task<RapportFinancier> ObtenirRapportAsync(DateOnly debut, DateOnly fin, CancellationToken cancellationToken = default)
    {
        // Vérifie que la période est valide (fin >= debut et durée inférieure ou égale à 366 jours).
        ValiderPeriode(debut, fin);

        // Convertit 'debut' en début de journée UTC (00:00:00) et 'fin' en borne supérieure exclusive (lendemain 00:00:00 UTC).
        DateTime dateDebut = debut.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        DateTime dateFinExclusive = fin.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

        // Calcule la somme des paiements confirmés sur la période en FCFA (0 si aucun paiement).
        long recettes = await _contexte.Paiements.AsNoTracking()
            .Where(p => p.StatutConfirmation == StatutsPaiement.Confirme
                && p.DatePaiement >= dateDebut && p.DatePaiement < dateFinExclusive)
            .SumAsync(p => (long?)p.Montant, cancellationToken) ?? 0;

        // Regroupe les dépenses de la période par TypeDepense dans un dictionnaire pour un accès rapide.
        var depensesParType = await _contexte.Depenses.AsNoTracking()
            .Where(d => d.Date >= dateDebut && d.Date < dateFinExclusive)
            .GroupBy(d => d.Type)
            .Select(g => new { Type = g.Key, Montant = g.Sum(d => d.Montant) })
            .ToDictionaryAsync(ligne => ligne.Type, ligne => ligne.Montant, cancellationToken);

        // Charge la liste des employés actifs triée par nom puis prénom.
        var employesEntites = await _contexte.Employes.AsNoTracking()
            .Where(e => e.Actif)
            .OrderBy(e => e.Nom)
            .ThenBy(e => e.Prenom)
            .ToListAsync(cancellationToken);

        // Projette les entités Employe actives vers des enregistrements EmployeFinancier.
        var employes = employesEntites
            .Select(e => new EmployeFinancier(e.Id, $"{e.Prenom} {e.Nom}".Trim(), e.Salaire))
            .ToArray();

        // Fonction locale retournant le montant total enregistré pour un TypeDepense donné (0 par défaut).
        long Montant(TypeDepense type) => depensesParType.GetValueOrDefault(type);

        // Construit et retourne le rapport financier complet de la période.
        return new RapportFinancier(
            debut,
            fin,
            recettes,
            Montant(TypeDepense.Salaire),
            Montant(TypeDepense.Prime),
            Montant(TypeDepense.Avance),
            Montant(TypeDepense.Depense),
            employes.Sum(e => e.SalaireMensuel),
            employes);
    }

    /// <summary>Valide puis conserve une dépense avec son employé et sa date en UTC.</summary>
    public async Task AjouterDepenseAsync(NouvelleDepenseFinanciere demande, CancellationToken cancellationToken = default)
    {
        // Vérifie que la demande n'est pas null.
        ArgumentNullException.ThrowIfNull(demande);

        // Vérifie que le montant saisi est strictement positif.
        if (demande.Montant <= 0)
            throw new ArgumentOutOfRangeException(nameof(demande), "Le montant doit être supérieur à zéro.");

        // Vérifie qu'un libellé non vide est fourni.
        if (string.IsNullOrWhiteSpace(demande.Libelle))
            throw new ArgumentException("Le libellé de l'opération est obligatoire.", nameof(demande));

        // Détermine si l'opération concerne un versement individuel à un employé.
        bool estVersementEmploye = demande.Type is TypeDepense.Salaire or TypeDepense.Prime or TypeDepense.Avance;

        if (estVersementEmploye && demande.EmployeId is null)
            throw new ArgumentException("Sélectionne un employé pour un salaire, une prime ou une avance.", nameof(demande));

        if (!estVersementEmploye && demande.EmployeId is not null)
            throw new ArgumentException("Une dépense du pressing ne doit pas être associée à un employé.", nameof(demande));

        // Vérifie que l'employé référencé existe et est toujours actif.
        if (demande.EmployeId is int employeId
            && !await _contexte.Employes.AnyAsync(e => e.Id == employeId && e.Actif, cancellationToken))
            throw new ArgumentException("L'employé sélectionné n'existe pas ou est désactivé.", nameof(demande));

        // Ajoute la nouvelle entité Depense au contexte EF Core.
        _contexte.Depenses.Add(new Depense
        {
            Type = demande.Type,
            Libelle = demande.Libelle.Trim(),
            EmployeId = demande.EmployeId,
            Montant = demande.Montant,
            Date = DateTime.SpecifyKind(demande.DateUtc, DateTimeKind.Utc)
        });

        // Persiste l'opération en base de données.
        await _contexte.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Crée le rapport demandé dans un PDF prêt à télécharger.</summary>
    public async Task<byte[]> GenererRapportPdfAsync(DateOnly debut, DateOnly fin, CancellationToken cancellationToken = default)
    {
        // Récupère les données du rapport puis délègue la construction du PDF à GenerateurRapportPdf.
        RapportFinancier rapport = await ObtenirRapportAsync(debut, fin, cancellationToken);
        return GenerateurRapportPdf.Generer(rapport);
    }

    /// <summary>Empêche les périodes inversées ou trop longues de charger inutilement la base.</summary>
    private static void ValiderPeriode(DateOnly debut, DateOnly fin)
    {
        if (fin < debut)
            throw new ArgumentException("La fin de la période doit être postérieure au début.");

        if (fin.DayNumber - debut.DayNumber > 366)
            throw new ArgumentException("La période d'un rapport ne peut pas dépasser un an.");
    }
}