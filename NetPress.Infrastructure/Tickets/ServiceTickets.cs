using Microsoft.EntityFrameworkCore;
using NetPress.Application.Tickets;
using NetPress.Domain.Entities;
using NetPress.Domain.Enums;
using NetPress.Infrastructure.Data;

namespace NetPress.Infrastructure.Tickets;

/// <summary>Retrouve les commandes liées aux tickets et calcule leur solde restant.</summary>
public sealed class ServiceTickets : IServiceTickets
{
    private readonly NetPressDbContext _contexte;

    /// <summary>Reçoit le contexte EF Core pour lire les commandes enregistrées.</summary>
    public ServiceTickets(NetPressDbContext contexte)
    {
        _contexte = contexte ?? throw new ArgumentNullException(nameof(contexte));
    }

    /// <summary>Recherche le numéro exact saisi par le lecteur de QR code.</summary>
    public async Task<TicketCommande?> RechercherAsync(string numeroCommande, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(numeroCommande))
            return null;

        string numero = numeroCommande.Trim().ToUpperInvariant();
        Commande? commande = await BaseRequete()
            .FirstOrDefaultAsync(c => c.Numero == numero, cancellationToken);

        return commande is null ? null : Convertir(commande);
    }

    /// <summary>Retourne une liste bornée des dépôts récents pour retrouver un ticket sans scanner.</summary>
    public async Task<IReadOnlyList<TicketCommande>> ListerRecentsAsync(int nombre = 25, CancellationToken cancellationToken = default)
    {
        int limite = Math.Clamp(nombre, 1, 100);
        List<Commande> commandes = await BaseRequete()
            .OrderByDescending(c => c.DateDepot)
            .Take(limite)
            .ToListAsync(cancellationToken);

        return commandes.Select(Convertir).ToArray();
    }

    /// <summary>Charge le client et les paiements nécessaires à la fiche ticket.</summary>
    private IQueryable<Commande> BaseRequete() =>
        _contexte.Commandes.AsNoTracking()
            .Include(c => c.Client)
            .Include(c => c.Paiements);

    /// <summary>Transforme l'entité en ticket et ne soustrait que les paiements confirmés.</summary>
    private static TicketCommande Convertir(Commande commande)
    {
        long paiementsConfirmes = commande.Paiements
            .Where(p => p.StatutConfirmation == StatutsPaiement.Confirme)
            .Sum(p => p.Montant);
        long restant = Math.Max(0, commande.Total - commande.Remise - paiementsConfirmes);
        string nomClient = $"{commande.Client.Prenom} {commande.Client.Nom}".Trim();

        return new TicketCommande(
            commande.Id,
            commande.Numero,
            nomClient,
            commande.DateDepot,
            commande.DateLivraisonPrevue,
            commande.Statut.ToString(),
            restant,
            GenerateurQrCode.CreerSvg(commande.Numero));
    }
}