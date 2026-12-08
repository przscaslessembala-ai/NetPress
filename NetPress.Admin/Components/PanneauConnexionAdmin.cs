// Importe 'System' : fournit 'Action', 'ArgumentNullException', 'IDisposable', 'ObjectDisposedException' et les types de base.
using System;

// Importe 'System.Threading' : fournit 'CancellationToken' pour gérer l'annulation asynchrone.
using System.Threading;

// Importe 'System.Threading.Tasks' : fournit 'Task<bool>' pour les opérations asynchrones.
using System.Threading.Tasks;

// Importe 'NetPress.Shared.Auth' : fournit 'ConnexionRequest' et 'FauxLoginTestRequest'.
using NetPress.Shared.Auth;

// Importe 'NetPress.Admin.Auth' : fournit 'EtatSessionAdmin' et 'ServiceConnexionAdmin'.
using NetPress.Admin.Auth;

// Déclare le namespace 'NetPress.Admin.Components' : regroupe les classes C# de l'interface Admin.
namespace NetPress.Admin.Components;

// Déclare la classe scellée publique 'PanneauConnexionAdmin' en C# pur (sans Blazor) et implémentant 'IDisposable'.
public sealed class PanneauConnexionAdmin : IDisposable
{
    // Champ privé en lecture seule '_serviceConnexion' : exécute la connexion, la connexion test et la déconnexion.
    private readonly ServiceConnexionAdmin _serviceConnexion;

    // Champ privé en lecture seule '_etatSession' : conserve l'état de session, le message et l'événement 'ChangementEtat'.
    private readonly EtatSessionAdmin _etatSession;

    // Champ privé '_enTraitement' : indique si une opération asynchrone est en cours.
    private bool _enTraitement;

    // Champ privé '_disposeEffectue' : évite de désabonner plusieurs fois l'événement lors de 'Dispose'.
    private bool _disposeEffectue;

    // Propriété 'Identifiant' : stocke l'identifiant saisi pour la connexion.
    public string Identifiant { get; set; } = string.Empty;

    // Propriété 'MotDePasse' : stocke le mot de passe saisi pour la connexion.
    public string MotDePasse { get; set; } = string.Empty;

    // Propriété calculée 'EnTraitement' : expose si une opération de connexion est en cours.
    public bool EnTraitement => _enTraitement;

    // Propriété calculée 'MessageEtat' : expose le message courant de la session d'administration.
    public string MessageEtat => _etatSession.MessageEtat;

    // Événement 'EtatModifie' : notifie les observateurs C# lorsqu'un changement d'état survient.
    public event Action? EtatModifie;

    // Constructeur de 'PanneauConnexionAdmin' : reçoit 'ServiceConnexionAdmin' et 'EtatSessionAdmin' et s'abonne à 'ChangementEtat'.
    public PanneauConnexionAdmin(ServiceConnexionAdmin serviceConnexion, EtatSessionAdmin etatSession)
    {
        // Vérifie que 'serviceConnexion' n'est pas null : lève 'ArgumentNullException' si null.
        ArgumentNullException.ThrowIfNull(serviceConnexion);

        // Vérifie que 'etatSession' n'est pas null : lève 'ArgumentNullException' si null.
        ArgumentNullException.ThrowIfNull(etatSession);

        // Affecte 'serviceConnexion' au champ privé '_serviceConnexion'.
        _serviceConnexion = serviceConnexion;

        // Affecte 'etatSession' au champ privé '_etatSession'.
        _etatSession = etatSession;

        // S'abonne à l'événement 'ChangementEtat' de la session d'administration.
        _etatSession.ChangementEtat += TraiterChangementEtat;
    }

    // Exécute la connexion standard via '_serviceConnexion.SeConnecterAsync'.
    public async Task<bool> SeConnecterStandardAsync(CancellationToken cancellationToken = default)
    {
        // Vérifie que l'objet n'a pas été libéré via Dispose().
        VerifierNonDispose();

        // Construit 'ConnexionRequest' avec 'Identifiant' et 'MotDePasse'.
        ConnexionRequest requete = new(Identifiant, MotDePasse);

        // Exécute l'opération asynchrone en encadrant '_enTraitement' et 'EtatModifie'.
        return await ExecuterAvecEtatTraitementAsync(
            ct => _serviceConnexion.SeConnecterAsync(requete, ct),
            cancellationToken);
    }

    // Exécute la connexion de test par rôle via '_serviceConnexion.SeConnecterTestAsync'.
    public async Task<bool> SeConnecterTestAsync(FauxLoginTestRequest requete, CancellationToken cancellationToken = default)
    {
        // Vérifie que l'objet n'a pas été libéré via Dispose().
        VerifierNonDispose();

        // Vérifie que 'requete' n'est pas null : lève 'ArgumentNullException' si null.
        ArgumentNullException.ThrowIfNull(requete);

        // Exécute la connexion test en encadrant '_enTraitement' et 'EtatModifie'.
        return await ExecuterAvecEtatTraitementAsync(
            ct => _serviceConnexion.SeConnecterTestAsync(requete, ct),
            cancellationToken);
    }

    // Ferme la session active via '_serviceConnexion.SeDeconnecter'.
    public void SeDeconnecter()
    {
        // Vérifie que l'objet n'a pas été libéré via Dispose().
        VerifierNonDispose();

        // Appelle 'SeDeconnecter' sur le service de connexion.
        _serviceConnexion.SeDeconnecter();
    }

    // Helper privé : gère l'état '_enTraitement' et la notification 'EtatModifie' autour d'une action asynchrone.
    private async Task<bool> ExecuterAvecEtatTraitementAsync(
        Func<CancellationToken, Task<bool>> actionAsync,
        CancellationToken cancellationToken)
    {
        // Active l'indicateur de traitement en cours.
        _enTraitement = true;

        // Notifie que l'état de traitement a changé.
        EtatModifie?.Invoke();

        try
        {
            // Exécute et attend la tâche asynchrone passée en paramètre.
            return await actionAsync(cancellationToken);
        }
        finally
        {
            // Réactive les contrôles une fois le traitement terminé.
            _enTraitement = false;

            // Notifie la fin du traitement.
            EtatModifie?.Invoke();
        }
    }

    // Vérifie si la classe a déjà été libérée et lève ObjectDisposedException le cas échéant.
    private void VerifierNonDispose()
    {
        if (_disposeEffectue)
        {
            throw new ObjectDisposedException(nameof(PanneauConnexionAdmin));
        }
    }

    // Propage le changement d'état de la session vers 'EtatModifie'.
    private void TraiterChangementEtat()
    {
        // Déclenche 'EtatModifie' s'il y a des abonnés.
        EtatModifie?.Invoke();
    }

    // Désabonne l'événement lors de la libération de l'objet.
    public void Dispose()
    {
        // Vérifie si 'Dispose' a déjà été exécuté.
        if (_disposeEffectue)
        {
            // Retourne immédiatement pour éviter une double libération.
            return;
        }

        // Retire 'TraiterChangementEtat' de '_etatSession.ChangementEtat'.
        _etatSession.ChangementEtat -= TraiterChangementEtat;

        // Marque l'objet comme libéré.
        _disposeEffectue = true;
    }
}