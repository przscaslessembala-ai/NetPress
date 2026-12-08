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
[Authorize(Roles = "Gerant,Receptionniste")]
public class FacturationController : ControllerBase
{
    private readonly IFactureService _factures;
    private readonly IPaiementService _paiements;
    private readonly IImpayeService _impayes;
    private readonly INetPressDbContext _db;

    public FacturationController(IFactureService factures, IPaiementService paiements,
        IImpayeService impayes, INetPressDbContext db)
    {
        _factures = factures;
        _paiements = paiements;
        _impayes = impayes;
        _db = db;
    }

    private int UtilisateurId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpPost("paiements")]
    public async Task<IActionResult> Enregistrer(PaiementRequest req)
    {
        try
        {
            var employeId = await _db.Employes.Where(e => e.UtilisateurId == UtilisateurId)
                .Select(e => e.Id).FirstAsync();
            return Ok(await _paiements.EnregistrerAsync(req, employeId));
        }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
        catch (InvalidOperationException ex) { return BadRequest(new { message = ex.Message }); }
    }

    [HttpGet("commandes/{id}/reste")]
    public async Task<IActionResult> Reste(int id)
    {
        try { return Ok(new { reste = await _paiements.ResteAPayerAsync(id) }); }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
    }

    [HttpGet("factures/{commandeId}/pdf")]
    public async Task<IActionResult> FacturePdf(int commandeId)
    {
        try
        {
            var chemin = await _factures.GenererPdfAsync(commandeId);
            return PhysicalFile(Path.GetFullPath(chemin), "application/pdf");
        }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
    }

    [HttpGet("paiements/{id}/recu")]
    public async Task<IActionResult> Recu(int id)
    {
        var p = await _db.Paiements.FindAsync(id);
        if (p?.RecuChemin == null || !System.IO.File.Exists(p.RecuChemin)) return NotFound();
        return PhysicalFile(Path.GetFullPath(p.RecuChemin), "application/pdf");
    }

    [HttpGet("impayes")]
    public async Task<IActionResult> Impayes() => Ok(await _impayes.ListerAsync());

    [HttpGet("impayes/par-client")]
    public async Task<IActionResult> ImpayesParClient() => Ok(await _impayes.RapportParClientAsync());

    [HttpPost("impayes/{commandeId}/rappel")]
    public async Task<IActionResult> Rappel(int commandeId)
    {
        try
        {
            bool ok = await _impayes.EnvoyerRappelAsync(commandeId);
            return ok ? Ok(new { message = "Rappel envoyé." })
                      : BadRequest(new { message = "Rappel non envoyé (pas d'e-mail ou aucun solde)." });
        }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
    }
}