using Microsoft.EntityFrameworkCore;
using NetPress.Application.Abstractions;
using NetPress.Domain.Entities;
using NetPress.Shared.Dtos;

namespace NetPress.Application.Facturation;

public class FinanceService
{
    private readonly INetPressDbContext _db;
    public FinanceService(INetPressDbContext db) => _db = db;

    // type : "depense", "salaire", "prime", "avance"
    public async Task<Depense> EnregistrerAsync(string libelle, long montant, string type, int? employeId = null)
    {
        if (montant <= 0) throw new InvalidOperationException("Le montant doit être positif.");

        var d = new Depense
        {
            Libelle = libelle,
            EmployeId = employeId,
            Montant = montant,
            Date = DateTime.Now,
            Type = type
        };
        _db.Depenses.Add(d);
        await _db.SaveChangesAsync();
        return d;
    }

    public async Task<RapportFinancierDto> RapportMensuelAsync(int annee, int mois)
    {
        long recettes = await _db.Paiements
            .Where(p => p.StatutConfirmation == "Confirme"
                     && p.DatePaiement.Year == annee && p.DatePaiement.Month == mois)
            .SumAsync(p => p.Montant);

        long depenses = await _db.Depenses
            .Where(d => d.Date.Year == annee && d.Date.Month == mois)
            .SumAsync(d => d.Montant);

        return new RapportFinancierDto(annee, mois, recettes, depenses, recettes - depenses);
    }
}