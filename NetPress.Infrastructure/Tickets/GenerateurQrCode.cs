// Importe System.Text pour StringBuilder (séance 2/6)
using System.Text;
// Importe System.Text.RegularExpressions pour valider le format du numéro de commande avec Regex
using System.Text.RegularExpressions;

// Définit l'espace de noms dans NetPress.Infrastructure.Tickets
namespace NetPress.Infrastructure.Tickets;

/// <summary>Produit un QR alphanumérique version 1-L en C# sans dépendance externe.</summary>
// Classe statique (non instanciable avec new) : regroupe la génération de QR code de commande
public static class GenerateurQrCode
{
    // Constante : taille de la matrice QR version 1 = 21x21 modules
    private const int Taille = 21;
    // Constante : alphabet officiel du mode alphanumérique QR (45 caractères, index 0 à 44)
    private const string AlphabetAlphanumerique = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ $%*+-./:";

    /// <summary>Encode un numéro de commande NetPress et le rend sous forme d'image SVG autonome.</summary>
    public static string CreerSvg(string numeroCommande)
    {
        // Vérifie que numeroCommande n'est ni null, ni vide, ni uniquement des espaces
        ArgumentException.ThrowIfNullOrWhiteSpace(numeroCommande);

        // Vérifie le format exact NP-AAAA-NNNNN (NP-, 4 chiffres, tiret, 5 chiffres)
        if (!Regex.IsMatch(numeroCommande, @"^NP-[0-9]{4}-[0-9]{5}$", RegexOptions.CultureInvariant))
        {
            // Lève ArgumentException si le format ne correspond pas
            throw new ArgumentException("Le numéro doit respecter le format NP-AAAA-NNNNN.", nameof(numeroCommande));
        }

        // Construit la matrice booléenne 21x21 (true = module foncé, false = module clair)
        bool[,] modules = ConstruireMatrice(numeroCommande);

        // Construit le tracé SVG ("d") en ajoutant un carré 1x1 pour chaque module foncé (+4 pour la marge/zone calme)
        var chemin = new StringBuilder();
        for (int y = 0; y < Taille; y++)
        {
            for (int x = 0; x < Taille; x++)
            {
                if (modules[y, x])
                {
                    // M x y h1 v1 h-1 z : dessine un rectangle de largeur 1 et hauteur 1 à la position (x+4, y+4)
                    chemin.Append('M').Append(x + 4).Append(' ').Append(y + 4).Append("h1v1h-1z");
                }
            }
        }

        // Retourne une chaîne SVG autonome (littéral de chaîne brut """...""")
        return $"""
            <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 29 29" role="img" aria-label="QR code de commande {numeroCommande}">
              <rect width="29" height="29" fill="#ffffff"/>
              <path d="{chemin}" fill="#07111f"/>
            </svg>
            """;
    }

    /// <summary>Compose les données, les motifs fonctionnels, le masque et les corrections Reed-Solomon.</summary>
    private static bool[,] ConstruireMatrice(string texte)
    {
        // 19 octets de données (mode alphanumérique + longueur + paires/caractère + bourrage)
        byte[] donnees = EncoderDonnees(texte);
        // 7 octets de correction d'erreur Reed-Solomon pour le niveau L de la version 1
        byte[] correction = CalculerCorrections(donnees, 7);
        // Concatène les 19 octets de données et les 7 octets de correction (26 octets = 208 bits)
        byte[] mots = donnees.Concat(correction).ToArray();

        // Convertit chaque octet en 8 bits (du bit 7 au bit 0)
        bool[] bits = mots.SelectMany(mot => Enumerable.Range(0, 8)
            .Select(decalage => ((mot >> (7 - decalage)) & 1) != 0)).ToArray();

        // Tableau 2D des modules (noir/blanc) et tableau 2D marquant les zones réservées aux fonctions
        var modules = new bool[Taille, Taille];
        var fonctions = new bool[Taille, Taille];

        // Place les 3 motifs de repérage aux coins supérieur gauche, supérieur droit et inférieur gauche
        PlacerMotifRepere(modules, fonctions, 0, 0);
        PlacerMotifRepere(modules, fonctions, Taille - 7, 0);
        PlacerMotifRepere(modules, fonctions, 0, Taille - 7);

        // Place les motifs de synchronisation (alternance clair/foncé) sur la ligne 6 et la colonne 6
        for (int coordonnee = 8; coordonnee < Taille - 8; coordonnee++)
        {
            bool sombre = coordonnee % 2 == 0;
            PlacerFonction(modules, fonctions, coordonnee, 6, sombre);
            PlacerFonction(modules, fonctions, 6, coordonnee, sombre);
        }

        // Place les informations de format (niveau L + masque 0) autour des motifs de repérage
        PlacerInformationsFormat(modules, fonctions);

        // Remplit les modules libres en parcourant la matrice en colonnes doubles de droite à gauche
        int indexBit = 0;
        for (int droite = Taille - 1; droite >= 1; droite -= 2)
        {
            // Saute la colonne verticale de synchronisation (index 6)
            if (droite == 6)
            {
                droite = 5;
            }

            for (int decalageVertical = 0; decalageVertical < Taille; decalageVertical++)
            {
                // Alterne le sens de montée et de descente selon la colonne paire/impaire
                bool versLeHaut = ((droite + 1) & 2) == 0;
                int y = versLeHaut ? Taille - 1 - decalageVertical : decalageVertical;

                for (int cote = 0; cote < 2; cote++)
                {
                    int x = droite - cote;
                    // Ignore les cases déjà réservées (repérage, synchronisation, format)
                    if (fonctions[y, x])
                    {
                        continue;
                    }

                    // Lit le bit suivant (ou false si dépassement) et applique le masque 0 : (x + y) % 2 == 0
                    bool bit = indexBit < bits.Length && bits[indexBit];
                    if ((x + y) % 2 == 0)
                    {
                        bit = !bit;
                    }

                    modules[y, x] = bit;
                    indexBit++;
                }
            }
        }

        // Vérifie que tous les bits de données + correction ont bien été placés
        if (indexBit != bits.Length)
        {
            throw new InvalidOperationException("La matrice QR n'a pas reçu tous ses bits.");
        }

        return modules;
    }

