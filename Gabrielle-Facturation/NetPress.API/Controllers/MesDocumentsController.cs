using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NetPress.Application.Abstractions;
using NetPress.Application.Facturation;
using NetPress.Shared.Dtos;

namespace NetPress.API.Controllers;

[ApiController]
[Route("api")]
[Authorize(Roles = "Client")]
public class MesDocumentsController : ControllerBase
{
    private readonly INetPressDbContext _db;
    private readonly IFactureService _factures;

    public MesDocumentsController(INetPressDbContext db, IFactureService factures)
    {
        _db = db;
        _factures = factures;
    }

    // L'identité vient du JWT, jamais d'un identifiant envoyé par le navigateur
    private int UtilisateurId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private Task<int?> ClientIdAsync() =>
        _db.Clients.Where(c => c.UtilisateurId == UtilisateurId)
            .Select(c => (int?)c.Id).FirstOrDefaultAsync();

    [HttpGet("mes-commandes")]
    public async Task<IActionResult> Commandes()
    {
        var clientId = await ClientIdAsync();
        if (clientId == null) return Forbid();

        var commandes = await _db.Commandes.Where(c => c.ClientId == clientId)
            .OrderByDescending(c => c.DateDepot).ToListAsync();

        return Ok(commandes.Select(c => new CommandeClientDto(c.Id, c.Numero, c.Statut.ToString(),
            c.DateDepot, c.DateLivraisonPrevue, c.Total)).ToList());
    }

    [HttpGet("mes-factures")]
    public async Task<IActionResult> Factures()
    {
        var clientId = await ClientIdAsync();
        if (clientId == null) return Forbid();

        var commandes = await _db.Commandes.Include(c => c.Paiements)
            .Where(c => c.ClientId == clientId).OrderByDescending(c => c.DateDepot).ToListAsync();

        var ids = commandes.Select(c => c.Id).ToList();
        var factures = await _db.Factures.Where(f => ids.Contains(f.CommandeId)).ToListAsync();

        var resultat = commandes.Select(c =>
        {
            var f = factures.FirstOrDefault(x => x.CommandeId == c.Id);
            long paye = c.Paiements.Where(p => p.StatutConfirmation == "Confirme").Sum(p => p.Montant);
            return new MesFactureDto(c.Id, c.Numero, f?.Numero ?? "F-" + c.Numero,
                f?.DateEmission ?? c.DateDepot, c.Total, paye, c.Total - paye);
        }).ToList();

        return Ok(resultat);
    }

    [HttpGet("mes-paiements")]
    public async Task<IActionResult> Paiements()
    {
        var clientId = await ClientIdAsync();
        if (clientId == null) return Forbid();

        var mesCommandes = await _db.Commandes.Where(c => c.ClientId == clientId).ToListAsync();
        var ids = mesCommandes.Select(c => c.Id).ToList();

        var paiements = await _db.Paiements.Where(p => ids.Contains(p.CommandeId))
            .OrderByDescending(p => p.DatePaiement).ToListAsync();

        var liste = paiements.Select(p =>
        {
            var c = mesCommandes.First(x => x.Id == p.CommandeId);
            return new MesPaiementDto(p.Id, c.Id, c.Numero, p.DatePaiement, p.Montant,
                p.Mode.ToString(), p.Reference);
        }).ToList();

        return Ok(liste);
    }

    [HttpGet("mes-factures/{commandeId}/pdf")]
    public async Task<IActionResult> FacturePdf(int commandeId)
    {
        var clientId = await ClientIdAsync();
        if (clientId == null) return Forbid();

        bool estLaSienne = await _db.Commandes.AnyAsync(c => c.Id == commandeId && c.ClientId == clientId);
        if (!estLaSienne) return NotFound();   // 404 : on ne révèle pas l'existence des autres

        var chemin = await _factures.GenererPdfAsync(commandeId);
        return PhysicalFile(Path.GetFullPath(chemin), "application/pdf");
    }

    [HttpGet("mes-paiements/{id}/recu")]
    public async Task<IActionResult> Recu(int id)
    {
        var clientId = await ClientIdAsync();
        if (clientId == null) return Forbid();

        var p = await _db.Paiements.FindAsync(id);
        if (p == null) return NotFound();

        bool estLeSien = await _db.Commandes.AnyAsync(c => c.Id == p.CommandeId && c.ClientId == clientId);
        if (!estLeSien || p.RecuChemin == null || !System.IO.File.Exists(p.RecuChemin)) return NotFound();

        return PhysicalFile(Path.GetFullPath(p.RecuChemin), "application/pdf");
    }
}