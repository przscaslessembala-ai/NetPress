namespace NetPress.Shared;

public interface IEmailService
{
    Task<bool> EnvoyerAsync(string adresse, string sujet, string corps, string? pieceJointe = null);
}