// Importe l'espace de noms 'System.Threading' : 'using' importe un namespace ; 'System.Threading' fournit 'CancellationToken' pour annuler une opération asynchrone ; ';' termine la directive.
using System.Threading; // Fin de l'importation de 'System.Threading'.

// Importe l'espace de noms 'System.Threading.Tasks' : 'using' importe un namespace ; 'System.Threading.Tasks' fournit 'Task<T>' qui représente une tâche asynchrone retournant un résultat ; ';' termine la directive.
using System.Threading.Tasks; // Fin de l'importation de 'System.Threading.Tasks'.

// Déclare l'espace de noms 'NetPress.Shared.Auth' : 'namespace' regroupe les types liés à l'authentification ; les points '.' séparent la hiérarchie ; ';' termine la déclaration file-scoped.
namespace NetPress.Shared.Auth; // Fin de la déclaration du namespace 'NetPress.Shared.Auth'.

// Déclare l'interface publique 'IAuthService' : 'public' rend l'interface visible aux autres projets ; 'interface' définit un contrat de signatures sans corps ; 'IAuthService' suit la convention C# du préfixe 'I'.
public interface IAuthService // Ouvre le bloc de déclaration de l'interface 'IAuthService' avec l'accolade '{'.
{ // Début du corps de 'IAuthService'.
    // Déclare la méthode 'ConnexionAsync' : 'Task<AuthResultatDto>' est le type de retour asynchrone ; 'ConnexionAsync' est le nom de la méthode ; '(' ... ')' contient les paramètres 'ConnexionRequest request' et 'CancellationToken cancellationToken = default' ; ';' termine la signature.
    Task<AuthResultatDto> ConnexionAsync(ConnexionRequest request, CancellationToken cancellationToken = default); // Signature de 'ConnexionAsync'.

    // Déclare la méthode 'ConnexionTestParRoleAsync' : retourne 'Task<AuthResultatDto>', prend 'FauxLoginTestRequest request' et 'CancellationToken cancellationToken = default' ; permet d'ouvrir une session de test selon le rôle cible ; ';' termine la signature.
    Task<AuthResultatDto> ConnexionTestParRoleAsync(FauxLoginTestRequest request, CancellationToken cancellationToken = default); // Signature de 'ConnexionTestParRoleAsync'.

    // Déclare la méthode 'EstAutorisePourEspace' : 'bool' est le type booléen retourné ('true' ou 'false') ; prend 'Role role' et 'string espace' ("Admin", "Employee", "Customer") ; ';' termine la signature.
    bool EstAutorisePourEspace(Role role, string espace); // Signature de 'EstAutorisePourEspace'.
} // Ferme le bloc de déclaration de l'interface 'IAuthService' avec l'accolade '}'.