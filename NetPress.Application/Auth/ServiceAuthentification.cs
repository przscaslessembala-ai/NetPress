// Importe 'System' : fournit 'ArgumentNullException', 'DateTime', 'StringComparer', etc. ; ';' termine la directive.
using System;

// Importe 'System.Security.Cryptography' : fournit 'HMACSHA256' pour signer un jeton de manière sécurisée ; ';' termine la directive.
using System.Security.Cryptography;

// Importe 'System.Text' : fournit 'Encoding' pour convertir les chaînes de caractères en octets UTF-8 ; ';' termine la directive.
using System.Text;

// Importe 'System.Text.Json' : fournit 'JsonSerializer' pour sérialiser le payload du jeton en JSON ; ';' termine la directive.
using System.Text.Json;

// Importe 'System.Threading' : fournit 'CancellationToken' pour l'annulation asynchrone ; ';' termine la directive.
using System.Threading;

// Importe 'System.Threading.Tasks' : fournit 'Task<T>' pour les méthodes asynchrones ; ';' termine la directive.
using System.Threading.Tasks;

// Importe 'NetPress.Shared.Auth' : fournit 'IAuthService', 'Role', 'StatutCompte', les DTOs et les résultats d'authentification ; ';' termine la directive.
using NetPress.Shared.Auth;

// Déclare le namespace 'NetPress.Application.Auth' : regroupe le service applicatif d'authentification ; ';' termine la ligne.
namespace NetPress.Application.Auth;

// Déclare la classe publique scellée 'AuthService' implémentant 'IAuthService' : 'public' la rend visible ; 'sealed' interdit l'héritage ; ':' indique l'implémentation de l'interface 'IAuthService'.
public sealed class AuthService : IAuthService
{
    // Champ privé en lecture seule '_store' : 'private' limite l'accès à 'AuthService' ; 'readonly' empêche la réaffectation après le constructeur ; '_' suit la convention C# des champs privés.
    private readonly ICompteAuthStore _store;

    // Champ privé en lecture seule '_options' : stocke les paramètres d'authentification (clé de signature, durée, activation du faux login de test).
    private readonly OptionsAuthentification _options;

    // Constructeur public de 'AuthService' : reçoit 'ICompteAuthStore store' et 'OptionsAuthentification? options = null' ; initialise les champs privés.
    public AuthService(ICompteAuthStore store, OptionsAuthentification? options = null)
    {
        // Vérifie que 'store' n'est pas null et l'affecte à '_store' : 'ArgumentNullException.ThrowIfNull' lève une exception explicite si 'store' est null.
        _store = store ?? throw new ArgumentNullException(nameof(store));

        // Utilise 'options' si fourni, sinon crée une instance par défaut de 'OptionsAuthentification'.
        _options = options ?? new();
    }

    // Implémente 'ConnexionAsync' : authentifie un compte actif par identifiant et mot de passe.
    public async Task<AuthResultatDto> ConnexionAsync(ConnexionRequest request, CancellationToken cancellationToken = default)
    {
        // Vérifie que la requête 'request' n'est pas null.
        ArgumentNullException.ThrowIfNull(request);

        // Détermine si l'anglais est demandé.
        bool estAnglais = string.Equals(request.Langue, "en", StringComparison.OrdinalIgnoreCase);

        // Nettoie l'identifiant saisi sans altérer le mot de passe.
        string identifiantNettoye = request.Identifiant?.Trim() ?? string.Empty;
        string motDePasseSaisi = request.MotDePasse ?? string.Empty;

        // Vérifie que l'identifiant et le mot de passe sont renseignés.
        if (string.IsNullOrWhiteSpace(identifiantNettoye) || string.IsNullOrWhiteSpace(motDePasseSaisi))
        {
            return new AuthResultatDto(
                false,
                estAnglais
                    ? "Identifier and password are required."
                    : "L'identifiant et le mot de passe sont obligatoires."
            );
        }

        // Recherche le compte en base/store de manière asynchrone.
        CompteAuthEnregistrement? compte = await _store.TrouverParIdentifiantAsync(identifiantNettoye, cancellationToken);

        // Retourne un message générique si aucun compte ne correspond (anti-énumération).
        if (compte is null)
        {
            return new AuthResultatDto(
                false,
                estAnglais ? "Invalid credentials." : "Identifiants invalides."
            );
        }

        // Bloque les comptes qui ne sont pas 'Actif' ('EnAttente' ou 'Desactive').
        if (compte.Statut != StatutCompte.Actif)
        {
            string messageStatut = compte.Statut switch
            {
                StatutCompte.EnAttente => estAnglais
                    ? "Account is pending approval."
                    : "Le compte est en attente de validation.",
                _ => estAnglais
                    ? "Account is disabled."
                    : "Le compte est désactivé."
            };

            return new AuthResultatDto(false, messageStatut);
        }

        // Vérifie le mot de passe saisi contre l'empreinte BCrypt stockée.
        bool motDePasseValide = VerifierMotDePasse(motDePasseSaisi, compte.MotDePasseHash);

        // Retourne le même message générique si le mot de passe est incorrect.
        if (!motDePasseValide)
        {
            return new AuthResultatDto(
                false,
                estAnglais ? "Invalid credentials." : "Identifiants invalides."
            );
        }

        // Crée et retourne une session authentifiée normale ('estSessionTest: false').
        return CreerResultatSession(
            compte.Id,
            compte.NomComplet,
            compte.Identifiant,
            compte.Role,
            compte.Statut,
            estSessionTest: false,
            estAnglais
        );
    }

