namespace NetPress.Domain.Enums;

public enum RoleUtilisateur
{
    Client = 0,
    Receptionniste = 1,
    Operateur = 2,
    Couturiere = 3,
    Gerant = 4
}

public enum StatutCompte
{
    Actif = 0,
    EnAttente = 1,   // employé inscrit, pas encore validé par l'administrateur
    Desactive = 2
}

public enum LangueUtilisateur
{
    Francais = 0,
    Anglais = 1
}

/// <summary>Statut de la commande entière : on avance dans l'ordre.</summary>
public enum StatutCommande
{
    Recu = 0,
    EnTraitement = 1,
    Pret = 2,
    Livre = 3
}

/// <summary>Statut fin de chaque vêtement (article).</summary>
public enum StatutArticle
{
    Receptionne = 0,
    EnAttenteTraitement = 1,
    EnCoursNettoyage = 2,
    EnCoursRepassage = 3,
    EnCoursRetouche = 4,
    Termine = 5,
    EnAttentePaiement = 6,
    PayePretRetrait = 7,
    Recupere = 8
}

public enum StatutCouture
{
    AFaire = 0,
    EnCours = 1,
    Termine = 2
}

public enum ModePaiement
{
    Especes = 0,
    OrangeMoney = 1,
    MtnMoMo = 2,
    Virement = 3
}

/// <summary>Valeurs possibles de Paiement.StatutConfirmation (texte, à la demande de Gabrielle).</summary>
public static class StatutsPaiement
{
    public const string Confirme = "Confirme";
    public const string EnAttente = "EnAttente";
    public const string Refuse = "Refuse";
}

public enum CanalNotification
{
    Email = 0,
    WhatsApp = 1
}

public enum TypeNotification
{
    NouvelleCommande = 0,
    CommandeTerminee = 1,
    PaiementConfirme = 2,
    RappelSolde = 3,
    RetardRetrait = 4,
    DernierAvis = 5,
    Promotion = 6
}

public enum StatutNotification
{
    EnAttente = 0,
    Envoye = 1,
    Echec = 2
}

public enum StatutMiseEnSolde
{
    Eligible = 0,
    EnSolde = 1,
    Vendu = 2,
    Suspendu = 3
}

public enum TypeDepense
{
    Depense = 0,
    Salaire = 1,
    Prime = 2,
    Avance = 3
}

public enum StatutAssistant
{
    Propose = 0,
    Confirme = 1,
    Refuse = 2
}
