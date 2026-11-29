namespace NetPress.Shared.Contrats;

/// <summary>Reconnaissance vocale : « je parle, le texte s'affiche ». Joseph branche le vrai fournisseur.</summary>
public interface IReconnaissanceVocale
{
    /// <param name="langue">"fr" ou "en"</param>
    Task<string> EcouterAsync(string langue, CancellationToken ct = default);
}

/// <summary>Synthèse vocale : l'assistant répond à voix haute.</summary>
public interface ISyntheseVocale
{
    Task ParlerAsync(string texte, string langue, CancellationToken ct = default);
}

/// <summary>Envoi d'e-mails (factures, reçus, retards). Gabrielle branche le vrai service SMTP.</summary>
public interface IEmailService
{
    /// <returns>true si l'envoi a réellement réussi (obligatoire avant toute mise en solde).</returns>
    Task<bool> EnvoyerAsync(string destinataire, string sujet, string corps,
        string? pieceJointeChemin = null, CancellationToken ct = default);
}
