using NetPress.Shared;

namespace NetPress.Application.Email;

public class EmailServiceFichier : IEmailService
{
    private readonly string _dossier;

    public EmailServiceFichier(string dossier = "EmailsTest")
    {
        _dossier = dossier;
    }

    public async Task<bool> EnvoyerAsync(string adresse, string sujet, string corps, string? pieceJointe = null)
    {
        try
        {
            Directory.CreateDirectory(_dossier);
            var nom = Path.Combine(_dossier, $"{DateTime.Now:yyyyMMdd_HHmmss}_{Guid.NewGuid():N}.txt");
            var contenu = $"À : {adresse}\nSujet : {sujet}\nPièce jointe : {pieceJointe ?? "aucune"}\n\n{corps}";
            await File.WriteAllTextAsync(nom, contenu);
            return true;
        }
        catch
        {
            return false;
        }
    }
}