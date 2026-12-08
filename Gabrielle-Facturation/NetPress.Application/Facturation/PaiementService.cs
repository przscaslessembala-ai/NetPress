using Microsoft.EntityFrameworkCore;
using NetPress.Application.Abstractions;
using NetPress.Application.Email;
using NetPress.Application.Pdf;
using NetPress.Domain.Entities;
using NetPress.Shared.Dtos;

namespace NetPress.Application.Facturation;

public interface IPaiementService
{
    Task<PaiementResultDto> EnregistrerAsync(PaiementRequest req, int employeId);
    Task<long> ResteAPayerAsync(int commandeId);
}

public class PaiementService : IPaiementService
{
    private readonly INetPressDbContext _db;
    private readonly IFactureService _factures;
    private readonly RecuPdfService _recuPdf;
    private readonly INotificationEmailService _emails;
    private readonly StockageOptions _stock;

    public PaiementService(INetPressDbContext db, IFactureService factures, RecuPdfService recuPdf,
        INotificationEmailService emails, StockageOptions stock)
    {
        _db = db;
        _factures = factures;
        _recuPdf = recuPdf;
        _emails = emails;
        _stock = stock;
    }

    public async Task<long> ResteAPayerAsync(int commandeId)
    {
        var c = await _db.Commandes.Include(x => x.Paiements)
            .FirstOrDefaultAsync(x => x.Id == commandeId)
            ?? throw new KeyNotFoundException("Commande introuvable.");

        long paye = c.Paiements.Where(p => p.StatutConfirmation == "Confirme").Sum(p => p.Montant);
        return c.Total - paye;
    }

    public async Task<PaiementResultDto> EnregistrerAsync(PaiementRequest req, int employeId)
    {
        var c = await _db.Commandes
            .Include(x => x.Client)
            .Include(x => x.Paiements)
            .FirstOrDefaultAsync(x => x.Id == req.CommandeId)
            ?? throw new KeyNotFoundException("Commande introuvable.");

        long paye = c.Paiements.Where(p => p.StatutConfirmation == "Confirme").Sum(p => p.Montant);
        long reste = c.Total - paye;

        CalculFacture.VerifierPaiement(req.Montant, reste);

        if ((req.Mode == ModePaiement.OrangeMoney || req.Mode == ModePaiement.MtnMoMo)
            && string.IsNullOrWhiteSpace(req.Reference))
            throw new InvalidOperationException("La référence de la transaction Mobile Money est obligatoire.");

        int numeroOrdre = c.Paiements.Count + 1;

        var paiement = new Paiement
        {
            CommandeId = c.Id,
            Montant = req.Montant,
            Mode = req.Mode,
            Reference = req.Reference,
            DatePaiement = DateTime.Now,
            StatutConfirmation = "Confirme"
        };
        _db.Paiements.Add(paiement);
        await _db.SaveChangesAsync();

        long resteApres = reste - req.Montant;

        await _factures.GenererPdfAsync(c.Id);

        string numeroRecu = $"R-{c.Numero}-{numeroOrdre}";
        var recu = new RecuDto(numeroRecu, c.Numero, $"{c.Client.Prenom} {c.Client.Nom}",
            paiement.DatePaiement, LibelleMode(req.Mode), req.Reference, req.Montant, resteApres);

        paiement.RecuChemin = _recuPdf.Generer(recu, _stock.DossierRecus);
        await _db.SaveChangesAsync();

        // Un échec d'e-mail n'annule jamais le paiement
        if (!string.IsNullOrWhiteSpace(c.Client.Email))
        {
            await _emails.EnvoyerAsync(c.ClientId, "Recu", c.Client.Email,
                $"NetPress – Reçu {numeroRecu}",
                $"Bonjour {c.Client.Prenom},\n\nNous avons bien reçu votre paiement de {CalculFacture.Fcfa(req.Montant)} " +
                $"pour la commande {c.Numero}.\nReste à payer : {CalculFacture.Fcfa(resteApres)}.\n\nClean · Care · Style",
                paiement.RecuChemin);
        }

        return new PaiementResultDto(paiement.Id, numeroRecu, resteApres, paiement.RecuChemin);
    }

    public static string LibelleMode(ModePaiement m) => m switch
    {
        ModePaiement.Especes => "Espèces",
        ModePaiement.OrangeMoney => "Orange Money",
        ModePaiement.MtnMoMo => "MTN Mobile Money",
        ModePaiement.Virement => "Virement bancaire",
        _ => m.ToString()
    };
}