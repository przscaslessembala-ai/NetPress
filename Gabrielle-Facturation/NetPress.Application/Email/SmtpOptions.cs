namespace NetPress.Application.Email;

public class SmtpOptions
{
    public string Serveur { get; set; } = "smtp.gmail.com";
    public int Port { get; set; } = 587;
    public string Utilisateur { get; set; } = "";
    public string MotDePasse { get; set; } = "";
    public string Expediteur { get; set; } = "";
}