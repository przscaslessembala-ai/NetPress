using NetPress.Shared.Auth;
using NetPress.Shared.Localisation;

namespace NetPress.Application.Auth;

/// <summary>Exception métier levée lorsqu'un e-mail ou téléphone est déjà utilisé par un compte existant.</summary>
public sealed class DoublonCompteException : Exception
{
    public string ChampEnConflit { get; }

    public DoublonCompteException(string champEnConflit, string message)
        : base(message)
    {
        ChampEnConflit = champEnConflit;
    }
}

/// <summary>Données nécessaires pour créer un nouveau compte client ou employé en base.</summary>
public sealed record NouvelleInscriptionDonnees(
    string Nom,
    string Prenom,
    string Email,
    string Telephone,
    string MotDePasseHash,
    Role Role,
    StatutCompte Statut,
    string Langue,
    string? FonctionEmploye = null
);

/// <summary>Contrat d'accès aux données pour l'inscription des comptes et la mise à jour de langue.</summary>
public interface IMagasinInscription
{
    Task<bool> EmailExisteAsync(string email, CancellationToken cancellationToken = default);
    Task<bool> TelephoneExisteAsync(string telephone, CancellationToken cancellationToken = default);
    Task<CompteCreeDto> CreerCompteAsync(NouvelleInscriptionDonnees donnees, CancellationToken cancellationToken = default);
    Task<bool> MettreAJourLangueAsync(int utilisateurId, string langue, CancellationToken cancellationToken = default);
}

/// <summary>Gère l'inscription autonome du client, la demande d'inscription employé et le choix de langue.</summary>
public sealed class ServiceInscription : IInscriptionService
{
    private readonly IMagasinInscription _magasin;

    public ServiceInscription(IMagasinInscription magasin)
    {
        _magasin = magasin ?? throw new ArgumentNullException(nameof(magasin));
    }

    public async Task<ResultatInscriptionDto> InscrireClientAsync(
        InscriptionClientRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        string langue = SelecteurLangue.Normaliser(request.Langue);
        bool estAnglais = langue == "en";

        if (!ValiderChampsCommuns(
                request.Nom,
                request.Prenom,
                request.Email,
                request.Telephone,
                request.MotDePasse,
                estAnglais,
                out string? messageErreur))
        {
            return new ResultatInscriptionDto(false, messageErreur!);
        }

        try
        {
            await VerifierUniciteAsync(request.Email, request.Telephone, estAnglais, cancellationToken);

            string hash = BCrypt.Net.BCrypt.HashPassword(request.MotDePasse);
            NouvelleInscriptionDonnees donnees = new(
                request.Nom.Trim(),
                request.Prenom.Trim(),
                request.Email.Trim(),
                request.Telephone.Trim(),
                hash,
                Role.Client,
                StatutCompte.Actif,
                langue);

            CompteCreeDto compte = await _magasin.CreerCompteAsync(donnees, cancellationToken);
            string message = estAnglais
                ? "Customer account created successfully."
                : "Compte client créé avec succès.";

            return new ResultatInscriptionDto(true, message, compte);
        }
        catch (DoublonCompteException ex)
        {
            return new ResultatInscriptionDto(false, ex.Message);
        }
    }

    public async Task<ResultatInscriptionDto> DemanderInscriptionEmployeAsync(
        InscriptionEmployeRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        string langue = SelecteurLangue.Normaliser(request.Langue);
        bool estAnglais = langue == "en";

        if (!ValiderChampsCommuns(
                request.Nom,
                request.Prenom,
                request.Email,
                request.Telephone,
                request.MotDePasse,
                estAnglais,
                out string? messageErreur))
        {
            return new ResultatInscriptionDto(false, messageErreur!);
        }

        if (string.IsNullOrWhiteSpace(request.Fonction))
        {
            return new ResultatInscriptionDto(
                false,
                estAnglais ? "Job role is required." : "La fonction de l'employé est obligatoire.");
        }

        try
        {
            await VerifierUniciteAsync(request.Email, request.Telephone, estAnglais, cancellationToken);

            string hash = BCrypt.Net.BCrypt.HashPassword(request.MotDePasse);
            NouvelleInscriptionDonnees donnees = new(
                request.Nom.Trim(),
                request.Prenom.Trim(),
                request.Email.Trim(),
                request.Telephone.Trim(),
                hash,
                Role.Receptionniste,
                StatutCompte.EnAttente,
                langue,
                request.Fonction.Trim());

            CompteCreeDto compte = await _magasin.CreerCompteAsync(donnees, cancellationToken);
            string message = estAnglais
                ? "Employee registration submitted. Your account is pending administrator approval."
                : "Demande d'inscription employé enregistrée. Votre compte reste en attente de validation par l'administrateur.";

            return new ResultatInscriptionDto(true, message, compte);
        }
        catch (DoublonCompteException ex)
        {
            return new ResultatInscriptionDto(false, ex.Message);
        }
    }

    public async Task<ResultatInscriptionDto> ChangerLangueAsync(
        int utilisateurId,
        string langue,
        CancellationToken cancellationToken = default)
    {
        if (utilisateurId <= 0)
        {
            return new ResultatInscriptionDto(false, "Identifiant utilisateur invalide.");
        }

        string langueNormalisee = SelecteurLangue.Normaliser(langue);
        bool misAJour = await _magasin.MettreAJourLangueAsync(utilisateurId, langueNormalisee, cancellationToken);
        if (!misAJour)
        {
            return new ResultatInscriptionDto(false, "Compte utilisateur introuvable.");
        }

        string message = langueNormalisee == "en"
            ? "Preferred language updated to English."
            : "Langue préférée mise à jour en français.";

        return new ResultatInscriptionDto(true, message);
    }

    private async Task VerifierUniciteAsync(
        string email,
        string telephone,
        bool estAnglais,
        CancellationToken cancellationToken)
    {
        if (await _magasin.EmailExisteAsync(email.Trim(), cancellationToken))
        {
            throw new DoublonCompteException(
                nameof(email),
                estAnglais
                    ? "An account already exists with this email address."
                    : "Un compte existe déjà avec cette adresse e-mail.");
        }

        if (await _magasin.TelephoneExisteAsync(telephone.Trim(), cancellationToken))
        {
            throw new DoublonCompteException(
                nameof(telephone),
                estAnglais
                    ? "An account already exists with this phone number."
                    : "Un compte existe déjà avec ce numéro de téléphone.");
        }
    }

    private static bool ValiderChampsCommuns(
        string nom,
        string prenom,
        string email,
        string telephone,
        string motDePasse,
        bool estAnglais,
        out string? messageErreur)
    {
        if (string.IsNullOrWhiteSpace(nom) || string.IsNullOrWhiteSpace(prenom))
        {
            messageErreur = estAnglais
                ? "First name and last name are required."
                : "Le nom et le prénom sont obligatoires.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@', StringComparison.Ordinal))
        {
            messageErreur = estAnglais
                ? "A valid email address is required."
                : "Une adresse e-mail valide est obligatoire.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(telephone))
        {
            messageErreur = estAnglais
                ? "Phone number is required."
                : "Le numéro de téléphone est obligatoire.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(motDePasse) || motDePasse.Length < 6)
        {
            messageErreur = estAnglais
                ? "Password must contain at least 6 characters."
                : "Le mot de passe doit contenir au moins 6 caractères.";
            return false;
        }

        messageErreur = null;
        return true;
    }
}
