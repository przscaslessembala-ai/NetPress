// Importe 'Microsoft.AspNetCore.Builder' : fournit 'WebApplication' et les méthodes de configuration du pipeline HTTP ; ';' termine la directive.
using Microsoft.AspNetCore.Builder;

// Importe 'Microsoft.EntityFrameworkCore' : fournit les extensions de base de données comme 'MigrateAsync' ; ';' termine la directive.
using Microsoft.EntityFrameworkCore;

// Importe 'Microsoft.Extensions.DependencyInjection' : fournit 'AddSingleton', 'AddScoped' et l'enregistrement des services dans le conteneur DI ; ';' termine la directive.
using Microsoft.Extensions.DependencyInjection;

// Importe 'Microsoft.Extensions.Hosting' : fournit 'IsDevelopment' et la gestion des environnements d'exécution ; ';' termine la directive.
using Microsoft.Extensions.Hosting;

// Importe 'NetPress.Admin.Auth' : fournit 'AuthAdminGuard', 'ControleAccesEspaceAdmin', 'EtatSessionAdmin', 'ServiceConnexionAdmin' et 'VerificateurActionAdmin' ; ';' termine la directive.
using NetPress.Admin.Auth;

// Importe 'NetPress.Admin.Components' : fournit 'PanneauConnexionAdmin' ; ';' termine la directive.
using NetPress.Admin.Components;

// Importe 'NetPress.Application.Auth' : fournit 'AuthService' et 'OptionsAuthentification' ; ';' termine la directive.
using NetPress.Application.Auth;

// Importe 'NetPress.Shared.Auth' : fournit 'IAuthService' ; ';' termine la directive.
using NetPress.Shared.Auth;

// Importe 'NetPress.Infrastructure' : fournit 'AddNetPressInfrastructure' et les types d'infrastructure ; ';' termine la directive.
using NetPress.Infrastructure;

// Importe 'NetPress.Infrastructure.Data' : fournit 'NetPressDbContext', 'DbInitializer' et 'CompteGerantInitial' ; ';' termine la directive.
using NetPress.Infrastructure.Data;

// Crée le constructeur d'application web pour 'NetPress.Admin' avec les arguments de ligne de commande 'args'.
var builder = WebApplication.CreateBuilder(args);

// Charge la même clé de signature que l'API afin que les sessions soient cohérentes entre les espaces.
OptionsAuthentification optionsAuthentification = new()
{
    // Priorité : configuration -> variable d'environnement -> valeur par défaut de 'OptionsAuthentification'.
    CleSignatureJeton = builder.Configuration["Authentification:CleSignatureJeton"]
        ?? Environment.GetEnvironmentVariable("NETPRESS_JETON_SECRET")
        ?? new OptionsAuthentification().CleSignatureJeton,

    // Durée de validité en minutes (480 minutes = 8 heures par défaut).
    DureeValiditeMinutes = builder.Configuration.GetValue<int?>("Authentification:DureeValiditeMinutes") ?? 480,

    // Autorise la connexion test uniquement en environnement 'Development' si activée dans la configuration.
    AutoriserFauxLoginTest = builder.Environment.IsDevelopment()
        && builder.Configuration.GetValue<bool>("Authentification:AutoriserFauxLoginTest")
};

// Bloque le démarrage hors 'Development' si la clé secrète par défaut n'a pas été remplacée.
if (!builder.Environment.IsDevelopment()
    && optionsAuthentification.CleSignatureJeton == new OptionsAuthentification().CleSignatureJeton)
{
    throw new InvalidOperationException("Configure NETPRESS_JETON_SECRET avec une clé privée avant le démarrage en production.");
}

// Enregistre 'optionsAuthentification' comme singleton partagé pour toute la durée de vie de l'application.
builder.Services.AddSingleton(optionsAuthentification);

// Lit la connexion locale définie dans la configuration ou la variable d'environnement.
string chaineConnexion = builder.Configuration.GetConnectionString("NetPress")
    ?? Environment.GetEnvironmentVariable("NETPRESS_CONNECTION_STRING")
    ?? throw new InvalidOperationException("Configure la connexion MySQL NetPress dans ConnectionStrings:NetPress ou NETPRESS_CONNECTION_STRING.");

// Enregistre le contexte MySQL, les dépôts et le magasin d'authentification réellement relié aux comptes.
builder.Services.AddNetPressInfrastructure(chaineConnexion);

// Enregistre 'AuthService' et 'ServiceInscription' avec une portée par requête/circuit ('Scoped').
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IInscriptionService, ServiceInscription>();
builder.Services.AddSingleton<NetPress.Shared.Localisation.SelecteurLangue>();

