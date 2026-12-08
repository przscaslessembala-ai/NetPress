// ============================================================================
// MODULE 1 : IMPORTATIONS ET ESPACE DE NOMS
// ============================================================================
using System.Security.Cryptography; // Fournit 'HMACSHA256' pour signer le jeton HS256.
using System.Text; // Fournit 'Encoding.UTF8'.
using System.Text.Json; // Fournit 'JsonSerializer' pour sérialiser la charge utile (payload).
using NetPress.Application.Auth; // Fournit 'OptionsAuthentification', 'ServiceValidationJeton' et 'IdentiteAuthentifiee'.
using NetPress.Shared.Auth; // Fournit l'énumération 'Role'.

namespace NetPress.Tests.Auth; // Déclare l'espace de noms 'NetPress.Tests.Auth' (syntaxe file-scoped).

// ============================================================================
// MODULE 2 : CLASSE DE TEST DE VALIDATION JWT
// ============================================================================
/// <summary>Vérifie la signature, la date d'expiration et le rôle des jetons API.</summary>
public sealed class TestsValidationJeton // Classe publique scellée ('sealed') contenant les tests unitaires xUnit.
{
    // ========================================================================
    // MODULE 3 : TEST 1 — JETON VALIDE (IDENTITÉ, RÔLE, SESSION NON TEST)
    // ========================================================================
    /// <summary>Un jeton signé et encore valide retourne l'identité et le rôle attendus.</summary>
    [Fact] // Attribut xUnit : marque la méthode comme un test unitaire.
    public void JetonValideRetourneIdentiteEtRole() // Méthode de test synchrone ('void').
    {
        DateTime maintenant = new(2026, 11, 29, 10, 0, 0, DateTimeKind.Utc); // Date/heure UTC fixe pour un test déterministe.
        var options = new OptionsAuthentification // Configure la clé secrète et désactive le faux login.
        {
            CleSignatureJeton = "cle-de-test-assez-longue-123",
            AutoriserFauxLoginTest = false
        };
        var service = new ServiceValidationJeton(options); // Instancie le service de validation avec 'options'.
        string jeton = CreerJeton(options.CleSignatureJeton, maintenant.AddMinutes(10), Role.Receptionniste); // Jeton expirant dans 10 min.

        IdentiteAuthentifiee? identite = service.Valider(jeton, maintenant); // Valide le jeton à l'instant 'maintenant'.

        Assert.NotNull(identite); // Vérifie que l'identité retournée n'est pas 'null'.
        Assert.Equal(42, identite.UtilisateurId); // Vérifie l'identifiant utilisateur ('sub' = "42").
        Assert.Equal(Role.Receptionniste, identite.Role); // Vérifie le rôle extrait.
        Assert.False(identite.EstSessionTest); // Vérifie que 'isTest' est évalué à 'false'.
    }

    // ========================================================================
    // MODULE 4 : TEST 2 — JETON MODIFIÉ REFUSÉ (SIGNATURE INVALIDE)
    // ========================================================================
    /// <summary>Une modification du contenu invalide la signature et n'ouvre aucun accès.</summary>
    [Fact] // Attribut xUnit.
    public void JetonModifieEstRefuse()
    {
        var options = new OptionsAuthentification { CleSignatureJeton = "cle-de-test-assez-longue-123" };
        var service = new ServiceValidationJeton(options);
        string jeton = CreerJeton(options.CleSignatureJeton, DateTime.UtcNow.AddMinutes(5), Role.Gerant);
        string[] parties = jeton.Split('.'); // Découpe le JWT en 3 parties : header, payload, signature.
        string partie = parties[1]; // Cible le segment 'payload' (index 1).
        char remplacement = partie[^1] == 'A' ? 'B' : 'A'; // '[^1]' : dernier caractère ; change 'A' en 'B' ou inversement.
        parties[1] = partie[..^1] + remplacement; // '[..^1]' : tous les caractères sauf le dernier ; remplace le dernier caractère.

        Assert.Null(service.Valider(string.Join('.', parties), DateTime.UtcNow)); // Recompose le jeton altéré et vérifie le rejet ('null').
    }

    // ========================================================================
    // MODULE 5 : TEST 3 — JETON EXPIRÉ REFUSÉ
    // ========================================================================
    /// <summary>Un jeton déjà expiré est refusé même si son empreinte est correcte.</summary>
    [Fact] // Attribut xUnit.
    public void JetonExpireEstRefuse()
    {
        var options = new OptionsAuthentification { CleSignatureJeton = "cle-de-test-assez-longue-123" };
        var service = new ServiceValidationJeton(options);
        string jeton = CreerJeton(options.CleSignatureJeton, DateTime.UtcNow.AddMinutes(-1), Role.Gerant); // Expiration passée (-1 minute).

        Assert.Null(service.Valider(jeton, DateTime.UtcNow)); // Vérifie que le jeton expiré est rejeté ('null').
    }

    // ========================================================================
    // MODULE 6 : FABRIQUE DE JETON HS256 ET ENCODAGE BASE64URL
    // ========================================================================
    /// <summary>Fabrique un jeton de test au même format que le service d'authentification.</summary>
    private static string CreerJeton(string cleSecrete, DateTime expiration, Role role)
    {
        string entete = Encoder("{\"alg\":\"HS256\",\"typ\":\"JWT\"}"); // Encode l'en-tête JWT en Base64Url.
        string chargeUtile = Encoder(JsonSerializer.Serialize(new // Sérialise les claims en JSON puis en Base64Url.
        {
            sub = "42",
            name = "Compte de test",
            role = role.ToString(),
            isTest = false,
            exp = new DateTimeOffset(expiration).ToUnixTimeSeconds() // Convertit la date d'expiration en timestamp Unix (secondes).
        }));
        string donnees = $"{entete}.{chargeUtile}"; // Chaîne signée : "<header>.<payload>".
        byte[] signature = HMACSHA256.HashData( // Calcule le HMAC-SHA256 avec 'cleSecrete' sur 'donnees'.
            Encoding.UTF8.GetBytes(cleSecrete),
            Encoding.UTF8.GetBytes(donnees));
        return $"{donnees}.{Convert.ToBase64String(signature).TrimEnd('=').Replace('+', '-').Replace('/', '_')}"; // Ajoute la signature Base64Url.
    }

    /// <summary>Encode un segment texte au format Base64Url attendu par le jeton.</summary>
    private static string Encoder(string texte) =>
        Convert.ToBase64String(Encoding.UTF8.GetBytes(texte)) // Convertit UTF-8 -> Base64 standard.
            .TrimEnd('=').Replace('+', '-').Replace('/', '_'); // Adapte au format Base64Url (sans '=' padding, '-' et '_').
}