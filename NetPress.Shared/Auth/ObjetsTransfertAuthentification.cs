using System;

namespace NetPress.Shared.Auth;

public sealed record ConnexionRequest(
    string Identifiant,
    string MotDePasse,
    string Langue = "fr"
);

public sealed record FauxLoginTestRequest(
    Role RoleCible,
    string Langue = "fr"
);

public sealed record SessionUtilisateurDto(
    int UtilisateurId,
    string NomComplet,
    string Identifiant,
    Role Role,
    StatutCompte Statut,
    string TokenJwt,
    DateTime DateExpirationUtc,
    bool EstSessionTest = false
);

public sealed record AuthResultatDto(
    bool Reussie,
    string Message,
    SessionUtilisateurDto? Session = null
);