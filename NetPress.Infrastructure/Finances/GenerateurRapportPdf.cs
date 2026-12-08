// Importe System.Text pour Encoding et StringBuilder.
using System.Text;

// Importe les types financiers de la couche Application (RapportFinancier).
using NetPress.Application.Finances;

// Définit l'espace de noms dans NetPress.Infrastructure.Finances.
namespace NetPress.Infrastructure.Finances;

/// <summary>Construit des rapports PDF A4 à partir de caractères compatibles avec les polices PDF standard.</summary>
// public static class : classe statique (non instanciable avec new) regroupant des méthodes utilitaires.
public static class GenerateurRapportPdf
{
    /// <summary>Crée un rapport paginé avec recettes, dépenses, bénéfice et masse salariale active.</summary>
    // Méthode statique retournant un tableau d'octets (byte[]) représentant le fichier PDF généré.
    public static byte[] Generer(RapportFinancier rapport)
    {
        // Vérifie que rapport n'est pas null et lève ArgumentNullException sinon.
        ArgumentNullException.ThrowIfNull(rapport);

        // Enregistre le fournisseur de pages de codes étendues (nécessaire pour l'encodage 1252 en .NET).
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

        // Récupère l'encodage Windows-1252 (WinAnsi) compatible avec la police standard Helvetica.
        Encoding encodage = Encoding.GetEncoding(1252);

        // Construit la liste ordonnée des lignes de texte du rapport financier.
        var lignes = new List<string>
        {
            "",
            $"Recettes confirmees : {Montant(rapport.RecettesConfirmees)}",
            $"Salaires verses : {Montant(rapport.SalairesVerses)}",
            $"Primes versees : {Montant(rapport.PrimesVersees)}",
            $"Avances versees : {Montant(rapport.AvancesVersees)}",
            $"Autres depenses : {Montant(rapport.AutresDepenses)}",
            $"Total depenses : {Montant(rapport.TotalDepenses)}",
            $"Benefice de tresorerie : {Montant(rapport.Benefice)}",
            "",
            $"Masse salariale mensuelle actuelle : {Montant(rapport.SalaireMensuelDeBase)}",
            "",
            "Employes actifs et salaires mensuels :"
        };

        // LINQ Select + AddRange : ajoute une ligne tronquée par employé actif.
        lignes.AddRange(rapport.Employes.Select(e => Tronquer($"{e.NomComplet} - {Montant(e.SalaireMensuel)}", 82)));
        lignes.Add("");

        // Ajoute la date et l'heure UTC de génération du rapport.
        lignes.Add($"Genere le {DateTime.UtcNow:dd/MM/yyyy HH:mm} UTC");

        // Nombre maximum de lignes autorisées par page A4.
        const int lignesMaxParPage = 27;

        // Liste des pages, chaque page étant un tableau de chaînes (string[]).
        var pages = new List<string[]>();

        // Index de lecture courant dans la liste "lignes".
        int position = 0;

        // Numéro de page affiché en bas de chaque page.
        int numeroPage = 1;

        // Découpe les lignes en pages (au moins 1 page même si la liste est vide).
        while (position < lignes.Count || pages.Count == 0)
        {
            // Titre différent sur la première page et sur les pages suivantes.
            string titre = numeroPage == 1 ? "RAPPORT FINANCIER NETPRESS" : "RAPPORT FINANCIER NETPRESS (SUITE)";

            // Initialise la page avec le titre et la période couverte.
            var contenuPage = new List<string>
            {
                titre,
                $"Periode : {rapport.DateDebut:dd/MM/yyyy} au {rapport.DateFin:dd/MM/yyyy}"
            };

            // Remplit la page jusqu'à la limite prévue (en réservant la dernière ligne pour le numéro de page).
            while (position < lignes.Count && contenuPage.Count < lignesMaxParPage - 1)
            {
                contenuPage.Add(lignes[position++]);
            }

            // Ajoute le pied de page avec le numéro de page courant.
            contenuPage.Add($"Page {numeroPage}");

            // Convertit la page en tableau et l'ajoute à la liste des pages.
            pages.Add(contenuPage.ToArray());

            // Incrémente le numéro de page.
            numeroPage++;
        }

        // Transforme chaque page en flux d'instructions PDF (BT ... ET).
        string[] flux = pages.Select(page => CreerFluxPage(page, encodage)).ToArray();

        // Assemble la structure complète du fichier PDF et renvoie les octets.
        return ConstruireDocument(flux);
    }

    /// <summary>Formate les montants avec l'unité monétaire demandée dans le dossier NetPress.</summary>
    // Méthode privée statique formatant un montant entier en FCFA sans centimes.
    private static string Montant(long montant)
    {
        // Formate le nombre avec séparateur de milliers français ("fr-FR") et remplace les espaces insécables.
        string nombre = montant.ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("fr-FR"))
            .Replace('\u202F', ' ')
            .Replace('\u00A0', ' ');

