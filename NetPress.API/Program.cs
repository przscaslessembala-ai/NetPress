// Importe 'Microsoft.AspNetCore.Authentication' : fournit 'AuthenticationSchemeOptions' pour les schémas d'authentification.
using Microsoft.AspNetCore.Authentication;

// Importe 'Microsoft.AspNetCore.Builder' : fournit 'WebApplicationBuilder', 'WebApplication' et les méthodes de routage/pipeline HTTP.
using Microsoft.AspNetCore.Builder;

// Importe 'Microsoft.EntityFrameworkCore' : fournit 'MigrateAsync' pour appliquer les migrations EF Core.
using Microsoft.EntityFrameworkCore;

// Importe les namespaces internes de 'NetPress.API' (authentification, assistant, sécurité, endpoints).
using NetPress.API.Assistant;
using NetPress.API.Auth;
using NetPress.API.Securite;

// Importe les services applicatifs de 'NetPress.Application' (auth, finances, tableau de bord, tickets).
using NetPress.Application.Auth;
using NetPress.Application.Finances;
using NetPress.Application.TableauDeBord;
using NetPress.Application.Tickets;

// Importe l'infrastructure ('AddNetPressInfrastructure', 'NetPressDbContext', 'DbInitializer') et les types partagés ('Role').
using NetPress.Infrastructure;
using NetPress.Infrastructure.Data;
using NetPress.Shared.Auth;

// Crée le constructeur d'application web pour 'NetPress.API' avec les arguments de ligne de commande 'args'.
WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

// Enregistre la génération de la spécification OpenAPI native .NET 10.
builder.Services.AddOpenApi();

// Charge la configuration d'authentification (clé de signature, durée de validité, faux login test en dev uniquement).
OptionsAuthentification optionsAuth = new()
{
    CleSignatureJeton = builder.Configuration["Authentification:CleSignatureJeton"]
        ?? Environment.GetEnvironmentVariable("NETPRESS_JETON_SECRET")
        ?? new OptionsAuthentification().CleSignatureJeton,
    DureeValiditeMinutes = builder.Configuration.GetValue<int?>("Authentification:DureeValiditeMinutes") ?? 480,
    AutoriserFauxLoginTest = builder.Environment.IsDevelopment()
        && builder.Configuration.GetValue<bool>("Authentification:AutoriserFauxLoginTest")
};

// Bloque le démarrage hors 'Development' si la clé secrète par défaut n'a pas été remplacée.
if (!builder.Environment.IsDevelopment()
    && optionsAuth.CleSignatureJeton == new OptionsAuthentification().CleSignatureJeton)
    throw new InvalidOperationException("Configure NETPRESS_JETON_SECRET avec une clé privée avant le démarrage en production.");

// Enregistre 'optionsAuth' et 'ServiceValidationJeton' en singleton ; 'AuthService' et 'ServiceInscription' en scoped par requête.
builder.Services.AddSingleton(optionsAuth);
builder.Services.AddSingleton<IValidationJeton, ServiceValidationJeton>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IInscriptionService, ServiceInscription>();

// Configure le schéma d'authentification personnalisé 'NetPressBearer'.
builder.Services
    .AddAuthentication("NetPressBearer")
    .AddScheme<AuthenticationSchemeOptions, AuthentificationParJeton>("NetPressBearer", _ => { });

// Déclare les politiques d'autorisation basées sur les rôles ('Role').
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("Gerant", policy => policy.RequireRole(Role.Gerant.ToString()));
    options.AddPolicy("TicketsAccueil", policy =>
        policy.RequireRole(Role.Gerant.ToString(), Role.Receptionniste.ToString()));
});

// Récupère la chaîne de connexion MySQL ou lève une exception explicite si absente.
string chaineConnexion = builder.Configuration.GetConnectionString("NetPress")
    ?? Environment.GetEnvironmentVariable("NETPRESS_CONNECTION_STRING")
    ?? throw new InvalidOperationException(
        "Configure la connexion MySQL NetPress dans ConnectionStrings:NetPress ou NETPRESS_CONNECTION_STRING.");

// Enregistre les services d'infrastructure (DbContext MySQL, dépôts, etc.).
builder.Services.AddNetPressInfrastructure(chaineConnexion);

