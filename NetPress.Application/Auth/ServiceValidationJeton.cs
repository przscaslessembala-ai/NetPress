// Importe 'System' : fournit 'ArgumentNullException', 'DateTime', 'DateTimeOffset', 'Enum' et 'Exception'.
using System;

// Importe 'System.Security.Cryptography' : fournit 'CryptographicOperations' et 'HMACSHA256'.
using System.Security.Cryptography;

// Importe 'System.Text' : fournit 'Encoding' pour la conversion UTF-8.
using System.Text;

// Importe 'System.Text.Json' : fournit 'JsonDocument' et 'JsonElement' pour lire le payload JSON.
using System.Text.Json;

// Importe 'NetPress.Shared.Auth' : fournit l'énumération 'Role'.
using NetPress.Shared.Auth;

// Déclare le namespace 'NetPress.Application.Auth' : regroupe la validation des jetons applicatifs.
namespace NetPress.Application.Auth;

// Enregistrement immuable représentant l'identité validée extraite du jeton.
public sealed record IdentiteAuthentifiee(int UtilisateurId, string NomComplet, Role Role, bool EstSessionTest);

// Contrat de validation des jetons émis lors de la connexion.
public interface IValidationJeton
{
    // Retourne 'IdentiteAuthentifiee' si le jeton est valide et non expiré, sinon 'null'.
    IdentiteAuthentifiee? Valider(string jeton, DateTime maintenantUtc);
}

// Classe publique scellée 'ServiceValidationJeton' : vérifie signature HMAC-SHA256, expiration et claims du jeton.
public sealed class ServiceValidationJeton : IValidationJeton
{
    // Champ privé en lecture seule '_options' : contient la clé de signature et l'autorisation du mode test.
    private readonly OptionsAuthentification _options;

    // Constructeur : reçoit 'OptionsAuthentification' et refuse une instance nulle.
    public ServiceValidationJeton(OptionsAuthentification options)
    {
        // Vérifie que 'options' n'est pas null.
        _options = options ?? throw new ArgumentNullException(nameof(options));
    }

    // Valide le format, la signature en temps constant, l'expiration et les données du jeton.
    public IdentiteAuthentifiee? Valider(string jeton, DateTime maintenantUtc)
    {
        // Rejette immédiatement une chaîne vide, nulle ou uniquement composée d'espaces.
        if (string.IsNullOrWhiteSpace(jeton))
            return null;

        try
        {
            // Découpe le jeton en ses 3 segments : header, payload et signature.
            string[] parties = jeton.Split('.');
            if (parties.Length != 3)
                return null;

            // Reconstitue les données signées 'header.payload' et calcule la signature HMAC-SHA256 attendue.
            string donneesSignees = $"{parties[0]}.{parties[1]}";
            byte[] signatureRecue = DecoderBase64Url(parties[2]);
            byte[] cle = Encoding.UTF8.GetBytes(_options.CleSignatureJeton);
            byte[] signatureAttendue = HMACSHA256.HashData(cle, Encoding.UTF8.GetBytes(donneesSignees));

            // Compare la longueur puis les octets en temps constant pour éviter les attaques temporelles.
            if (signatureRecue.Length != signatureAttendue.Length
                || !CryptographicOperations.FixedTimeEquals(signatureRecue, signatureAttendue))
                return null;

            // Parse le segment payload (Base64Url -> octets UTF-8 -> JSON).
            using JsonDocument document = JsonDocument.Parse(DecoderBase64Url(parties[1]));
            JsonElement payload = document.RootElement;

            // Extrait les propriétés attendues du payload si elles sont présentes.
            string? identifiant = payload.TryGetProperty("sub", out JsonElement sub) ? sub.GetString() : null;
            string? nom = payload.TryGetProperty("name", out JsonElement name) ? name.GetString() : null;
            string? roleTexte = payload.TryGetProperty("role", out JsonElement roleJson) ? roleJson.GetString() : null;
            long expiration = payload.TryGetProperty("exp", out JsonElement exp) ? exp.GetInt64() : 0;
            bool estTest = payload.TryGetProperty("isTest", out JsonElement test) && test.GetBoolean();

            // Vérifie l'identifiant (positif pour un compte réel, non nul pour une session test autorisée).
            bool idValide = int.TryParse(identifiant, out int utilisateurId)
                && (estTest ? utilisateurId != 0 : utilisateurId > 0);

            // Vérifie tous les critères de validité : identifiant, nom, rôle défini, expiration et mode test.
            if (!idValide
                || string.IsNullOrWhiteSpace(nom)
                || !Enum.TryParse(roleTexte, ignoreCase: false, out Role role)
                || !Enum.IsDefined(role)
                || expiration <= new DateTimeOffset(maintenantUtc).ToUnixTimeSeconds()
                || (estTest && !_options.AutoriserFauxLoginTest))
                return null;

            // Retourne l'identité authentifiée validée.
            return new IdentiteAuthentifiee(utilisateurId, nom, role, estTest);
        }
        // Intercepte uniquement les exceptions attendues liées au format ou au décodage du jeton.
        catch (Exception exception) when (exception is FormatException
            or JsonException or InvalidOperationException or ArgumentException)
        {
            return null;
        }
    }

    // Convertit une chaîne Base64Url ('-' et '_') en tableau d'octets en rétablissant le padding '='.
    private static byte[] DecoderBase64Url(string valeur)
    {
        string base64 = valeur.Replace('-', '+').Replace('_', '/');
        base64 = base64.PadRight(base64.Length + ((4 - base64.Length % 4) % 4), '=');
        return Convert.FromBase64String(base64);
    }
}