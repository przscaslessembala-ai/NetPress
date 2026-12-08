using System.Globalization;
using System.Text;
using NetPress.Domain.Enums;
using NetPress.Shared.Auth;
using NetPress.Shared.Contrats;
using NetPress.Shared.Localisation;

namespace NetPress.Application.Assistant;

/// <summary>
/// Noyau central de l'assistant vocal et textuel : écoute, détecte l'intention de façon polymorphe,
/// contrôle les droits par rôle, demande confirmation si nécessaire, journalise et répond à voix haute.
/// </summary>
public sealed class AssistantNoyau : IAssistantNoyau
{
    private readonly IReadOnlyList<GestionnaireIntentionBase> _gestionnaires;
    private readonly IJournalAssistantStore _journal;
    private readonly IReconnaissanceVocale _reconnaissance;
    private readonly ISyntheseVocale _synthese;

    public AssistantNoyau(
        IEnumerable<GestionnaireIntentionBase> gestionnaires,
        IJournalAssistantStore journal,
        IReconnaissanceVocale reconnaissance,
        ISyntheseVocale synthese)
    {
        ArgumentNullException.ThrowIfNull(gestionnaires);
        _gestionnaires = gestionnaires.ToArray();
        _journal = journal ?? throw new ArgumentNullException(nameof(journal));
        _reconnaissance = reconnaissance ?? throw new ArgumentNullException(nameof(reconnaissance));
        _synthese = synthese ?? throw new ArgumentNullException(nameof(synthese));
    }

    public async Task<ResultatAssistant> EcouterEtTraiterAsync(
        int utilisateurId,
        Role roleUtilisateur,
        string langue = "fr",
        CancellationToken cancellationToken = default)
    {
        string langueNormalisee = SelecteurLangue.Normaliser(langue);
        string texteEcoute = await _reconnaissance.EcouterAsync(langueNormalisee, cancellationToken);

        RequeteAssistant requete = new(utilisateurId, roleUtilisateur, texteEcoute, langueNormalisee);
        return await TraiterDemandeAsync(requete, cancellationToken);
    }

    public async Task<ResultatAssistant> TraiterDemandeAsync(
        RequeteAssistant requete,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(requete);

        string langue = SelecteurLangue.Normaliser(requete.Langue);
        bool estAnglais = langue == "en";

        if (requete.UtilisateurId <= 0)
        {
            string msgId = estAnglais
                ? "Please sign in before using the assistant."
                : "Veuillez vous connecter avant d'utiliser l'assistant.";
            await _synthese.ParlerAsync(msgId, langue, cancellationToken);
            return new ResultatAssistant(false, false, null, "NonAuthentifie", msgId);
        }

        if (string.IsNullOrWhiteSpace(requete.TexteDemande))
        {
            string msgVide = estAnglais
                ? "I did not receive any request."
                : "Je n'ai reçu aucune demande.";
            await _synthese.ParlerAsync(msgVide, langue, cancellationToken);
            return new ResultatAssistant(false, false, null, "DemandeVide", msgVide);
        }

        string texteNormalise = NormaliserTexte(requete.TexteDemande);

        // Appel polymorphe : chaque intention dérivée décide elle-même si elle correspond à la demande.
        GestionnaireIntentionBase? gestionnaire = _gestionnaires.FirstOrDefault(g => g.PeutTraiter(texteNormalise));

        if (gestionnaire is null)
        {
            string msgInconnu = estAnglais
                ? "Sorry, I did not understand your request."
                : "Désolé, je n'ai pas compris votre demande.";

            EntreeJournalAssistant entreeInconnue = await _journal.EnregistrerDemandeAsync(
                requete.UtilisateurId,
                langue,
                requete.TexteDemande.Trim(),
                "Inconnue",
                StatutAssistant.Refuse,
                cancellationToken);

            await _synthese.ParlerAsync(msgInconnu, langue, cancellationToken);
            return new ResultatAssistant(false, false, entreeInconnue.Id, "Inconnue", msgInconnu);
        }

        try
        {
            VerifierAutorisation(gestionnaire, requete.RoleUtilisateur, estAnglais);
        }
        catch (AccesIntentionRefuseException ex)
        {
            EntreeJournalAssistant entreeRefusee = await _journal.EnregistrerDemandeAsync(
                requete.UtilisateurId,
                langue,
                requete.TexteDemande.Trim(),
                gestionnaire.NomIntention,
                StatutAssistant.Refuse,
                cancellationToken);

            await _synthese.ParlerAsync(ex.Message, langue, cancellationToken);
            return new ResultatAssistant(false, false, entreeRefusee.Id, gestionnaire.NomIntention, ex.Message);
        }

        if (gestionnaire.NecessiteConfirmation)
        {
            string resume = gestionnaire.ConstruireResume(requete);
            EntreeJournalAssistant entreeProposee = await _journal.EnregistrerDemandeAsync(
                requete.UtilisateurId,
                langue,
                requete.TexteDemande.Trim(),
                gestionnaire.NomIntention,
                StatutAssistant.Propose,
                cancellationToken);

            await _synthese.ParlerAsync(resume, langue, cancellationToken);
            return new ResultatAssistant(true, true, entreeProposee.Id, gestionnaire.NomIntention, resume);
        }

        ReponseExecutionIntention execution = await gestionnaire.ExecuterAsync(requete, cancellationToken);
        EntreeJournalAssistant entreeConfirmee = await _journal.EnregistrerDemandeAsync(
            requete.UtilisateurId,
            langue,
            requete.TexteDemande.Trim(),
            gestionnaire.NomIntention,
            StatutAssistant.Confirme,
            cancellationToken);

        await _synthese.ParlerAsync(execution.Message, langue, cancellationToken);
        return new ResultatAssistant(
            true,
            false,
            entreeConfirmee.Id,
            gestionnaire.NomIntention,
            execution.Message,
            execution.Donnees,
            execution.FichierPdf,
            execution.NomFichier);
    }