// Enregistre 'AuthAdminGuard' avec une portée 'Scoped' : il recevra automatiquement 'IAuthService' par injection de dépendances.
builder.Services.AddScoped<AuthAdminGuard>();

// Enregistre 'EtatSessionAdmin' avec une portée 'Scoped' pour conserver la session active et notifier les abonnés.
builder.Services.AddScoped<EtatSessionAdmin>();

// Enregistre 'ServiceConnexionAdmin' avec une portée 'Scoped' : il recevra 'AuthAdminGuard' et 'EtatSessionAdmin' par injection de dépendances.
builder.Services.AddScoped<ServiceConnexionAdmin>();

// Enregistre 'ControleAccesEspaceAdmin' avec une portée 'Scoped' : il recevra 'IAuthService' et 'EtatSessionAdmin' par injection de dépendances.
builder.Services.AddScoped<ControleAccesEspaceAdmin>();

// Enregistre 'VerificateurActionAdmin' avec une portée 'Scoped' : il recevra 'ControleAccesEspaceAdmin' et 'EtatSessionAdmin' par injection de dépendances.
builder.Services.AddScoped<VerificateurActionAdmin>();

// Enregistre 'PanneauConnexionAdmin' et 'PanneauAssistantAdmin' avec une portée 'Scoped'.
builder.Services.AddScoped<PanneauConnexionAdmin>();
builder.Services.AddScoped<PanneauAssistantAdmin>();

// Construit l'application 'WebApplication' à partir des services enregistrés dans 'builder.Services'.
var app = builder.Build();

// Applique les migrations et prépare les données nécessaires avant le démarrage de l'interface.
using (var portee = app.Services.CreateScope())
{
    // Résout 'NetPressDbContext' dans la portée créée puis applique les migrations en attente.
    var contexte = portee.ServiceProvider.GetRequiredService<NetPressDbContext>();
    await contexte.Database.MigrateAsync();

    // Lit les identifiants du compte gérant initial depuis la configuration ou les variables d'environnement.
    string? email = app.Configuration["NetPress:CompteGerantInitial:Email"]
        ?? Environment.GetEnvironmentVariable("NETPRESS_ADMIN_EMAIL");
    string? telephone = app.Configuration["NetPress:CompteGerantInitial:Telephone"]
        ?? Environment.GetEnvironmentVariable("NETPRESS_ADMIN_PHONE");
    string? motDePasse = app.Configuration["NetPress:CompteGerantInitial:MotDePasse"]
        ?? Environment.GetEnvironmentVariable("NETPRESS_ADMIN_INITIAL_PASSWORD");

    // En développement, complète les champs manquants avec les constantes de développement de 'DbInitializer'.
    if (app.Environment.IsDevelopment())
    {
        email ??= DbInitializer.EmailGerantDeveloppement;
        telephone ??= DbInitializer.TelephoneGerantDeveloppement;
        motDePasse ??= DbInitializer.MotDePasseGerantDeveloppement;
    }

    // Crée 'CompteGerantInitial' uniquement si les trois informations sont renseignées.
    CompteGerantInitial? compteInitial = string.IsNullOrWhiteSpace(email)
        || string.IsNullOrWhiteSpace(telephone)
        || string.IsNullOrWhiteSpace(motDePasse)
        ? null
        : new CompteGerantInitial(email, telephone, motDePasse);

    // Active les données de test uniquement en développement si 'NetPress:DonneesDeTest' est vrai.
    bool avecDonneesDeTest = app.Environment.IsDevelopment()
        && app.Configuration.GetValue<bool>("NetPress:DonneesDeTest");

    // Exécute l'initialisation idempotente de la base de données.
    await DbInitializer.SeedAsync(contexte, avecDonneesDeTest, compteInitial);
}

// Configure le pipeline HTTP selon l'environnement ('Development' vs production).
if (!app.Environment.IsDevelopment())
{
    // Redirige vers '/Error' en cas d'exception non gérée.
    app.UseExceptionHandler("/Error", createScopeForErrors: true);

    // Active HSTS pour renforcer la sécurité HTTPS en production.
    app.UseHsts();
}

// Redirige automatiquement les requêtes HTTP vers HTTPS.
app.UseHttpsRedirection();

// Active la distribution des fichiers statiques ('wwwroot', CSS, JS).
app.UseStaticFiles();

// Démarre l'application 'NetPress.Admin' et écoute les requêtes entrantes.
app.Run();