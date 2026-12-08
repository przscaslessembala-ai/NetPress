using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using NetPress.Application.Assistant;
using NetPress.Shared.Auth;

namespace NetPress.API.Assistant;

/// <summary>Requête HTTP envoyée par un espace (Client, Employé, Admin) vers le noyau de l'assistant.</summary>
public sealed record DemandeAssistantHttp(string TexteDemande, string Langue = "fr");

/// <summary>Expose les routes HTTP sécurisées de l'assistant vocal et textuel.</summary>
public static class PointsEntreeAssistant
{
    public static WebApplication MapAssistantEndpoints(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        var groupe = app.MapGroup("/api/assistant").RequireAuthorization();

        groupe.MapPost("/demande", async (
            DemandeAssistantHttp demande,
            ClaimsPrincipal utilisateur,
            IAssistantNoyau assistant,
            CancellationToken cancellationToken) =>
        {
            if (!ExtraireIdentite(utilisateur, out int utilisateurId, out Role role))
            {
                return Results.Unauthorized();
            }

            RequeteAssistant requete = new(utilisateurId, role, demande.TexteDemande, demande.Langue);
            ResultatAssistant resultat = await assistant.TraiterDemandeAsync(requete, cancellationToken);
            return Results.Ok(resultat);
        });

        groupe.MapPost("/confirmer/{journalId:int}", async (
            int journalId,
            ClaimsPrincipal utilisateur,
            IAssistantNoyau assistant,
            CancellationToken cancellationToken) =>
        {
            if (!ExtraireIdentite(utilisateur, out int utilisateurId, out Role role))
            {
                return Results.Unauthorized();
            }

            ResultatAssistant resultat = await assistant.ConfirmerDemandeAsync(
                journalId,
                utilisateurId,
                role,
                cancellationToken);
            return resultat.Succes ? Results.Ok(resultat) : Results.BadRequest(resultat);
        });

        groupe.MapPost("/refuser/{journalId:int}", async (
            int journalId,
            ClaimsPrincipal utilisateur,
            IAssistantNoyau assistant,
            CancellationToken cancellationToken) =>
        {
            if (!ExtraireIdentite(utilisateur, out int utilisateurId, out _))
            {
                return Results.Unauthorized();
            }

            ResultatAssistant resultat = await assistant.RefuserDemandeAsync(
                journalId,
                utilisateurId,
                cancellationToken);
            return resultat.Succes ? Results.Ok(resultat) : Results.BadRequest(resultat);
        });

        return app;
    }

    private static bool ExtraireIdentite(ClaimsPrincipal utilisateur, out int utilisateurId, out Role role)
    {
        utilisateurId = 0;
        role = default;

        string? idTexte = utilisateur.FindFirstValue(ClaimTypes.NameIdentifier);
        string? roleTexte = utilisateur.FindFirstValue(ClaimTypes.Role);

        return int.TryParse(idTexte, out utilisateurId)
            && utilisateurId != 0
            && Enum.TryParse(roleTexte, ignoreCase: false, out role)
            && Enum.IsDefined(role);
    }
}