    // Implémente 'ConnexionTestParRoleAsync' : ouvre une session de test si 'AutoriserFauxLoginTest' est activé.
    public Task<AuthResultatDto> ConnexionTestParRoleAsync(FauxLoginTestRequest request, CancellationToken cancellationToken = default)
    {
        // Vérifie que la requête de test n'est pas null.
        ArgumentNullException.ThrowIfNull(request);

        // Détermine si l'anglais est demandé.
        bool estAnglais = string.Equals(request.Langue, "en", StringComparison.OrdinalIgnoreCase);

        // Refuse l'ouverture d'une session de test si l'option est désactivée.
        if (!_options.AutoriserFauxLoginTest)
        {
            return Task.FromResult(new AuthResultatDto(
                false,
                estAnglais
                    ? "Test login mode is disabled."
                    : "Le mode de connexion de test est désactivé."
            ));
        }

        // Vérifie que 'RoleCible' correspond bien à une valeur définie de l'énumération 'Role'.
        if (!Enum.IsDefined(typeof(Role), request.RoleCible))
        {
            return Task.FromResult(new AuthResultatDto(
                false,
                estAnglais ? "Invalid target role." : "Rôle cible invalide."
            ));
        }

        // Construit un libellé de compte de test selon la langue choisie.
        string nomTest = estAnglais
            ? $"Test User ({request.RoleCible})"
            : $"Compte Test ({request.RoleCible})";

        // Génère un identifiant fictif local propre au rôle testé.
        string identifiantTest = $"test.{request.RoleCible.ToString().ToLowerInvariant()}@netpress.local";

        // Utilise un identifiant négatif distinctif pour éviter toute collision avec un ID réel en base.
        int idTest = -(int)request.RoleCible;

        // Retourne la session de test marquée 'estSessionTest: true'.
        return Task.FromResult(CreerResultatSession(
            idTest,
            nomTest,
            identifiantTest,
            request.RoleCible,
            StatutCompte.Actif,
            estSessionTest: true,
            estAnglais
        ));
    }

    // Implémente 'EstAutorisePourEspace' : vérifie si un 'Role' peut accéder à 'espace' ("Admin", "Employee", "Customer").
    public bool EstAutorisePourEspace(Role role, string espace)
    {
        // Refuse un nom d'espace vide ou composé uniquement d'espaces.
        if (string.IsNullOrWhiteSpace(espace))
        {
            return false;
        }

        // Normalise le nom de l'espace en minuscules sans espaces superflus.
        string espaceNormalise = espace.Trim().ToLowerInvariant();

        // Évalue les droits d'accès selon l'espace cible.
        return espaceNormalise switch
        {
            "admin" => role == Role.Gerant,
            "employee" => role is Role.Gerant or Role.Receptionniste or Role.Operateur or Role.Couturiere,
            "customer" => role is Role.Client or Role.Gerant,
            _ => false
        };
    }

