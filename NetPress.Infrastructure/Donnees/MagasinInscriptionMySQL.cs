using Microsoft.EntityFrameworkCore;
using NetPress.Application.Auth;
using NetPress.Domain.Entities;
using NetPress.Domain.Enums;
using NetPress.Infrastructure.Data;
using RolePartage = NetPress.Shared.Auth.Role;
using StatutPartage = NetPress.Shared.Auth.StatutCompte;

namespace NetPress.Infrastructure.Donnees;

/// <summary>Persiste les inscriptions clients/employés et les préférences de langue via EF Core / MySQL.</summary>
public sealed class MagasinInscriptionMySQL : IMagasinInscription
{
    private readonly NetPressDbContext _contexte;

    public MagasinInscriptionMySQL(NetPressDbContext contexte)
    {
        _contexte = contexte ?? throw new ArgumentNullException(nameof(contexte));
    }

    public Task<bool> EmailExisteAsync(string email, CancellationToken cancellationToken = default)
    {
        string emailNormalise = email.Trim().ToLowerInvariant();
        return _contexte.Utilisateurs.AsNoTracking()
            .AnyAsync(u => u.Email.ToLower() == emailNormalise, cancellationToken);
    }

    public Task<bool> TelephoneExisteAsync(string telephone, CancellationToken cancellationToken = default)
    {
        string telNormalise = telephone.Trim();
        return _contexte.Utilisateurs.AsNoTracking()
            .AnyAsync(u => u.Telephone == telNormalise, cancellationToken);
    }

    public async Task<NetPress.Shared.Auth.CompteCreeDto> CreerCompteAsync(
        NouvelleInscriptionDonnees donnees,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(donnees);

        RoleUtilisateur roleDomaine = Enum.Parse<RoleUtilisateur>(donnees.Role.ToString());
        NetPress.Domain.Enums.StatutCompte statutDomaine = Enum.Parse<NetPress.Domain.Enums.StatutCompte>(donnees.Statut.ToString());
        LangueUtilisateur langueDomaine = donnees.Langue == "en"
            ? LangueUtilisateur.Anglais
            : LangueUtilisateur.Francais;

        Utilisateur utilisateur = new()
        {
            Email = donnees.Email,
            Telephone = donnees.Telephone,
            MotDePasseHash = donnees.MotDePasseHash,
            Role = roleDomaine,
            Statut = statutDomaine,
            LanguePreferee = langueDomaine,
            DateCreation = DateTime.UtcNow
        };

        _contexte.Utilisateurs.Add(utilisateur);
        await _contexte.SaveChangesAsync(cancellationToken);

        if (donnees.Role == RolePartage.Client)
        {
            Client? clientExistant = await _contexte.Clients
                .FirstOrDefaultAsync(c => c.Telephone == donnees.Telephone, cancellationToken);

            if (clientExistant is not null && clientExistant.UtilisateurId is null)
            {
                clientExistant.UtilisateurId = utilisateur.Id;
                clientExistant.Email ??= donnees.Email;
            }
            else
            {
                _contexte.Clients.Add(new Client
                {
                    UtilisateurId = utilisateur.Id,
                    Nom = donnees.Nom,
                    Prenom = donnees.Prenom,
                    Telephone = donnees.Telephone,
                    Email = donnees.Email,
                    DateCreation = DateTime.UtcNow
                });
            }
        }
        else
        {
            _contexte.Employes.Add(new Employe
            {
                UtilisateurId = utilisateur.Id,
                Nom = donnees.Nom,
                Prenom = donnees.Prenom,
                Fonction = donnees.FonctionEmploye ?? donnees.Role.ToString(),
                Salaire = 0,
                Actif = donnees.Statut == StatutPartage.Actif
            });
        }

        await _contexte.SaveChangesAsync(cancellationToken);

        return new NetPress.Shared.Auth.CompteCreeDto(
            utilisateur.Id,
            $"{donnees.Prenom} {donnees.Nom}".Trim(),
            utilisateur.Email,
            utilisateur.Telephone,
            donnees.Role,
            donnees.Statut,
            donnees.Langue);
    }

    public async Task<bool> MettreAJourLangueAsync(
        int utilisateurId,
        string langue,
        CancellationToken cancellationToken = default)
    {
        Utilisateur? utilisateur = await _contexte.Utilisateurs
            .FirstOrDefaultAsync(u => u.Id == utilisateurId, cancellationToken);

        if (utilisateur is null)
        {
            return false;
        }

        utilisateur.LanguePreferee = langue == "en"
            ? LangueUtilisateur.Anglais
            : LangueUtilisateur.Francais;

        await _contexte.SaveChangesAsync(cancellationToken);
        return true;
    }
}