    public async Task<ResultatAssistant> ConfirmerDemandeAsync(
        int journalId,
        int utilisateurId,
        Role roleUtilisateur,
        CancellationToken cancellationToken = default)
    {
        EntreeJournalAssistant? entree = await _journal.ObtenirParIdAsync(journalId, cancellationToken);
        if (entree is null
            || entree.UtilisateurId != utilisateurId
            || entree.Statut != StatutAssistant.Propose)
        {
            return new ResultatAssistant(false, false, journalId, "Introuvable", "Aucune demande en attente pour cet identifiant.");
        }

        GestionnaireIntentionBase? gestionnaire = _gestionnaires
            .FirstOrDefault(g => string.Equals(g.NomIntention, entree.Intention, StringComparison.Ordinal));
        if (gestionnaire is null)
        {
            return new ResultatAssistant(false, false, journalId, entree.Intention, "Intention non prise en charge.");
        }

        string langue = SelecteurLangue.Normaliser(entree.Langue);
        bool estAnglais = langue == "en";

        try
        {
            VerifierAutorisation(gestionnaire, roleUtilisateur, estAnglais);
        }
        catch (AccesIntentionRefuseException ex)
        {
            await _journal.MettreAJourStatutAsync(journalId, StatutAssistant.Refuse, cancellationToken);
            await _synthese.ParlerAsync(ex.Message, langue, cancellationToken);
            return new ResultatAssistant(false, false, journalId, gestionnaire.NomIntention, ex.Message);
        }

        RequeteAssistant requete = new(utilisateurId, roleUtilisateur, entree.Demande, langue);
        ReponseExecutionIntention execution = await gestionnaire.ExecuterAsync(requete, cancellationToken);
        await _journal.MettreAJourStatutAsync(journalId, StatutAssistant.Confirme, cancellationToken);
        await _synthese.ParlerAsync(execution.Message, langue, cancellationToken);

        return new ResultatAssistant(
            true,
            false,
            journalId,
            gestionnaire.NomIntention,
            execution.Message,
            execution.Donnees,
            execution.FichierPdf,
            execution.NomFichier);
    }

    public async Task<ResultatAssistant> RefuserDemandeAsync(
        int journalId,
        int utilisateurId,
        CancellationToken cancellationToken = default)
    {
        EntreeJournalAssistant? entree = await _journal.ObtenirParIdAsync(journalId, cancellationToken);
        if (entree is null
            || entree.UtilisateurId != utilisateurId
            || entree.Statut != StatutAssistant.Propose)
        {
            return new ResultatAssistant(false, false, journalId, "Introuvable", "Aucune demande en attente pour cet identifiant.");
        }

        string langue = SelecteurLangue.Normaliser(entree.Langue);
        bool estAnglais = langue == "en";

        await _journal.MettreAJourStatutAsync(journalId, StatutAssistant.Refuse, cancellationToken);
        string message = estAnglais ? "Action cancelled." : "Action annulée.";
        await _synthese.ParlerAsync(message, langue, cancellationToken);

        return new ResultatAssistant(true, false, journalId, entree.Intention, message);
    }

    private static void VerifierAutorisation(
        GestionnaireIntentionBase gestionnaire,
        Role role,
        bool estAnglais)
    {
        if (!gestionnaire.EstAutorisePourRole(role))
        {
            string message = estAnglais
                ? $"Sorry, your role ({role}) is not authorized to perform this action."
                : $"Désolé, votre rôle ({role}) ne permet pas d'effectuer cette action.";
            throw new AccesIntentionRefuseException(role, gestionnaire.NomIntention, message);
        }
    }

    private static string NormaliserTexte(string texte)
    {
        string decompose = texte.Trim().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(decompose.Length);
        foreach (char c in decompose)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            {
                sb.Append(char.ToLowerInvariant(c));
            }
        }
        return sb.ToString().Normalize(NormalizationForm.FormC);
    }
}
