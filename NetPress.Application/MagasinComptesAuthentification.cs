// Importe 'System.Threading' : 'using' importe un espace de noms ; 'System.Threading' fournit 'CancellationToken' pour annuler une opération asynchrone ; ';' termine la directive.
using System.Threading;

// Importe 'System.Threading.Tasks' : 'using' importe un espace de noms ; 'System.Threading.Tasks' fournit 'Task<T>' pour représenter une tâche asynchrone retournant un résultat ; ';' termine la directive.
using System.Threading.Tasks;

// Déclare le namespace 'NetPress.Application.Auth' : 'namespace' regroupe les types applicatifs d'authentification ; les points '.' séparent la hiérarchie ; ';' termine la déclaration file-scoped.
namespace NetPress.Application.Auth;

// Déclare l'interface publique 'ICompteAuthStore' : 'public' rend l'interface visible aux autres projets ; 'interface' définit un contrat d'accès aux comptes sans dépendre de la base de données.
public interface ICompteAuthStore
{
    // Déclare 'TrouverParIdentifiantAsync' : retourne 'Task<CompteAuthEnregistrement?>' ('?' indique que le résultat peut être 'null' si introuvable), prend 'string identifiant' et 'CancellationToken cancellationToken = default' ; ';' termine la signature.
    Task<CompteAuthEnregistrement?> TrouverParIdentifiantAsync(string identifiant, CancellationToken cancellationToken = default);
}