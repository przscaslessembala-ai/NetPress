using Microsoft.EntityFrameworkCore;
using NetPress.Application.Abstractions;
using NetPress.Application.Facturation;
using NetPress.Domain.Entities;
using NetPress.Shared.Dtos;

namespace NetPress.Application.Assistant;

public record ActionProposee(string Resume, PaiementRequest Requete);

public class AssistantFacturationService
{
    private readonly INetPressDbContext _db;
    private readonly IPaiementService _paiements;

    public AssistantFacturationService(INetPressDbContext db, IPaiementService paiements)
    {
        _db = db;
        _paiements = paiements;
    }

    public static string MontantParle(long montant, string langue) =>
        langue == "en" ? $"{montant:N0} CFA francs" : $"{montant:N0} francs CFA";

    // CLIENT : « Combien me reste-t-il à payer ? » (réponse directe)
    public async Task<string> ResteClientAsync(int clientId, string langue)
    {
        var commandes = await _db.Commandes.Include(c => c.Paiements)
            .Where(c => c.ClientId == clientId).ToListAsync();

        long reste = commandes.Sum(c => c.Total -
            c.Paiements.Where(p => p.StatutConfirmation == "Confirme").Sum(p => p.Montant));

        if (reste <= 0)
            return langue == "en" ? "You have nothing left to pay." : "Vous n'avez plus rien à payer.";

        return langue == "en"
            ? $"You still have {MontantParle(reste, langue)} to pay."
            : $"Il vous reste {MontantParle(reste, langue)} à payer.";
    }

    // CLIENT : « Affiche ma dernière facture »
    public async Task<(string texte, int? commandeId)> DerniereFactureAsync(int clientId, string langue)
    {
        var c = await _db.Commandes.Where(x => x.ClientId == clientId)
            .OrderByDescending(x => x.DateDepot).FirstOrDefaultAsync();

        if (c == null)
            return (langue == "en" ? "You have no invoice yet." : "Vous n'avez pas encore de facture.", null);

        return (langue == "en"
            ? $"Here is your latest invoice, order {c.Numero}, total {MontantParle(c.Total, langue)}."
            : $"Voici votre dernière facture, commande {c.Numero}, total {MontantParle(c.Total, langue)}.", c.Id);
    }

    // EMPLOYÉ : « Combien doit payer Paul Mbarga ? »
    public async Task<string> ResteParNomAsync(string nomRecherche, string langue)
    {
        var clients = await _db.Clients
            .Where(c => (c.Prenom + " " + c.Nom).Contains(nomRecherche) || c.Nom.Contains(nomRecherche))
            .ToListAsync();

        if (clients.Count == 0)
            return langue == "en" ? "I found no client with that name." : "Je n'ai trouvé aucun client de ce nom.";
        if (clients.Count > 1)
            return langue == "en" ? "Several clients match, please give the phone number."
                                  : "Plusieurs clients correspondent, donnez le numéro de téléphone.";

        return await ResteClientAsync(clients[0].Id, langue);
    }

    // EMPLOYÉ : étape 1, préparer le résumé. Rien n'est enregistré avant le « oui »
    public async Task<ActionProposee> PreparerPaiementAsync(string numeroCommande, long montant,
        ModePaiement mode, string? reference, string langue)
    {
        var c = await _db.Commandes.FirstOrDefaultAsync(x => x.Numero == numeroCommande)
            ?? throw new KeyNotFoundException(langue == "en" ? "Order not found." : "Commande introuvable.");

        long reste = await _paiements.ResteAPayerAsync(c.Id);
        CalculFacture.VerifierPaiement(montant, reste);

        string resume = langue == "en"
            ? $"Record {MontantParle(montant, langue)} by {PaiementService.LibelleMode(mode)} for order {numeroCommande}? Say yes to confirm."
            : $"Enregistrer {MontantParle(montant, langue)} en {PaiementService.LibelleMode(mode)} pour la commande {numeroCommande} ? Dites oui pour confirmer.";

        return new ActionProposee(resume, new PaiementRequest(c.Id, montant, mode, reference));
    }

    // Étape 2 : après le « oui » ou « confirme »
    public Task<PaiementResultDto> ConfirmerPaiementAsync(ActionProposee action, int employeId)
        => _paiements.EnregistrerAsync(action.Requete, employeId);
}