// Construit l'instance 'WebApplication'.
WebApplication app = builder.Build();

// Applique les migrations et initialise les données de référence dans une portée de services dédiée.
using (IServiceScope portee = app.Services.CreateScope())
{
    NetPressDbContext contexte = portee.ServiceProvider.GetRequiredService<NetPressDbContext>();
    await contexte.Database.MigrateAsync();
    await DbInitializer.SeedAsync(contexte, app.Configuration.GetValue<bool>("NetPress:DonneesDeTest"));
}

// Expose le document OpenAPI uniquement en environnement de développement.
if (app.Environment.IsDevelopment())
    app.MapOpenApi();

// Configure le pipeline HTTP : redirection HTTPS, authentification puis autorisation.
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();

// Enregistre les routes d'authentification et de l'assistant vocal/textuel.
app.MapAuthEndpoints();
app.MapAssistantEndpoints();

// Endpoint GET protégé par la politique 'Gerant' : retourne les indicateurs du tableau de bord.
app.MapGet("/api/tableau-de-bord", async (
        ITableauDeBordService service,
        CancellationToken annulation) =>
        await service.ObtenirIndicateursAsync(DateTime.UtcNow, annulation))
    .RequireAuthorization("Gerant");

// Endpoint GET protégé par la politique 'Gerant' : retourne les statistiques clients par période et l'inventaire détaillé.
app.MapGet("/api/tableau-de-bord/details", async (
        IStatistiquesDetailleesAdmin stats,
        CancellationToken annulation) =>
{
    StatistiquesClientsPeriode clients = await stats.ObtenirClientsParPeriodeAsync(DateTime.UtcNow, annulation);
    InventairePressingDto inventaire = await stats.ObtenirInventaireAsync(DateTime.UtcNow, annulation);
    return Results.Ok(new { Clients = clients, Inventaire = inventaire });
})
    .RequireAuthorization("Gerant");

// Endpoint GET protégé par 'TicketsAccueil' : recherche un ticket par numéro de commande (404 si absent).
app.MapGet("/api/tickets/{numeroCommande}", async (
        string numeroCommande,
        IServiceTickets service,
        CancellationToken annulation) =>
{
    TicketCommande? ticket = await service.RechercherAsync(numeroCommande, annulation);
    return ticket is null ? Results.NotFound() : Results.Ok(ticket);
})
    .RequireAuthorization("TicketsAccueil");

// Endpoint GET protégé par 'Gerant' : retourne le rapport financier entre 'debut' et 'fin'.
app.MapGet("/api/finances", async (
        DateOnly debut,
        DateOnly fin,
        IServiceFinancier service,
        CancellationToken annulation) =>
        await service.ObtenirRapportAsync(debut, fin, annulation))
    .RequireAuthorization("Gerant");

// Endpoint GET protégé par 'Gerant' : génère et télécharge le rapport financier au format PDF.
app.MapGet("/api/finances/rapport.pdf", async (
        DateOnly debut,
        DateOnly fin,
        IServiceFinancier service,
        CancellationToken annulation) =>
{
    byte[] pdf = await service.GenererRapportPdfAsync(debut, fin, annulation);
    string nomFichier = $"rapport-financier-{debut:yyyyMMdd}-{fin:yyyyMMdd}.pdf";
    return Results.File(pdf, "application/pdf", nomFichier);
})
    .RequireAuthorization("Gerant");

// Endpoint POST protégé par 'Gerant' : enregistre une nouvelle dépense financière.
app.MapPost("/api/finances/depenses", EnregistrerDepenseAsync)
    .RequireAuthorization("Gerant");

// Démarre le serveur web et écoute les requêtes HTTP.
app.Run();

// Fonction locale asynchrone : ajoute une dépense et convertit 'ArgumentException' en réponse HTTP 400 (BadRequest).
async Task<IResult> EnregistrerDepenseAsync(
    NouvelleDepenseFinanciere demande,
    IServiceFinancier service,
    CancellationToken annulation)
{
    try
    {
        await service.AjouterDepenseAsync(demande, annulation);
        return Results.NoContent();
    }
    catch (ArgumentException erreur)
    {
        return Results.BadRequest(new { message = erreur.Message });
    }
}