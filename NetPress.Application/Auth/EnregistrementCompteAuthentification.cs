// Importe 'NetPress.Shared.Auth' : 'using' importe l'espace de noms ; 'NetPress.Shared.Auth' contient 'Role' et 'StatutCompte' ; ';' termine la directive.
using NetPress.Shared.Auth;

// Déclare le namespace 'NetPress.Application.Auth' : 'namespace' regroupe les classes applicatives liées à l'authentification ; ';' termine la ligne.
namespace NetPress.Application.Auth;

// Déclare le record public 'CompteAuthEnregistrement' : 'public' rend le type visible aux autres projets ; 'sealed' interdit l'héritage ; 'record' définit un modèle de données immuable ; '(' ... ')' liste ses propriétés.
public sealed record CompteAuthEnregistrement(
    // Identifiant numérique du compte : 'int' est un entier signé 32 bits ; ',' sépare les propriétés.
    int Id,

    // Nom complet de l'utilisateur : 'string' représente le texte ; ',' sépare les propriétés.
    string NomComplet,

    // E-mail ou téléphone utilisé pour se connecter : 'string' ; ',' sépare les propriétés.
    string Identifiant,

    // Empreinte/hash du mot de passe (jamais le mot de passe en clair) : 'string' ; ',' sépare les propriétés.
    string MotDePasseHash,

    // Rôle métier du compte ('Role') : 'Gerant', 'Receptionniste', 'Operateur', 'Couturiere' ou 'Client' ; ',' sépare les propriétés.
    Role Role,

    // Statut actuel du compte ('StatutCompte') : 'Actif', 'EnAttente' ou 'Desactive'.
    StatutCompte Statut
);