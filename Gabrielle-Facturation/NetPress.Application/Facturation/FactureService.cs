using Microsoft.EntityFrameworkCore;
using NetPress.Application.Abstractions;
using NetPress.Application.Pdf;
using NetPress.Domain.Entities;
using NetPress.Shared.Dtos;

namespace NetPress.Application.Facturation;

public interface IFactureService
{
    Task<FactureDto> ConstruireDtoAsync(int commandeId);
    Task<string> GenererPdfAsync(int commandeId);
}

public class FactureService : IFactureService
{
    private readonly INetPressDbContext _db;
    private readonly FacturePdfService _pdf;
    private readonly StockageOptions _stock;

    public FactureService(INetPressDbContext db, FacturePdfService pdf, StockageOptions stock)
    {
        _db = db;
        _pdf = pdf;
        _stock = stock;
    }

    public async Task<FactureDto> ConstruireDtoAsync(int commandeId)
    {
        var c = await _db.Commandes
            .Include(x => x.Client)
            .Include(x => x.Articles)
            .Include(x => x.Paiements)
            .FirstOrDefaultAsync(x => x.Id == commandeId)
            ?? throw new KeyNotFoundException("Commande introuvable.");

        var lignes = c.Articles
            .Select(a => new LigneFactureDto(a.Designation, a.Quantite, a.PrixUnitaire))
            .ToList();

        long sousTotal = lignes.Sum(l => l.Total);
        long supplement = Math.Max(c.Total + c.Remise - sousTotal, 0);
        long paye = c.Paiements.Where(p => p.StatutConfirmation == "Confirme").Sum(p => p.Montant);

        var facture = await _db.Factures.FirstOrDefaultAsync(f => f.CommandeId == commandeId);
        var date = facture?.DateEmission ?? DateTime.Now;

        return new FactureDto("F-" + c.Numero, c.Numero, date,
            $"{c.Client.Prenom} {c.Client.Nom}", lignes, supplement, c.Remise, c.Total, paye);
    }

    public async Task<string> GenererPdfAsync(int commandeId)
    {
        var dto = await ConstruireDtoAsync(commandeId);

        var facture = await _db.Factures.FirstOrDefaultAsync(f => f.CommandeId == commandeId);
        if (facture == null)
        {
            facture = new Facture
            {
                CommandeId = commandeId,
                Numero = dto.Numero,
                DateEmission = dto.DateEmission
            };
            _db.Factures.Add(facture);
        }

        facture.MontantTotal = dto.MontantTotal;
        facture.ResteAPayer = dto.ResteAPayer;

        var chemin = _pdf.Generer(dto, _stock.DossierFactures);
        facture.PdfChemin = chemin;

        await _db.SaveChangesAsync();
        return chemin;
    }
}