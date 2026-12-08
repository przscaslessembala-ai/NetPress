// Importe 'System' : fournit 'Action', 'object', 'string' et 'ArgumentNullException' ; ';' termine la directive.
using System;

// Importe 'NetPress.Shared.Auth' : fournit les contrats partagés d'authentification ; ';' termine la directive.
using NetPress.Shared.Auth;

// Déclare le namespace 'NetPress.Admin.Auth' : regroupe la gestion de session et d'accès de 'NetPress.Admin'.
namespace NetPress.Admin.Auth;

// Déclare la classe scellée publique 'EtatSessionAdmin' : conserve en mémoire la session active dans l'espace d'administration.
public sealed class EtatSessionAdmin
{
    // Propriété 'SessionActuelle' : stocke l'objet de session authentifiée en cours ('null' si personne n'est connecté).
    public SessionUtilisateurDto? SessionActuelle { get; private set; }

    // Propriété 'MessageEtat' : conserve le dernier message d'état ou d'erreur lié à la session d'administration.
    public string MessageEtat { get; private set; } = "Aucune session active.";

    // Événement 'ChangementEtat' : permet aux abonnés d'être notifiés quand la session change.
    public event Action? ChangementEtat;

    // Propriété calculée 'EstConnecte' : retourne 'true' uniquement si 'SessionActuelle' n'est pas null.
    public bool EstConnecte => SessionActuelle is not null;

    // Enregistre une nouvelle session autorisée pour l'espace "Admin" et notifie les abonnés.
    public void OuvrirSession(SessionUtilisateurDto? session, string message)
    {
        // Si 'session' est null, ferme proprement la session au lieu d'enregistrer une session vide.
        if (session is null)
        {
            FermerSession(string.IsNullOrWhiteSpace(message) ? "Aucune session valide fournie." : message);
            return;
        }

        // Affecte l'objet de session reçu à 'SessionActuelle'.
        SessionActuelle = session;

        // Met à jour 'MessageEtat' (ou un message par défaut si 'message' est vide ou null).
        MessageEtat = string.IsNullOrWhiteSpace(message) ? "Session administrateur ouverte." : message;

        // Déclenche l'événement 'ChangementEtat' si des abonnés sont inscrits ('?.Invoke()').
        ChangementEtat?.Invoke();
    }

    // Réinitialise la session en cours (déconnexion ou refus d'accès) et notifie les abonnés.
    public void FermerSession(string message)
    {
        // Efface la session active en mettant 'SessionActuelle' à 'null'.
        SessionActuelle = null;

        // Met à jour 'MessageEtat' avec la raison de la fermeture ou un message par défaut.
        MessageEtat = string.IsNullOrWhiteSpace(message) ? "Session fermée." : message;

        // Déclenche l'événement 'ChangementEtat' pour mettre à jour l'affichage.
        ChangementEtat?.Invoke();
    }
}