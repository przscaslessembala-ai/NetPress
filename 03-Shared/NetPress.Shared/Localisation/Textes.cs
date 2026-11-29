namespace NetPress.Shared.Localisation;

/// <summary>
/// Textes français / anglais communs aux trois espaces.
/// Utilisation : Textes.T("Connexion", "fr")  ou  Textes.T("Connexion", "en").
/// Chaque équipe ajoute ses propres lignes dans le dictionnaire.
/// </summary>
public static class Textes
{
    private static readonly Dictionary<string, (string Fr, string En)> Dico = new()
    {
        ["Connexion"]        = ("Connexion", "Sign in"),
        ["Inscription"]      = ("Inscription", "Sign up"),
        ["Deconnexion"]      = ("Déconnexion", "Sign out"),
        ["Email"]            = ("Adresse e-mail", "Email address"),
        ["Telephone"]        = ("Téléphone", "Phone number"),
        ["MotDePasse"]       = ("Mot de passe", "Password"),
        ["Langue"]           = ("Langue", "Language"),
        ["Clients"]          = ("Clients", "Customers"),
        ["Commandes"]        = ("Commandes", "Orders"),
        ["NouveauDepot"]     = ("Nouveau dépôt", "New drop-off"),
        ["Factures"]         = ("Factures", "Invoices"),
        ["Paiements"]        = ("Paiements", "Payments"),
        ["ResteAPayer"]      = ("Reste à payer", "Balance due"),
        ["Total"]            = ("Total", "Total"),
        ["Urgent"]           = ("Urgent", "Express"),
        ["TableauDeBord"]    = ("Tableau de bord", "Dashboard"),
        ["Soldes"]           = ("Soldes", "Sales"),
        ["Assistant"]        = ("Assistant", "Assistant"),
        ["Confirmer"]        = ("Confirmer", "Confirm"),
        ["Annuler"]          = ("Annuler", "Cancel"),
        ["Enregistrer"]      = ("Enregistrer", "Save"),
        ["Recu"]             = ("Reçu", "Received"),
        ["EnTraitement"]     = ("En traitement", "In progress"),
        ["Pret"]             = ("Prêt", "Ready"),
        ["Livre"]            = ("Livré", "Delivered"),
    };

    public static string T(string cle, string langue = "fr")
    {
        if (!Dico.TryGetValue(cle, out var v)) return cle;
        return langue.StartsWith("en", StringComparison.OrdinalIgnoreCase) ? v.En : v.Fr;
    }
}

public static class Monnaie
{
    /// <summary>12000 devient « 12 000 FCFA ». Pas de centimes en FCFA.</summary>
    public static string Fcfa(long montant)
        => $"{montant.ToString("N0", new System.Globalization.CultureInfo("fr-FR"))} FCFA";
}
