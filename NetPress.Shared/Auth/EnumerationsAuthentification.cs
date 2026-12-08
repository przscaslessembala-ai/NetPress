namespace NetPress.Shared.Auth;

/// <summary>Rôles applicatifs utilisés pour le contrôle d'accès dans les trois espaces NetPress.</summary>
public enum Role
{
    Client = 1,
    Receptionniste = 2,
    Operateur = 3,
    Couturiere = 4,
    Gerant = 5
}

/// <summary>Statut administratif d'un compte utilisateur NetPress.</summary>
public enum StatutCompte
{
    Actif = 0,
    EnAttente = 1,
    Desactive = 2
}
