// Importe 'System' : fournit 'ArgumentNullException' pour valider les paramètres d'entrée ; ';' termine la directive.
using System;

// Importe 'NetPress.Shared.Auth' : fournit l'énumération 'Role' ; ';' termine la directive.
using NetPress.Shared.Auth;

// Déclare le namespace 'NetPress.Admin.Auth' : regroupe les vérifications de sécurité et de session de 'NetPress.Admin'.
namespace NetPress.Admin.Auth;

// Déclare la classe scellée publique 'VerificateurActionAdmin' : vérifie qu'une action Admin dispose d'une session valide et d'un rôle autorisé.
public sealed class VerificateurActionAdmin
{
    // Champ privé en lecture seule '_controleAcces' : vérifie l'autorisation RBAC sur l'espace "Admin" et la validité de la session.
    private readonly ControleAccesEspaceAdmin _controleAcces;

    // Champ privé en lecture seule '_etatSession' : fournit l'état courant de la session d'administration.
    private readonly EtatSessionAdmin _etatSession;

    // Constructeur de 'VerificateurActionAdmin' : reçoit 'ControleAccesEspaceAdmin' et 'EtatSessionAdmin' par injection de dépendances.
    public VerificateurActionAdmin(ControleAccesEspaceAdmin controleAcces, EtatSessionAdmin etatSession)
    {
        // Vérifie que 'controleAcces' n'est pas null : lève 'ArgumentNullException' si null.
        ArgumentNullException.ThrowIfNull(controleAcces);

        // Vérifie que 'etatSession' n'est pas null : lève 'ArgumentNullException' si null.
        ArgumentNullException.ThrowIfNull(etatSession);

        // Affecte 'controleAcces' au champ privé '_controleAcces'.
        _controleAcces = controleAcces;

        // Affecte 'etatSession' au champ privé '_etatSession'.
        _etatSession = etatSession;
    }

    // Vérifie si un rôle donné peut exécuter une action d'administration avec une session active.
    public bool PeutExecuterAction(Role role)
    {
        // Vérifie d'abord que la session active est valide ('EstConnecte' et 'SessionActuelle' non null).
        if (!_controleAcces.SessionActiveEstValide())
        {
            // Retourne 'false' si aucune session active n'est ouverte.
            return false;
        }

        // Retourne 'true' uniquement si le rôle est autorisé sur l'espace "Admin".
        return _controleAcces.RoleAutoriseSurAdmin(role);
    }

    // Retourne un message explicatif clair indiquant si l'action est autorisée ou refusée pour le rôle donné.
    public string DiagnostiquerAcces(Role role)
    {
        // Vérifie si la session active est valide avant d'évaluer le rôle.
        if (!_controleAcces.SessionActiveEstValide())
        {
            // Retourne un message indiquant l'absence de session active.
            return "Accès refusé : aucune session active dans l'espace Admin.";
        }

        // Vérifie si le rôle est autorisé sur l'espace "Admin".
        if (!_controleAcces.RoleAutoriseSurAdmin(role))
        {
            // Retourne un message précis mentionnant le rôle concerné.
            return $"Accès refusé : le rôle '{role}' n'est pas autorisé sur l'espace Admin.";
        }

        // Retourne un message de confirmation lorsque session et rôle sont valides.
        return $"Accès autorisé pour le rôle '{role}' sur l'espace Admin ({_etatSession.MessageEtat}).";
    }
}