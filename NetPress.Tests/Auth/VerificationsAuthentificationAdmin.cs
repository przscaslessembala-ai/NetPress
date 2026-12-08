// ============================================================================
// MODULE 1 : IMPORTATION ET ESPACE DE NOMS
// ============================================================================
using // Mot-clé 'using' : importe un espace de noms pour utiliser ses types directement.
System; // Espace de noms 'System' (fournit 'InvalidOperationException' et 'ArgumentNullException'). ';' : fin d'instruction.

namespace // Mot-clé 'namespace' : déclare l'espace de noms logique du fichier.
NetPress.Tests.Auth; // Nom de l'espace de noms 'NetPress.Tests.Auth' (syntaxe file-scoped terminée par ';').

// ============================================================================
// MODULE 2 : CLASSE UTILITAIRE D'ASSERTIONS ADMIN
// ============================================================================
public // Mot-clé 'public' : rend la classe accessible depuis l'extérieur.
static // Mot-clé 'static' : classe statique (non instanciable, membres appelés directement sur le type).
class // Mot-clé 'class' : déclare une classe.
AssertionsAuthAdmin // Nom de la classe utilitaire d'assertions.
{ // Symbole '{' : ouvre le corps de 'AssertionsAuthAdmin'.

    // ========================================================================
    // MODULE 3 : ASSERTION VRAIE (DoitEtreVrai)
    // ========================================================================
    public // Mot-clé 'public' : méthode accessible depuis l'extérieur.
    static // Mot-clé 'static' : méthode statique liée à 'AssertionsAuthAdmin'.
    void // Mot-clé 'void' : ne retourne aucune valeur.
    DoitEtreVrai // Nom de la méthode d'assertion positive.
    ( // Symbole '(' : ouvre la liste des paramètres.
        bool // Type booléen ('true' ou 'false').
        condition // Nom du premier paramètre : condition attendue vraie.
        , // Symbole ',' : sépare les paramètres.
        string // Type 'string' (chaîne de caractères).
        messageErreur // Nom du second paramètre : message explicite en cas d'échec.
    ) // Symbole ')' : ferme la liste des paramètres.
    { // Symbole '{' : ouvre le corps de 'DoitEtreVrai'.

        ArgumentNullException // Type d'exception 'ArgumentNullException'.
        . // Symbole '.' : accède au membre statique 'ThrowIfNull'.
        ThrowIfNull // Fonction/méthode statique : lève 'ArgumentNullException' si 'messageErreur' est 'null'.
        ( // Symbole '(' : ouvre l'argument.
            messageErreur // Argument contrôlé.
        ) // Symbole ')' : ferme l'argument.
        ; // Symbole ';' : fin d'instruction.

        if // Mot-clé 'if' : structure conditionnelle.
        ( // Symbole '(' : ouvre la condition.
            ! // Symbole '!' : opérateur de négation logique (inverse le booléen).
            condition // Expression booléenne évaluée.
        ) // Symbole ')' : ferme la condition.
        { // Symbole '{' : ouvre le bloc exécuté si '!condition' est vrai (donc 'condition' faux).

            throw // Mot-clé 'throw' : lève une exception qui interrompt l'exécution courante.
            new // Mot-clé 'new' : instancie un nouvel objet exception.
            InvalidOperationException // Type d'exception 'InvalidOperationException'.
            ( // Symbole '(' : ouvre les arguments du constructeur.
                messageErreur // Message transmis à l'exception.
            ) // Symbole ')' : ferme les arguments.
            ; // Symbole ';' : fin d'instruction.

        } // Symbole '}' : ferme le bloc 'if'.

    } // Symbole '}' : ferme le corps de 'DoitEtreVrai'.

    // ========================================================================
    // MODULE 4 : ASSERTION FAUSSE (DoitEtreFaux)
    // ========================================================================
    public // Mot-clé 'public' : méthode accessible depuis l'extérieur.
    static // Mot-clé 'static' : méthode statique liée à 'AssertionsAuthAdmin'.
    void // Mot-clé 'void' : ne retourne aucune valeur.
    DoitEtreFaux // Nom de la méthode d'assertion négative.
    ( // Symbole '(' : ouvre la liste des paramètres.
        bool // Type booléen ('true' ou 'false').
        condition // Nom du premier paramètre : condition attendue fausse.
        , // Symbole ',' : sépare les paramètres.
        string // Type 'string' (chaîne de caractères).
        messageErreur // Nom du second paramètre : message explicite en cas d'échec.
    ) // Symbole ')' : ferme la liste des paramètres.
    { // Symbole '{' : ouvre le corps de 'DoitEtreFaux'.

        DoitEtreVrai // Appelle la méthode 'DoitEtreVrai' pour réutiliser la logique de contrôle.
        ( // Symbole '(' : ouvre les arguments.
            ! // Symbole '!' : inverse 'condition' ('true' devient 'false' et vice versa).
            condition // Condition inversée passée à 'DoitEtreVrai'.
            , // Symbole ',' : sépare les arguments.
            messageErreur // Message d'erreur transmis à 'DoitEtreVrai'.
        ) // Symbole ')' : ferme les arguments.
        ; // Symbole ';' : fin d'instruction.

    } // Symbole '}' : ferme le corps de 'DoitEtreFaux'.

} // Symbole '}' : ferme le corps de 'AssertionsAuthAdmin'.