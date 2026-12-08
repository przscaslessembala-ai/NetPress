// ============================================================================
// MODULE 1 : IMPORTATION ET ESPACE DE NOMS
// ============================================================================
using // Mot-clé 'using' : importe un espace de noms pour utiliser ses types directement.
NetPress.Application.Auth; // Espace de noms 'NetPress.Application.Auth' (fournit 'ICompteAuthStore' et 'CompteAuthEnregistrement'). ';' : fin d'instruction.

namespace // Mot-clé 'namespace' : déclare l'espace de noms logique du fichier.
NetPress.Tests.Auth; // Nom de l'espace de noms 'NetPress.Tests.Auth' (déclaration file-scoped terminée par ';').

// ============================================================================
// MODULE 2 : DÉCLARATION DE LA CLASSE ET STOCKAGE EN MÉMOIRE
// ============================================================================
public // Mot-clé 'public' : rend la classe accessible depuis l'extérieur.
sealed // Mot-clé 'sealed' : interdit à d'autres classes d'hériter de 'FauxCompteAuthStore'.
class // Mot-clé 'class' : définit un type référence (classe).
FauxCompteAuthStore // Nom de la classe.
: // Symbole ':' : indique que la classe implémente l'interface qui suit.
ICompteAuthStore // Interface 'ICompteAuthStore' ('I' indique une interface).
{ // Symbole '{' : ouvre le corps de la classe 'FauxCompteAuthStore'.

    private // Mot-clé 'private' : restreint l'accès au champ à l'intérieur de 'FauxCompteAuthStore'.
    readonly // Mot-clé 'readonly' : empêche de réaffecter ce champ après son initialisation.
    Dictionary<string, CompteAuthEnregistrement> // Type générique 'Dictionary<TKey, TValue>' : clé 'string', valeur 'CompteAuthEnregistrement' ; '<' et '>' délimitent les paramètres génériques.
    _comptesParIdentifiant // Nom du champ privé ('_' préfixe conventionnel des champs privés).
    = // Symbole '=' : opérateur d'affectation (assigne la valeur de droite au champ).
    new // Mot-clé 'new' : instancie (crée) un nouvel objet en mémoire.
    ( // Symbole '(' : ouvre la liste des arguments du constructeur.
        StringComparer // Type 'StringComparer' : fournit des comparateurs de chaînes de caractères.
        . // Symbole '.' : accède au membre statique 'OrdinalIgnoreCase'.
        OrdinalIgnoreCase // Propriété statique : compare les chaînes en ignorant la casse (majuscules/minuscules).
    ) // Symbole ')' : ferme la liste des arguments du constructeur.
    ; // Symbole ';' : termine la déclaration et l'initialisation du champ.

    // ========================================================================
    // MODULE 3 : AJOUT DE COMPTE EN MÉMOIRE (AjouterCompte)
    // ========================================================================
    public // Mot-clé 'public' : rend la méthode accessible depuis l'extérieur.
    void // Mot-clé 'void' : indique que la méthode ne retourne aucune valeur.
    AjouterCompte // Nom de la méthode.
    ( // Symbole '(' : ouvre la liste des paramètres.
        CompteAuthEnregistrement // Type du paramètre.
        compte // Nom du paramètre.
    ) // Symbole ')' : ferme la liste des paramètres.
    { // Symbole '{' : ouvre le corps de 'AjouterCompte'.

        ArgumentNullException // Type d'exception 'ArgumentNullException'.
        . // Symbole '.' : accède à la méthode statique 'ThrowIfNull'.
        ThrowIfNull // Fonction/méthode statique : vérifie si l'argument est 'null' et lève 'ArgumentNullException' si oui.
        ( // Symbole '(' : ouvre l'argument de 'ThrowIfNull'.
            compte // Argument vérifié.
        ) // Symbole ')' : ferme l'argument de 'ThrowIfNull'.
        ; // Symbole ';' : fin d'instruction.

        _comptesParIdentifiant // Champ dictionnaire '_comptesParIdentifiant'.
        [ // Symbole '[' : ouvre l'indexeur du dictionnaire (clé).
            compte // Objet 'compte'.
            . // Symbole '.' : accède à la propriété 'Identifiant'.
            Identifiant // Propriété 'Identifiant' (type 'string') de 'compte'.
            . // Symbole '.' : accède à la méthode 'Trim'.
            Trim // Fonction/méthode 'Trim()' : supprime les espaces en début et fin de chaîne.
            ( // Symbole '(' : ouvre les arguments de 'Trim'.
            ) // Symbole ')' : ferme les arguments de 'Trim' (aucun argument).
        ] // Symbole ']' : ferme l'indexeur du dictionnaire.
        = // Symbole '=' : affecte 'compte' à la clé calculée dans '_comptesParIdentifiant'.
        compte // Valeur stockée dans le dictionnaire.
        ; // Symbole ';' : fin d'instruction.

    } // Symbole '}' : ferme le corps de 'AjouterCompte'.

    // ========================================================================
    // MODULE 4 : RECHERCHE ASYNCHRONE PAR IDENTIFIANT (TrouverParIdentifiantAsync)
    // ========================================================================
    public // Mot-clé 'public' : rend la méthode accessible depuis l'extérieur.
    Task<CompteAuthEnregistrement?> // Type de retour 'Task<T>' (tâche asynchrone) contenant 'CompteAuthEnregistrement?' ; '?' rend le type référence nullable.
    TrouverParIdentifiantAsync // Nom de la méthode.
    ( // Symbole '(' : ouvre la liste des paramètres.
        string // Type 'string' (chaîne de caractères).
        identifiant // Nom du premier paramètre.
        , // Symbole ',' : sépare les paramètres.
        CancellationToken // Type 'CancellationToken' : jeton permettant l'annulation d'une opération asynchrone.
        cancellationToken // Nom du second paramètre.
        = // Symbole '=' : indique une valeur par défaut pour le paramètre.
        default // Mot-clé 'default' : valeur par défaut du type ('CancellationToken.None').
    ) // Symbole ')' : ferme la liste des paramètres.
    { // Symbole '{' : ouvre le corps de 'TrouverParIdentifiantAsync'.

        cancellationToken // Paramètre 'cancellationToken'.
        . // Symbole '.' : accède à la méthode 'ThrowIfCancellationRequested'.
        ThrowIfCancellationRequested // Fonction/méthode : lève 'OperationCanceledException' si l'annulation a été demandée.
        ( // Symbole '(' : ouvre les arguments.
        ) // Symbole ')' : ferme les arguments (aucun argument).
        ; // Symbole ';' : fin d'instruction.

        string // Type 'string' de la variable locale 'cle'.
        cle // Nom de la variable locale.
        = // Symbole '=' : opérateur d'affectation.
        identifiant // Paramètre 'identifiant'.
        ?. // Opérateur d'accès conditionnel nul '?.' : appelle 'Trim()' seulement si 'identifiant' n'est pas 'null' ; sinon l'expression vaut 'null'.
        Trim // Fonction/méthode 'Trim()' : enlève les espaces en début et fin de chaîne.
        ( // Symbole '(' : ouvre les arguments de 'Trim'.
        ) // Symbole ')' : ferme les arguments de 'Trim'.
        ?? // Opérateur de coalescence nulle '??' : prend la valeur de gauche si non 'null', sinon la valeur de droite.
        string // Type 'string'.
        . // Symbole '.' : accède au membre statique 'Empty'.
        Empty // Propriété statique 'string.Empty' : chaîne vide "".
        ; // Symbole ';' : fin d'instruction.

        return // Mot-clé 'return' : renvoie la valeur calculée à l'appelant.
        Task // Classe 'Task' (espace de noms 'System.Threading.Tasks').
        . // Symbole '.' : accède à la méthode statique 'FromResult'.
        FromResult // Fonction/méthode statique 'Task.FromResult<T>(T result)' : retourne une 'Task<T>' déjà complétée avec la valeur fournie.
        ( // Symbole '(' : ouvre l'argument de 'Task.FromResult'.

            _comptesParIdentifiant // Champ dictionnaire '_comptesParIdentifiant'.
            . // Symbole '.' : accède à la méthode 'TryGetValue'.
            TryGetValue // Fonction/méthode 'TryGetValue' : cherche la clé ; retourne 'true' et remplit 'out compte' si trouvée, sinon 'false'.
            ( // Symbole '(' : ouvre les arguments de 'TryGetValue'.
                cle // Premier argument : clé recherchée ('string').
                , // Symbole ',' : sépare les arguments.
                out // Mot-clé 'out' : indique un argument de sortie renseigné par 'TryGetValue'.
                CompteAuthEnregistrement? // Type de la variable de sortie ('CompteAuthEnregistrement?', nullable).
                compte // Nom de la variable de sortie.
            ) // Symbole ')' : ferme les arguments de 'TryGetValue'.
            ? // Opérateur ternaire '?' : si 'TryGetValue' retourne 'true', évalue la branche suivante.
            compte // Branche vraie : retourne 'compte'.
            : // Symbole ':' de l'opérateur ternaire : sépare la branche vraie de la branche fausse.
            null // Mot-clé 'null' : branche fausse (aucun compte trouvé -> 'null').

        ) // Symbole ')' : ferme l'argument de 'Task.FromResult'.
        ; // Symbole ';' : fin de l'instruction 'return'.

    } // Symbole '}' : ferme le corps de 'TrouverParIdentifiantAsync'.

} // Symbole '}' : ferme le corps de la classe 'FauxCompteAuthStore'.