// Importe 'System' : fournit 'ArgumentNullException' pour valider les paramètres d'entrée ; ';' termine la directive.
using System;

// Importe 'System.Threading' : fournit 'CancellationToken' pour gérer l'annulation asynchrone ; ';' termine la directive.
using System.Threading;

// Importe 'System.Threading.Tasks' : fournit 'Task<T>' pour les méthodes asynchrones ; ';' termine la directive.
using System.Threading.Tasks;

// Importe 'NetPress.Shared.Auth' : fournit 'IAuthService', 'ConnexionRequest', 'FauxLoginTestRequest' et 'AuthResultatDto' ; ';' termine la directive.
using NetPress.Shared.Auth;

// Déclare le namespace 'NetPress.Admin.Auth' : regroupe la logique de contrôle d'accès de l'espace d'administration.
namespace NetPress.Admin.Auth;

// Déclare l'enregistrement 'ResultatAccesAdmin' : regroupe l'état d'autorisation, le message d'interface et le résultat d'authentification.
public sealed record ResultatAccesAdmin(
    // Indique si l'accès à l'espace "Admin" est autorisé : 'bool' vaut 'true' ou 'false' ; ',' sépare les propriétés.
    bool AccesAutorise,

    // Message lisible pour l'interface d'administration (succès ou motif de refus) : 'string' ; ',' sépare les propriétés.
    string Message,

    // Résultat détaillé renvoyé par 'IAuthService' ('AuthResultatDto?') : '?' indique qu'il peut être null.
    AuthResultatDto? ResultatAuth
);

// Déclare la classe publique 'AuthAdminGuard' : vérifie la connexion et le droit d'accès à l'espace "Admin".
public sealed class AuthAdminGuard
{
    // Constante privée 'NomEspaceAdmin' : identifie l'espace cible "Admin" vérifié par 'EstAutorisePourEspace'.
    private const string NomEspaceAdmin = "Admin";

    // Champ privé en lecture seule '_authService' : conserve l'implémentation injectée de 'IAuthService'.
    private readonly IAuthService _authService;

    // Constructeur de 'AuthAdminGuard' : reçoit 'IAuthService authService' par injection de dépendances.
    public AuthAdminGuard(IAuthService authService)
    {
        // Vérifie que 'authService' n'est pas null : lève 'ArgumentNullException' si null.
        ArgumentNullException.ThrowIfNull(authService);

        // Affecte 'authService' au champ privé '_authService'.
        _authService = authService;
    }

    // Évalue si un 'AuthResultatDto' permet d'entrer dans l'espace "Admin" : retourne 'ResultatAccesAdmin'.
    public ResultatAccesAdmin EvaluerAcces(AuthResultatDto resultat)
    {
        // Vérifie que 'resultat' n'est pas null.
        ArgumentNullException.ThrowIfNull(resultat);

        // Refuse l'accès si la connexion a échoué ou si la session est absente.
        if (!resultat.Reussie || resultat.Session is null)
        {
            // Retourne le refus avec le message du service ou un message générique de secours.
            return new ResultatAccesAdmin(
                false,
                string.IsNullOrWhiteSpace(resultat.Message) ? "Authentification refusée." : resultat.Message,
                resultat);
        }

        // Vérifie si le rôle de la session est autorisé sur l'espace "Admin" via 'EstAutorisePourEspace'.
        bool autorise = _authService.EstAutorisePourEspace(resultat.Session.Role, NomEspaceAdmin);

        // Si le rôle n'est pas autorisé sur "Admin", refuse l'accès à l'espace d'administration.
        if (!autorise)
        {
            // Retourne un message explicite indiquant que le rôle n'a pas accès à "Admin".
            return new ResultatAccesAdmin(
                false,
                $"Accès refusé à l'espace Admin pour le rôle {resultat.Session.Role}.",
                resultat);
        }

        // Autorise l'accès à l'espace "Admin".
        return new ResultatAccesAdmin(true, "Accès autorisé à l'espace Admin.", resultat);
    }

    // Exécute 'ConnexionAsync' puis évalue l'accès à l'espace "Admin".
    public async Task<ResultatAccesAdmin> ConnecterPourAdminAsync(
        ConnexionRequest request,
        CancellationToken cancellationToken = default)
    {
        // Vérifie que 'request' n'est pas null avant d'appeler le service.
        ArgumentNullException.ThrowIfNull(request);

        // Appelle 'ConnexionAsync' de manière asynchrone : 'await' attend la réponse.
        AuthResultatDto resultat = await _authService.ConnexionAsync(request, cancellationToken);

        // Retourne l'évaluation d'accès pour l'espace "Admin".
        return EvaluerAcces(resultat);
    }

    // Exécute 'ConnexionTestParRoleAsync' puis évalue l'accès à l'espace "Admin".
    public async Task<ResultatAccesAdmin> ConnecterTestPourAdminAsync(
        FauxLoginTestRequest request,
        CancellationToken cancellationToken = default)
    {
        // Vérifie que 'request' n'est pas null avant d'appeler le service test.
        ArgumentNullException.ThrowIfNull(request);

        // Appelle 'ConnexionTestParRoleAsync' de manière asynchrone : 'await' attend la réponse.
        AuthResultatDto resultat = await _authService.ConnexionTestParRoleAsync(request, cancellationToken);

        // Retourne l'évaluation d'accès pour l'espace "Admin".
        return EvaluerAcces(resultat);
    }
}