    /// <summary>Encode le numéro en mode alphanumérique et complète les 19 octets de données du format 1-L.</summary>
    private static byte[] EncoderDonnees(string texte)
    {
        if (texte.Length > 25)
        {
            throw new ArgumentException("Le numéro dépasse la capacité du QR version 1.", nameof(texte));
        }

        var bits = new List<bool>();
        // Indicateur de mode alphanumérique sur 4 bits : 0010
        AjouterBits(bits, 0b0010, 4);
        // Longueur du texte sur 9 bits (requis en version 1 mode alphanumérique)
        AjouterBits(bits, texte.Length, 9);

        // Encode les caractères deux par deux : valeur = 45 * idx1 + idx2 sur 11 bits
        int index = 0;
        while (index + 1 < texte.Length)
        {
            int valeur = 45 * IndexCaractere(texte[index]) + IndexCaractere(texte[index + 1]);
            AjouterBits(bits, valeur, 11);
            index += 2;
        }

        // S'il reste un caractère impair à la fin, l'encode sur 6 bits
        if (index < texte.Length)
        {
            AjouterBits(bits, IndexCaractere(texte[index]), 6);
        }

        // Capacité totale en bits de la version 1-L : 19 octets * 8 bits = 152 bits
        int capacite = 19 * 8;
        // Ajoute jusqu'à 4 bits de terminaison (0)
        for (int i = 0; i < Math.Min(4, capacite - bits.Count); i++)
        {
            bits.Add(false);
        }

        // Complète avec des zéros jusqu'à obtenir un multiple de 8 bits
        while (bits.Count % 8 != 0)
        {
            bits.Add(false);
        }

        // Regroupe les bits par paquets de 8 pour former des octets (byte)
        var octets = new List<byte>();
        for (int i = 0; i < bits.Count; i += 8)
        {
            int valeur = 0;
            for (int bit = 0; bit < 8; bit++)
            {
                valeur = (valeur << 1) | (bits[i + bit] ? 1 : 0);
            }
            octets.Add((byte)valeur);
        }

        // Complète jusqu'à 19 octets avec les octets de bourrage réglementaires 0xEC puis 0x11
        byte remplissage = 0xEC;
        while (octets.Count < 19)
        {
            octets.Add(remplissage);
            remplissage = remplissage == 0xEC ? (byte)0x11 : (byte)0xEC;
        }

        return octets.ToArray();
    }

    /// <summary>Calcule les sept octets de correction d'erreur avec l'arithmétique de Galois GF(256).</summary>
    private static byte[] CalculerCorrections(byte[] donnees, int degre)
    {
        // Construit le polynôme générateur de degré "degre" (ici 7) dans GF(256)
        byte[] generateur = [1];
        for (int puissance = 0; puissance < degre; puissance++)
        {
            var suivant = new byte[generateur.Length + 1];
            for (int i = 0; i < generateur.Length; i++)
            {
                suivant[i] ^= generateur[i];
                suivant[i + 1] ^= Multiplier(generateur[i], PuissanceDeux(puissance));
            }
            generateur = suivant;
        }

        // Division polynomiale modulo le polynôme générateur pour obtenir le reste (octets de parité)
        var reste = new byte[degre];
        foreach (byte octet in donnees)
        {
            byte facteur = (byte)(octet ^ reste[0]);
            Array.Copy(reste, 1, reste, 0, degre - 1);
            reste[degre - 1] = 0;
            for (int i = 0; i < degre; i++)
            {
                reste[i] ^= Multiplier(generateur[i + 1], facteur);
            }
        }

        return reste;
    }

