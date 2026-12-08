using NetPress.Shared.Contrats;
using NetPress.Shared.Localisation;

namespace NetPress.Application.Assistant;

/// <summary>Fournisseur C# pur de reconnaissance vocale par file d'entrée ou lecteur personnalisé.</summary>
public sealed class ReconnaissanceVocaleTexte : IReconnaissanceVocale
{
    private readonly Queue<string> _entreesEnAttente = new();
    private readonly Func<string, CancellationToken, Task<string>>? _sourcePersonnalisee;

    public ReconnaissanceVocaleTexte()
    {
    }

    public ReconnaissanceVocaleTexte(Func<string, CancellationToken, Task<string>> sourcePersonnalisee)
    {
        _sourcePersonnalisee = sourcePersonnalisee ?? throw new ArgumentNullException(nameof(sourcePersonnalisee));
    }

    /// <summary>Ajoute une phrase captée (micro ou saisie) dans la file d'écoute.</summary>
    public void EnregistrerPhrase(string texte)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(texte);
        _entreesEnAttente.Enqueue(texte.Trim());
    }

    public async Task<string> EcouterAsync(string langue, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        if (_entreesEnAttente.Count > 0)
        {
            return _entreesEnAttente.Dequeue();
        }

        if (_sourcePersonnalisee is not null)
        {
            return await _sourcePersonnalisee(SelecteurLangue.Normaliser(langue), ct);
        }

        return string.Empty;
    }
}

/// <summary>Fournisseur C# pur de synthèse vocale mémorisant les réponses prononcées.</summary>
public sealed class SyntheseVocaleMemoire : ISyntheseVocale
{
    private readonly List<(string Texte, string Langue)> _messagesPrononces = [];
    private readonly Action<string, string>? _callback;

    public SyntheseVocaleMemoire(Action<string, string>? callback = null)
    {
        _callback = callback;
    }

    public IReadOnlyList<(string Texte, string Langue)> MessagesPrononces => _messagesPrononces;

    public Task ParlerAsync(string texte, string langue, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        string langueNormalisee = SelecteurLangue.Normaliser(langue);
        string contenu = texte?.Trim() ?? string.Empty;

        _messagesPrononces.Add((contenu, langueNormalisee));
        _callback?.Invoke(contenu, langueNormalisee);

        return Task.CompletedTask;
    }
}
