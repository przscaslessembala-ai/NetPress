namespace NetPress.Shared.Localisation;

/// <summary>Sélecteur de langue bilingue (français / anglais) réutilisable dans les trois espaces en C# pur.</summary>
public sealed class SelecteurLangue
{
    private static readonly Dictionary<string, (string Fr, string En)> Libelles = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Connexion"] = ("Connexion", "Sign in"),
        ["Inscription"] = ("Inscription", "Sign up"),
        ["Deconnexion"] = ("Déconnexion", "Sign out"),
        ["AccueilAdmin"] = ("Espace Administrateur", "Administrator Space"),
        ["AccueilEmploye"] = ("Espace Employé", "Employee Space"),
        ["AccueilClient"] = ("Espace Client", "Customer Space"),
        ["TableauDeBord"] = ("Tableau de bord", "Dashboard"),
        ["Assistant"] = ("Assistant vocal et textuel", "Voice & text assistant"),
        ["Langue"] = ("Langue", "Language"),
        ["Confirmer"] = ("Confirmer", "Confirm"),
        ["Refuser"] = ("Refuser", "Decline")
    };

    private string _langueActive = "fr";

    /// <summary>Langue courante ("fr" ou "en").</summary>
    public string LangueActive => _langueActive;

    /// <summary>Événement déclenché lorsque la langue active change.</summary>
    public event Action<string>? LangueModifiee;

    /// <summary>Définit la langue active ("fr" ou "en") et notifie les abonnés en cas de changement.</summary>
    public void ChoisirLangue(string langue)
    {
        string normalisee = Normaliser(langue);
        if (string.Equals(_langueActive, normalisee, StringComparison.Ordinal))
        {
            return;
        }

        _langueActive = normalisee;
        LangueModifiee?.Invoke(_langueActive);
    }

    /// <summary>Retourne le libellé traduit dans la langue active.</summary>
    public string Traduire(string cle)
    {
        if (string.IsNullOrWhiteSpace(cle) || !Libelles.TryGetValue(cle, out var paire))
        {
            return cle;
        }

        return _langueActive == "en" ? paire.En : paire.Fr;
    }

    /// <summary>Normalise n'importe quelle saisie vers "fr" ou "en".</summary>
    public static string Normaliser(string? langue)
    {
        if (!string.IsNullOrWhiteSpace(langue)
            && langue.Trim().StartsWith("en", StringComparison.OrdinalIgnoreCase))
        {
            return "en";
        }

        return "fr";
    }
}
