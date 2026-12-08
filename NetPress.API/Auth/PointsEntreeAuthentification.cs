using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using NetPress.Shared.Auth;

namespace NetPress.API.Auth;

/// <summary>Déclare les routes HTTP minimales liées à l'authentification et aux sessions NetPress.</summary>
public static class PointsEntreeAuthentification
{
    public static WebApplication MapAuthEndpoints(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        var groupe = app.MapGroup("/api/auth");

        groupe.MapPost("/connexion", async (
            ConnexionRequest request,
            IAuthService authService,
            CancellationToken cancellationToken) =>
        {
            AuthResultatDto resultat = await authService.ConnexionAsync(request, cancellationToken);
            return resultat.Reussie
                ? Results.Ok(resultat)
                : Results.Json(resultat, statusCode: StatusCodes.Status401Unauthorized);
        });

        groupe.MapPost("/connexion-test", async (
            FauxLoginTestRequest request,
            IAuthService authService,
            CancellationToken cancellationToken) =>
        {
            AuthResultatDto resultat = await authService.ConnexionTestParRoleAsync(request, cancellationToken);
            return resultat.Reussie
                ? Results.Ok(resultat)
                : Results.BadRequest(resultat);
        });

        groupe.MapGet("/moi", (ClaimsPrincipal utilisateur) =>
        {
            string? id = utilisateur.FindFirstValue(ClaimTypes.NameIdentifier);
            string? nom = utilisateur.FindFirstValue(ClaimTypes.Name);
            string? role = utilisateur.FindFirstValue(ClaimTypes.Role);
            bool estSessionTest = string.Equals(utilisateur.FindFirstValue("isTest"), "true", StringComparison.OrdinalIgnoreCase);

            return Results.Ok(new
            {
                UtilisateurId = id,
                NomComplet = nom,
                Role = role,
                EstSessionTest = estSessionTest
            });
        }).RequireAuthorization();

        groupe.MapPost("/deconnexion", () => Results.Ok(new
        {
            Reussie = true,
            Message = "Déconnexion effectuée."
        })).RequireAuthorization();

        groupe.MapPost("/inscription-client", async (
            InscriptionClientRequest request,
            IInscriptionService inscriptionService,
            CancellationToken cancellationToken) =>
        {
            ResultatInscriptionDto resultat = await inscriptionService.InscrireClientAsync(request, cancellationToken);
            return resultat.Reussie
                ? Results.Ok(resultat)
                : Results.BadRequest(resultat);
        });

        groupe.MapPost("/inscription-employe", async (
            InscriptionEmployeRequest request,
            IInscriptionService inscriptionService,
            CancellationToken cancellationToken) =>
        {
            ResultatInscriptionDto resultat = await inscriptionService.DemanderInscriptionEmployeAsync(request, cancellationToken);
            return resultat.Reussie
                ? Results.Ok(resultat)
                : Results.BadRequest(resultat);
        });

        groupe.MapPut("/langue", async (
            ChangementLangueRequest request,
            ClaimsPrincipal utilisateur,
            IInscriptionService inscriptionService,
            CancellationToken cancellationToken) =>
        {
            string? idTexte = utilisateur.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(idTexte, out int utilisateurId) || utilisateurId <= 0)
            {
                return Results.BadRequest(new ResultatInscriptionDto(false, "Compte de test non modifiable."));
            }

            ResultatInscriptionDto resultat = await inscriptionService.ChangerLangueAsync(utilisateurId, request.Langue, cancellationToken);
            return resultat.Reussie
                ? Results.Ok(resultat)
                : Results.BadRequest(resultat);
        }).RequireAuthorization();

        return app;
    }
}
