using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NetPress.Application.Auth;

namespace NetPress.API.Securite;

/// <summary>Gestionnaire d'authentification HTTP Bearer basé sur les jetons HMAC-SHA256 de NetPress.</summary>
public sealed class AuthentificationParJeton : AuthenticationHandler<AuthenticationSchemeOptions>
{
    private const string PrefixeBearer = "Bearer ";
    private readonly IValidationJeton _validationJeton;

    public AuthentificationParJeton(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        IValidationJeton validationJeton)
        : base(options, logger, encoder)
    {
        _validationJeton = validationJeton ?? throw new ArgumentNullException(nameof(validationJeton));
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue("Authorization", out var valeursEntete))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        string? entete = valeursEntete.FirstOrDefault();
        if (string.IsNullOrWhiteSpace(entete)
            || !entete.StartsWith(PrefixeBearer, StringComparison.OrdinalIgnoreCase))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        string jeton = entete[PrefixeBearer.Length..].Trim();
        IdentiteAuthentifiee? identite = _validationJeton.Valider(jeton, DateTime.UtcNow);
        if (identite is null)
        {
            return Task.FromResult(AuthenticateResult.Fail("Jeton d'authentification invalide ou expiré."));
        }

        Claim[] claims =
        [
            new Claim(ClaimTypes.NameIdentifier, identite.UtilisateurId.ToString()),
            new Claim(ClaimTypes.Name, identite.NomComplet),
            new Claim(ClaimTypes.Role, identite.Role.ToString()),
            new Claim("isTest", identite.EstSessionTest ? "true" : "false")
        ];

        ClaimsIdentity claimsIdentity = new(claims, Scheme.Name);
        ClaimsPrincipal principal = new(claimsIdentity);
        AuthenticationTicket ticket = new(principal, Scheme.Name);

        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}
