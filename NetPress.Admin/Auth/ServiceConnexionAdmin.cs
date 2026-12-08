// Importe 'System' : fournit 'ArgumentNullException' pour vérifier les paramètres reçus ; ';' termine la directive.
using System;

// Importe 'System.Threading' : fournit 'CancellationToken' pour gérer l'annulation asynchrone ; ';' termine la directive.
using System.Threading;

// Importe 'System.Threading.Tasks' : fournit 'Task<bool>' pour les opérations asynchrones ; ';' termine la directive.
using System.Threading.Tasks;

// Importe 'NetPress.Shared.Auth' : fournit 'ConnexionRequest' et 'FauxLoginTestRequest' ; ';' termine la directive.
using NetPress.Shared.Auth;

// Déclare le namespace 'NetPress.Admin.Auth' : regroupe les services d'authentification et de session de 'NetPress.Admin'.
namespace NetPress.Admin.Auth;

// Déclare la classe scellée publique 'ServiceConnexionAdmin' : coordonne 'AuthAdminGuard' et 'EtatSessionAdmin' pour l'espace "Admin".
public sealed class ServiceConnexionAdmin
{
    // Champ privé en lecture seule '_guard' : vérifie la connexion et l'autorisation sur l'espace "Admin".
    private readonly AuthAdminGuard _guard;

    // Champ privé en lecture seule '_etatSession' : conserve la session active et le message d'état.
    private readonly EtatSessionAdmin _etatSession;

    // Constructeur de 'ServiceConnexionAdmin' : reçoit 'AuthAdminGuard' et 'EtatSessionAdmin' par injection de dépendances.
    public ServiceConnexionAdmin(AuthAdminGuard guard, EtatSessionAdmin etatSession)
    {
        // Vérifie que 'guard' n'est pas null : lève 'ArgumentNullException' si null.
        ArgumentNullException.ThrowIfNull(guard);

        // Vérifie que 'etatSession' n'est pas null : lève 'ArgumentNullException' si null.
        ArgumentNullException.ThrowIfNull(etatSession);

        // Affecte 'guard' au champ privé '_guard'.
        _guard = guard;

        // Affecte 'etatSession' au champ privé '_etatSession'.
        _etatSession = etatSession;
    }

    // Tente une connexion standard : ouvre la session si autorisé sur "Admin", sinon ferme la session ; retourne 'true' si autorisé.
    public async Task<bool> SeConnecterAsync(ConnexionRequest request, CancellationToken cancellationToken = default)
    {
        // Vérifie que 'request' n'est pas null avant d'appeler '_guard'.
        ArgumentNullException.ThrowIfNull(request);

        // Appelle 'ConnecterPourAdminAsync' sur '_guard' : 'await' attend la fin de la vérification.
        ResultatAccesAdmin resultat = await _guard.ConnecterPourAdminAsync(request, cancellationToken);

        // Applique le résultat sur '_etatSession' et retourne 'true' si l'accès est accordé.
        return AppliquerResultatConnexion(resultat);
    }

    // Tente une connexion de test par rôle : ouvre la session si autorisé sur "Admin", sinon ferme la session ; retourne 'true' si autorisé.
    public async Task<bool> SeConnecterTestAsync(FauxLoginTestRequest request, CancellationToken cancellationToken = default)
    {
        // Vérifie que 'request' n'est pas null avant d'appeler '_guard'.
        ArgumentNullException.ThrowIfNull(request);

        // Appelle 'ConnecterTestPourAdminAsync' sur '_guard' : 'await' attend la fin du test.
        ResultatAccesAdmin resultat = await _guard.ConnecterTestPourAdminAsync(request, cancellationToken);

        // Applique le résultat sur '_etatSession' et retourne 'true' si la session de test admin est ouverte.
        return AppliquerResultatConnexion(resultat);
    }

    // Ferme explicitement la session active dans l'espace d'administration (déconnexion).
    public void SeDeconnecter()
    {
        // Appelle 'FermerSession' sur '_etatSession' avec un message clair de déconnexion.
        _etatSession.FermerSession("Déconnexion effectuée.");
    }

    // Méthode privée partagée : met à jour '_etatSession' selon 'ResultatAccesAdmin' et retourne 'true' si autorisé.
    private bool AppliquerResultatConnexion(ResultatAccesAdmin resultat)
    {
        // Si l'accès à l'espace "Admin" est refusé ou si la session est absente, ferme la session et retourne 'false'.
        if (!resultat.AccesAutorise || resultat.ResultatAuth?.Session is null)
        {
            // Réinitialise la session et enregistre le message de refus dans '_etatSession'.
            _etatSession.FermerSession(resultat.Message);

            // Retourne 'false' pour indiquer que l'entrée dans l'espace "Admin" est refusée.
            return false;
        }

        // Ouvre la session dans '_etatSession' avec la session validée et le message de confirmation.
        _etatSession.OuvrirSession(resultat.ResultatAuth.Session, resultat.Message);

        // Retourne 'true' pour indiquer que l'accès à l'espace "Admin" est accordé.
        return true;
    }
}