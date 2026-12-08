using Microsoft.EntityFrameworkCore;
using NetPress.Application.Abstractions;
using NetPress.Application.Email;
using NetPress.Shared.Dtos;

namespace NetPress.Application.Facturation;

public interface IImpayeService
{
    Task<List<ImpayeDto>> ListerAsync();
    Task<List<SoldeClientDto>> RapportParClientAsync();
    Task<bool> EnvoyerRappelAsync(int commandeId);
}

public class ImpayeService : IImpayeService
{
    private readonly INetPressDbContext _db;
    private readonly INotificationEmailService _emails;

    public ImpayeService(INetPressDbContext db, INotificationEmailService emails)
    {
        _db = db;
        _emails = emails;
    }

    public static string Tranche(int jours) => jours <= 7 ? "0-7 j" : jours <= 30 ? "8-30 j" : "30+ j";

    public async Task<List<ImpayeDto>> ListerAsync()
    {
        var commandes = await _db.Commandes
            .Include(c => c.Client)
            .Include(c => c.Paiements)
            .ToListAsync();

        return commandes
            .Select(c =>
            {
                long paye = c.Paiements.Where(p => p.StatutConfirmation == "Confirme").Sum(p => p.Montant);
                int jours = (int)(DateTime.Now - c.DateDepot).TotalDays;
                return new ImpayeDto(c.Id, c.Numero, $"{c.Client.Prenom} {c.Client.Nom}",
                    c.Total, paye, c.Total - paye, jours, Tranche(jours));
            })
            .Where(i => i.Reste > 0)
            .OrderByDescending(i => i.AncienneteJours)
            .ToList();
    }

    public async Task<List<SoldeClientDto>> RapportParClientAsync()
    {
        var impayes = await ListerAsync();
        var clients = await _db.Clients.ToDictionaryAsync(c => c.Id);
        var commandes = await _db.Commandes.Select(c => new { c.Id, c.ClientId }).ToDictionaryAsync(c => c.Id);

        return impayes
            .GroupBy(i => commandes[i.CommandeId].ClientId)
            .Select(g => new SoldeClientDto(
                g.Key,
                $"{clients[g.Key].Prenom} {clients[g.Key].Nom}",
                g.Sum(i => i.Reste),
                g.Where(i => i.AncienneteJours <= 7).Sum(i => i.Reste),
                g.Where(i => i.AncienneteJours > 7 && i.AncienneteJours <= 30).Sum(i => i.Reste),
                g.Where(i => i.AncienneteJours > 30).Sum(i => i.Reste)))
            .OrderByDescending(s => s.ResteTotal)
            .ToList();
    }

    public async Task<bool> EnvoyerRappelAsync(int commandeId)
    {
        var c = await _db.Commandes.Include(x => x.Client).Include(x => x.Paiements)
            .FirstOrDefaultAsync(x => x.Id == commandeId)
            ?? throw new KeyNotFoundException("Commande introuvable.");

        long reste = c.Total - c.Paiements.Where(p => p.StatutConfirmation == "Confirme").Sum(p => p.Montant);
        if (reste <= 0) return false;
        if (string.IsNullOrWhiteSpace(c.Client.Email)) return false;

        return await _emails.EnvoyerAsync(c.ClientId, "RappelSolde", c.Client.Email,
            $"NetPress – Rappel de solde ({c.Numero})",
            $"Bonjour {c.Client.Prenom},\n\nIl vous reste {CalculFacture.Fcfa(reste)} à payer pour la commande {c.Numero}.\n\nClean · Care · Style");
    }
}