using Microsoft.EntityFrameworkCore;
using NetPress.Application.Assistant;
using NetPress.Domain.Entities;
using NetPress.Domain.Enums;
using NetPress.Infrastructure.Data;
using NetPress.Shared.Localisation;

namespace NetPress.Infrastructure.Donnees;

/// <summary>Persiste et lit le journal des commandes vocales et textuelles dans MySQL.</summary>
public sealed class JournalAssistantMySQL : IJournalAssistantStore
{
    private readonly NetPressDbContext _contexte;

    public JournalAssistantMySQL(NetPressDbContext contexte)
    {
        _contexte = contexte ?? throw new ArgumentNullException(nameof(contexte));
    }

    public async Task<EntreeJournalAssistant> EnregistrerDemandeAsync(
        int utilisateurId,
        string langue,
        string demande,
        string intention,
        StatutAssistant statut,
        CancellationToken cancellationToken = default)
    {
        string langueNormalisee = SelecteurLangue.Normaliser(langue);
        LangueUtilisateur langueDomaine = langueNormalisee == "en"
            ? LangueUtilisateur.Anglais
            : LangueUtilisateur.Francais;

        JournalAssistant entite = new()
        {
            UtilisateurId = utilisateurId,
            Langue = langueDomaine,
            Demande = demande,
            Intention = intention,
            Statut = statut,
            DateHeure = DateTime.UtcNow
        };

        _contexte.JournalAssistant.Add(entite);
        await _contexte.SaveChangesAsync(cancellationToken);

        return Convertir(entite);
    }

    public async Task<EntreeJournalAssistant?> ObtenirParIdAsync(
        int journalId,
        CancellationToken cancellationToken = default)
    {
        JournalAssistant? entite = await _contexte.JournalAssistant.AsNoTracking()
            .FirstOrDefaultAsync(j => j.Id == journalId, cancellationToken);

        return entite is null ? null : Convertir(entite);
    }

    public async Task MettreAJourStatutAsync(
        int journalId,
        StatutAssistant nouveauStatut,
        CancellationToken cancellationToken = default)
    {
        JournalAssistant? entite = await _contexte.JournalAssistant
            .FirstOrDefaultAsync(j => j.Id == journalId, cancellationToken);

        if (entite is null)
        {
            return;
        }

        entite.Statut = nouveauStatut;
        await _contexte.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<EntreeJournalAssistant>> ListerParUtilisateurAsync(
        int utilisateurId,
        int limite = 20,
        CancellationToken cancellationToken = default)
    {
        int max = Math.Clamp(limite, 1, 100);
        List<JournalAssistant> entrees = await _contexte.JournalAssistant.AsNoTracking()
            .Where(j => j.UtilisateurId == utilisateurId)
            .OrderByDescending(j => j.DateHeure)
            .Take(max)
            .ToListAsync(cancellationToken);

        return entrees.Select(Convertir).ToArray();
    }

    private static EntreeJournalAssistant Convertir(JournalAssistant entite) =>
        new(
            entite.Id,
            entite.UtilisateurId,
            entite.Langue == LangueUtilisateur.Anglais ? "en" : "fr",
            entite.Demande,
            entite.Intention,
            entite.Statut,
            entite.DateHeure);
}
