// Importe 'System' : fournit 'ArgumentNullException' et les types de base ; ';' termine la directive.
using System;

// Importe 'NetPress.Shared.Auth' : fournit 'IAuthService' et l'énumération 'Role' ; ';' termine la directive.
using NetPress.Shared.Auth;

// Déclare le namespace 'NetPress.Admin.Auth' : regroupe les règles d'accès et de session de 'NetPress.Admin'.
namespace NetPress.Admin.Auth;

// Déclare la classe scellée publique 'ControleAccesEspaceAdmin' : centralise les vérifications RBAC de l'espace "Admin".
public sealed class ControleAccesEspaceAdmin
{
    // Constante privée 'EspaceAdmin' : identifie l'espace d'administration contrôlé par RBAC.
    private const string EspaceAdmin = "Admin";

    // Champ privé en lecture seule '_authService' : évalue l'autorisation d'un rôle sur un espace donné.
    private readonly IAuthService _authService;

    // Champ privé en lecture seule '_etatSession' : fournit la session active de l'espace d'administration.
    private readonly EtatSessionAdmin _etatSession;

    // Constructeur de 'ControleAccesEspaceAdmin' : reçoit 'IAuthService' et 'EtatSessionAdmin' par injection de dépendances.
    public ControleAccesEspaceAdmin(IAuthService authService, EtatSessionAdmin etatSession)
    {
        // Vérifie que 'authService' n'est pas null : lève 'ArgumentNullException' si null.
        ArgumentNullException.ThrowIfNull(authService);

        // Vérifie que 'etatSession' n'est pas null : lève 'ArgumentNullException' si null.
        ArgumentNullException.ThrowIfNull(etatSession);

        // Affecte 'authService' au champ privé '_authService'.
        _authService = authService;

        // Affecte 'etatSession' au champ privé '_etatSession'.
        _etatSession = etatSession;
    }

    // Vérifie si un 'Role' donné est autorisé sur l'espace "Admin".
    public bool RoleAutoriseSurAdmin(Role role)
    {
        // Délègue la vérification RBAC à '_authService.EstAutorisePourEspace' pour l'espace "Admin".
        return _authService.EstAutorisePourEspace(role, EspaceAdmin);
    }

    // Vérifie si la session actuellement ouverte dans '_etatSession' est active.
    public bool SessionActiveEstValide()
    {
        // Retourne 'true' uniquement si 'EstConnecte' est vrai et 'SessionActuelle' n'est pas null.
        return _etatSession.EstConnecte && _etatSession.SessionActuelle is not null;
    }

    // Vérifie globalement si la session courante est valide ET si son rôle a accès à l'espace "Admin".
    public bool PeutAccederAEspaceAdmin()
    {
        // Si la session n'est pas valide ou n'a pas de session courante, l'accès est refusé.
        if (!SessionActiveEstValide() || _etatSession.SessionActuelle is null)
        {
            return false;
        }

        // Vérifie le rôle porté par la session active sur l'espace "Admin".
        return RoleAutoriseSurAdmin(_etatSession.SessionActuelle.Role);
    }
}