    /// <summary>Calcule le polynôme x puissance n dans GF(256) avec le polynôme QR 0x11D.</summary>
    private static byte PuissanceDeux(int exposant)
    {
        byte resultat = 1;
        for (int i = 0; i < exposant; i++)
        {
            resultat = Multiplier(resultat, 2);
        }
        return resultat;
    }

    /// <summary>Multiplie deux valeurs dans GF(256) sans débordement d'octet.</summary>
    private static byte Multiplier(byte gauche, byte droite)
    {
        int resultat = 0;
        int a = gauche;
        int b = droite;
        while (b != 0)
        {
            if ((b & 1) != 0)
            {
                resultat ^= a;
            }
            b >>= 1;
            a <<= 1;
            // Réduction modulo le polynôme irréductible 0x11D si le bit 8 (0x100) est activé
            if ((a & 0x100) != 0)
            {
                a ^= 0x11D;
            }
        }
        return (byte)resultat;
    }

    /// <summary>Place un motif de repérage noir et blanc ainsi que sa bordure de séparation.</summary>
    private static void PlacerMotifRepere(bool[,] modules, bool[,] fonctions, int gauche, int haut)
    {
        for (int dy = -1; dy <= 7; dy++)
        {
            for (int dx = -1; dx <= 7; dx++)
            {
                int x = gauche + dx;
                int y = haut + dy;
                if (x < 0 || y < 0 || x >= Taille || y >= Taille)
                {
                    continue;
                }

                // Carré 7x7 : bordure extérieure foncée (distance 3), anneau clair (distance 2), centre foncé (distance <= 1)
                bool dansMotif = dx is >= 0 and <= 6 && dy is >= 0 and <= 6;
                int distance = Math.Max(Math.Abs(dx - 3), Math.Abs(dy - 3));
                PlacerFonction(modules, fonctions, x, y, dansMotif && distance != 2);
            }
        }
    }

    /// <summary>Place un module fixe et le marque pour qu'il ne soit pas remplacé par les données.</summary>
    private static void PlacerFonction(bool[,] modules, bool[,] fonctions, int x, int y, bool sombre)
    {
        modules[y, x] = sombre;
        fonctions[y, x] = true;
    }

    /// <summary>Ajoute les deux copies des bits de format pour une correction L avec masque numéro zéro.</summary>
    private static void PlacerInformationsFormat(bool[,] modules, bool[,] fonctions)
    {
        // Niveau L = 01, masque 0 = 000 -> bits d'information = 0b01000
        const int donneesFormat = 0b01000;
        int reste = donneesFormat << 10;
        for (int bit = 14; bit >= 10; bit--)
        {
            if (((reste >> bit) & 1) != 0)
            {
                reste ^= 0x537 << (bit - 10);
            }
        }
        // Applique le masque XOR de format 0x5412 défini par la norme QR
        int format = ((donneesFormat << 10) | reste) ^ 0x5412;

        bool Bit(int index) => ((format >> index) & 1) != 0;

        // Première copie autour du motif supérieur gauche
        for (int i = 0; i <= 5; i++)
        {
            PlacerFonction(modules, fonctions, 8, i, Bit(i));
        }
        PlacerFonction(modules, fonctions, 8, 7, Bit(6));
        PlacerFonction(modules, fonctions, 8, 8, Bit(7));
        PlacerFonction(modules, fonctions, 7, 8, Bit(8));
        for (int i = 9; i < 15; i++)
        {
            PlacerFonction(modules, fonctions, 14 - i, 8, Bit(i));
        }

        // Deuxième copie répartie près des motifs supérieur droit et inférieur gauche
        for (int i = 0; i < 8; i++)
        {
            PlacerFonction(modules, fonctions, Taille - 1 - i, 8, Bit(i));
        }
        for (int i = 8; i < 15; i++)
        {
            PlacerFonction(modules, fonctions, 8, Taille - 15 + i, Bit(i));
        }

        // Module sombre fixe ("dark module") en (8, Taille - 8)
        PlacerFonction(modules, fonctions, 8, Taille - 8, true);
    }

    /// <summary>Ajoute un entier en binaire, du bit le plus significatif au moins significatif.</summary>
    private static void AjouterBits(List<bool> destination, int valeur, int longueur)
    {
        for (int bit = longueur - 1; bit >= 0; bit--)
        {
            destination.Add(((valeur >> bit) & 1) != 0);
        }
    }

    /// <summary>Retourne l'index QR d'un caractère autorisé par le mode alphanumérique.</summary>
    private static int IndexCaractere(char caractere)
    {
        int index = AlphabetAlphanumerique.IndexOf(caractere);
        if (index < 0)
        {
            throw new ArgumentException($"Le caractère « {caractere} » n'est pas autorisé dans un QR de commande.");
        }
        return index;
    }
}