    // Méthode privée 'VerifierMotDePasse' : compare le mot de passe saisi avec l'empreinte BCrypt stockée.
    private static bool VerifierMotDePasse(string motDePasseSaisi, string motDePasseHash)
    {
        // Rejette immédiatement un hash vide ou absent.
        if (string.IsNullOrWhiteSpace(motDePasseHash))
        {
            return false;
        }

        try
        {
            // Vérifie le mot de passe en clair face au hash BCrypt.
            return BCrypt.Net.BCrypt.Verify(motDePasseSaisi, motDePasseHash);
        }
        catch (BCrypt.Net.SaltParseException)
        {
            // Retourne 'false' si l'empreinte stockée est mal formée.
            return false;
        }
        catch (ArgumentException)
        {
            // Retourne 'false' si un argument passé à BCrypt est invalide.
            return false;
        }
    }

    // Méthode privée 'CreerResultatSession' : génère un jeton signé HMAC-SHA256, construit 'SessionUtilisateurDto' et retourne 'AuthResultatDto'.
    private AuthResultatDto CreerResultatSession(
        int utilisateurId,
        string nomComplet,
        string identifiant,
        Role role,
        StatutCompte statut,
        bool estSessionTest,
        bool estAnglais
    )
    {
        // Calcule l'instant UTC courant et la date d'expiration du jeton.
        DateTime maintenantUtc = DateTime.UtcNow;
        int minutesValides = Math.Max(5, _options.DureeValiditeMinutes);
        DateTime expirationUtc = maintenantUtc.AddMinutes(minutesValides);

        // Prépare l'en-tête JWT (algorithme HMAC-SHA256).
        string headerJson = """{"alg":"HS256","typ":"JWT"}""";

        // Convertit l'expiration en timestamp Unix (secondes écoulées depuis 1970-01-01T00:00:00Z).
        long expUnixSeconds = new DateTimeOffset(expirationUtc).ToUnixTimeSeconds();

        // Sérialise les informations utiles dans le payload du jeton.
        string payloadJson = JsonSerializer.Serialize(new
        {
            sub = utilisateurId.ToString(),
            name = nomComplet,
            role = role.ToString(),
            isTest = estSessionTest,
            exp = expUnixSeconds
        });

        // Encode l'en-tête et le payload en Base64Url.
        string headerPart = Base64UrlEncode(Encoding.UTF8.GetBytes(headerJson));
        string payloadPart = Base64UrlEncode(Encoding.UTF8.GetBytes(payloadJson));
        string donneesASigner = $"{headerPart}.{payloadPart}";

        // Calcule la signature HMAC-SHA256 avec la clé configurée puis l'encode en Base64Url.
        byte[] cleOctets = Encoding.UTF8.GetBytes(_options.CleSignatureJeton);
        byte[] signatureOctets = HMACSHA256.HashData(cleOctets, Encoding.UTF8.GetBytes(donneesASigner));
        string signaturePart = Base64UrlEncode(signatureOctets);

        // Assemble le jeton compact au format 'header.payload.signature'.
        string tokenJwt = $"{donneesASigner}.{signaturePart}";

        // Construit le DTO de session retourné au client appelant.
        SessionUtilisateurDto session = new(
            utilisateurId,
            nomComplet,
            identifiant,
            role,
            statut,
            tokenJwt,
            expirationUtc,
            estSessionTest
        );

        // Formule le message de confirmation selon le type de session et la langue.
        string message = estAnglais
            ? (estSessionTest ? $"Test session opened for {role}." : "Authentication successful.")
            : (estSessionTest ? $"Session de test ouverte pour le rôle {role}." : "Authentification réussie.");

        // Retourne le résultat positif contenant la session.
        return new AuthResultatDto(true, message, session);
    }

    // Méthode utilitaire privée 'Base64UrlEncode' : encode un tableau d'octets au format Base64Url sans padding '='.
    private static string Base64UrlEncode(byte[] octets)
    {
        return Convert.ToBase64String(octets)
            .Replace('+', '-')
            .Replace('/', '_')
            .TrimEnd('=');
    }
}