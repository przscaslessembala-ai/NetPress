// ============================================================================
// MODULE 1 : IMPORTATIONS ET ESPACE DE NOMS
// ============================================================================
using // Mot-clé 'using' : importe un espace de noms pour utiliser ses types directement.
NetPress.Application.Finances; // Espace de noms 'NetPress.Application.Finances' (fournit 'RapportFinancier' et 'EmployeFinancier'). ';' : fin d'instruction.

using // Mot-clé 'using' : importe un espace de noms.
NetPress.Infrastructure.Finances; // Espace de noms 'NetPress.Infrastructure.Finances' (fournit 'GenerateurRapportPdf'). ';' : fin d'instruction.

using // Mot-clé 'using' : importe un espace de noms.
NetPress.Infrastructure.Tickets; // Espace de noms 'NetPress.Infrastructure.Tickets' (fournit 'GenerateurQrCode'). ';' : fin d'instruction.

namespace // Mot-clé 'namespace' : déclare l'espace de noms logique du fichier.
NetPress.Tests.Tickets; // Nom de l'espace de noms 'NetPress.Tests.Tickets' (syntaxe file-scoped terminée par ';').

// ============================================================================
// MODULE 2 : CLASSE DE TESTS UNITAIRES (QR CODE & RAPPORT PDF)
// ============================================================================
/// <summary>Vérifie les propriétés minimales des QR de commande et des rapports PDF.</summary> // Commentaire XML de documentation.
public // Mot-clé 'public' : rend la classe accessible.
sealed // Mot-clé 'sealed' : interdit l'héritage de 'TestsTicketsEtRapports'.
class // Mot-clé 'class' : déclare une classe.
TestsTicketsEtRapports // Nom de la classe de test.
{ // Symbole '{' : ouvre le corps de 'TestsTicketsEtRapports'.

    // ========================================================================
    // MODULE 3 : TEST 1 — GÉNÉRATION SVG ACCESSIBLE D'UN QR VALIDE
    // ========================================================================
    /// <summary>Le numéro de commande accepté produit un SVG affichable et étiqueté.</summary>
    [Fact] // Attribut xUnit : marque la méthode comme un test unitaire.
    public // Mot-clé 'public' : méthode de test accessible au runner.
    void // Mot-clé 'void' : aucun retour.
    QrCommandeProduitUnSvgAccessible // Nom du test.
    ( // Symbole '(' : ouvre les paramètres.
    ) // Symbole ')' : ferme les paramètres.
    { // Symbole '{' : ouvre le corps du test.

        string // Type 'string' (chaîne de caractères).
        svg // Variable locale 'svg'.
        = // Symbole '=' : affectation.
        GenerateurQrCode // Classe statique 'GenerateurQrCode'.
        . // Symbole '.' : accède à la méthode statique 'CreerSvg'.
        CreerSvg // Fonction/méthode statique produisant le SVG du QR code.
        ( // Symbole '(' : ouvre l'argument.
            "NP-2026-00001" // Chaîne littérale : numéro de commande valide au format NP-AAAA-NNNNN.
        ) // Symbole ')' : ferme l'argument.
        ; // Symbole ';' : fin d'instruction.

        Assert.Contains("<svg", svg); // Vérifie que la balise '<svg' est présente dans 'svg'.
        Assert.Contains("viewBox=\"0 0 29 29\"", svg); // Vérifie l'attribut 'viewBox' ; '\"' échappe les guillemets dans la chaîne.
        Assert.Contains("aria-label=\"QR code de commande NP-2026-00001\"", svg); // Vérifie l'accessibilité ('aria-label').
        Assert.Contains("<path", svg); // Vérifie que le tracé vectoriel '<path' est généré.

    } // Symbole '}' : ferme 'QrCommandeProduitUnSvgAccessible'.

    // ========================================================================
    // MODULE 4 : TEST 2 — REJET D'UN NUMÉRO DE COMMANDE INVALIDE
    // ========================================================================
    /// <summary>Un numéro qui ne respecte pas la convention NetPress est refusé.</summary>
    [Fact] // Attribut xUnit.
    public // Mot-clé 'public'.
    void // Mot-clé 'void'.
    QrCommandeRefuseUnNumeroInvalide // Nom du test.
    ( // Symbole '('.
    ) // Symbole ')'.
    { // Symbole '{'.

        Assert // Classe d'assertions xUnit.
        . // Symbole '.'.
        Throws // Méthode générique d'assertion vérifiant qu'une exception est levée.
        < // Symbole '<' : ouvre le type d'exception attendu.
        ArgumentException // Type d'exception 'ArgumentException'.
        > // Symbole '>' : ferme le type générique.
        ( // Symbole '(' : ouvre l'argument (délégué action).
            ( // Symbole '(' : début des paramètres de la lambda.
            ) // Symbole ')' : fin des paramètres de la lambda (aucun paramètre).
            => // Opérateur lambda '=>' : définit une fonction anonyme exécutant l'expression suivante.
            GenerateurQrCode.CreerSvg("Commande-12") // Appel avec un numéro invalide devant lever 'ArgumentException'.
        ) // Symbole ')' : ferme 'Assert.Throws'.
        ; // Symbole ';' : fin d'instruction.

    } // Symbole '}' : ferme 'QrCommandeRefuseUnNumeroInvalide'.

    // ========================================================================
    // MODULE 5 : TEST 3 — GÉNÉRATION D'UN DOCUMENT PDF FINANCIER COMPLET
    // ========================================================================
    /// <summary>Le rapport financier est un document PDF complet avec ses objets et sa fin de fichier.</summary>
    [Fact] // Attribut xUnit.
    public // Mot-clé 'public'.
    void // Mot-clé 'void'.
    RapportFinancierProduitUnDocumentPdf // Nom du test.
    ( // Symbole '('.
    ) // Symbole ')'.
    { // Symbole '{'.

        var // Mot-clé 'var' : inférence de type par le compilateur ('RapportFinancier').
        rapport // Variable 'rapport'.
        = // Symbole '=' : affectation.
        new // Mot-clé 'new' : instancie 'RapportFinancier'.
        RapportFinancier // Type 'RapportFinancier'.
        ( // Symbole '(' : ouvre les arguments du constructeur.
            new DateOnly(2026, 11, 1), // Date de début (1er novembre 2026) ; '_' dans les nombres est un séparateur de milliers lisible.
            new DateOnly(2026, 11, 30), // Date de fin (30 novembre 2026).
            120_000, // Recettes / montant 1.
            40_000, // Montant 2.
            5_000, // Montant 3.
            10_000, // Montant 4.
            8_000, // Montant 5.
            3_000_000, // Masse salariale totale (30 * 100_000).
            Enumerable // Classe statique LINQ 'System.Linq.Enumerable'.
                .Range(1, 30) // Génère la séquence d'entiers de 1 à 30 (30 éléments).
                .Select(id => new EmployeFinancier(id, $"Employe {id}", 100_000)) // Projette chaque 'id' en 'EmployeFinancier' avec interpolation '$"..."'.
                .ToArray() // Convertit la séquence LINQ en tableau ('EmployeFinancier[]').
        ) // Symbole ')' : ferme le constructeur de 'RapportFinancier'.
        ; // Symbole ';' : fin d'instruction.

        byte[] // Tableau d'octets ('byte[]').
        pdf // Variable 'pdf' contenant les octets du PDF généré.
        = // Symbole '=' : affectation.
        GenerateurRapportPdf.Generer(rapport); // Appelle la méthode statique 'Generer' pour produire le PDF en mémoire.

        string // Type 'string'.
        contenu // Variable 'contenu' : décodage ASCII des octets PDF pour inspecter la structure texte.
        = // Symbole '=' : affectation.
        System.Text.Encoding.ASCII.GetString(pdf); // Convertit le tableau 'byte[]' en 'string' ASCII.

        Assert.StartsWith("%PDF-1.4", contenu); // Vérifie l'en-tête de version PDF 1.4.
        Assert.Contains("/Type /Catalog", contenu); // Vérifie la présence du dictionnaire catalogue PDF.
        Assert.Contains("/Count 2", contenu); // Vérifie que le document comporte 2 pages.
        Assert.Contains("xref", contenu); // Vérifie la présence de la table des références croisées ('xref').
        Assert.EndsWith("%%EOF", contenu); // Vérifie le marqueur de fin de fichier PDF ('%%EOF').

    } // Symbole '}' : ferme 'RapportFinancierProduitUnDocumentPdf'.

} // Symbole '}' : ferme le corps de 'TestsTicketsEtRapports'.