        // Ajoute l'unité FCFA.
        return $"{nombre} FCFA";
    }

    /// <summary>Évite qu'un nom d'employé trop long dépasse la largeur du rapport.</summary>
    // Méthode privée statique utilisant une expression lambda (=>) et le découpage de chaîne (range [..]).
    private static string Tronquer(string texte, int longueurMax) =>
        texte.Length <= longueurMax ? texte : texte[..(longueurMax - 1)] + "...";

    /// <summary>Place les lignes d'une page et encode le texte en WinAnsi pour Helvetica.</summary>
    // Méthode privée statique construisant les opérateurs PDF de texte pour une page.
    private static string CreerFluxPage(IReadOnlyList<string> lignes, Encoding encodage)
    {
        // StringBuilder : construit efficacement une chaîne à partir de multiples ajouts.
        var contenu = new StringBuilder();

        // Coordonnée verticale de départ en haut de la page A4 (hauteur totale = 842 points).
        int hauteur = 790;

        // Parcourt chaque ligne de la page avec son index.
        for (int index = 0; index < lignes.Count; index++)
        {
            string ligne = lignes[index];

            // La première ligne de la page est le titre.
            bool titre = index == 0;

            // Taille de police : 18 pt pour le titre, 11 pt pour le reste.
            int taille = titre ? 18 : 11;

            // Convertit les octets encodés en hexadécimal pour l'opérateur PDF Tj <HEX>.
            string texteHex = Convert.ToHexString(encodage.GetBytes(ligne));

            // Écrit un bloc texte PDF : BT (Begin Text), /F1 taille Tf, position 48 hauteur Td, <hex> Tj, ET (End Text).
            contenu.Append("BT /F1 ").Append(taille).Append(" Tf 48 ").Append(hauteur)
                .Append(" Td <").Append(texteHex).Append("> Tj ET\n");

            // Descend la position verticale pour la ligne suivante.
            hauteur -= titre ? 34 : 23;
        }

        // Renvoie le flux complet de la page.
        return contenu.ToString();
    }

    /// <summary>Écrit les objets PDF, les pages, la police et la table xref avec leurs positions exactes.</summary>
    // Méthode privée statique assemblant le catalogue, les pages, les flux, la police et la table xref.
    private static byte[] ConstruireDocument(IReadOnlyList<string> contenusPages)
    {
        // Liste des objets PDF (index 0 laissé à null car les objets PDF commencent à 1).
        var objets = new List<string?>
        {
            null,
            "<< /Type /Catalog /Pages 2 0 R >>",
            string.Empty
        };

        // Références indirectes vers chaque objet Page ("4 0 R", "6 0 R", ...).
        var referencesPages = new List<string>();
        for (int index = 0; index < contenusPages.Count; index++)
        {
            int numeroPageObjet = objets.Count;
            int numeroFluxObjet = numeroPageObjet + 1;
            int numeroPolice = 3 + contenusPages.Count * 2;
            referencesPages.Add($"{numeroPageObjet} 0 R");

            // Objet Page A4 (MediaBox [0 0 595 842]) référençant la police /F1 et le flux /Contents.
            objets.Add(
                $"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] " +
                $"/Resources << /Font << /F1 {numeroPolice} 0 R >> >> " +
                $"/Contents {numeroFluxObjet} 0 R >>");

            // Calcule la taille exacte en octets du flux (exigée par /Length dans le PDF).
            byte[] fluxOctets = Encoding.ASCII.GetBytes(contenusPages[index]);
            objets.Add($"<< /Length {fluxOctets.Length} >>\nstream\n{contenusPages[index]}endstream");
        }

        // Complète l'objet 2 (/Pages) avec la liste des pages et leur nombre total.
        objets[2] = $"<< /Type /Pages /Kids [{string.Join(" ", referencesPages)}] /Count {contenusPages.Count} >>";

        // Ajoute l'objet police standard Helvetica encodée en WinAnsiEncoding.
        objets.Add("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>");

        // Écrit le flux binaire PDF en mémoire avec BinaryWriter.
        using var fichier = new MemoryStream();
        using var ecrivain = new BinaryWriter(fichier, Encoding.ASCII, leaveOpen: true);

        // En-tête standard PDF 1.4.
        ecrivain.Write(Encoding.ASCII.GetBytes("%PDF-1.4\n"));

        // Mémorise l'offset (position en octets) de chaque objet pour construire la table xref.
        var decalages = new List<long> { 0 };
        for (int index = 1; index < objets.Count; index++)
        {
            decalages.Add(fichier.Position);
            ecrivain.Write(Encoding.ASCII.GetBytes($"{index} 0 obj\n{objets[index]}\nendobj\n"));
        }

        // Position de début de la table xref.
        long debutXref = fichier.Position;
        ecrivain.Write(Encoding.ASCII.GetBytes($"xref\n0 {objets.Count}\n0000000000 65535 f \n"));

        // Écrit chaque entrée de décalage sur 10 chiffres suivie de " 00000 n ".
        foreach (long decalage in decalages.Skip(1))
        {
            ecrivain.Write(Encoding.ASCII.GetBytes($"{decalage:0000000000} 00000 n \n"));
        }

        // Écrit le trailer et la fin du fichier PDF (%%EOF).
        ecrivain.Write(Encoding.ASCII.GetBytes(
            $"trailer\n<< /Size {objets.Count} /Root 1 0 R >>\nstartxref\n{debutXref}\n%%EOF"));
        ecrivain.Flush();

        // Renvoie le tableau d'octets final.
        return fichier.ToArray();
    }
}