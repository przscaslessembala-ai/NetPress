using Microsoft.EntityFrameworkCore;
using NetPress.Infrastructure;
using NetPress.Infrastructure.Data;

var builder = WebApplication.CreateBuilder(args);

// Chaîne de connexion MySQL (XAMPP) : dans appsettings.Development.json, jamais dans Git
var connectionString = builder.Configuration.GetConnectionString("NetPress")
    ?? throw new InvalidOperationException(
        "Chaîne de connexion 'NetPress' introuvable. Voir GUIDE-XAMPP.md.");

builder.Services.AddNetPressInfrastructure(connectionString);
builder.Services.AddControllers();
builder.Services.AddOpenApi();

// CORS : les trois espaces (Admin, Employee, Customer) appellent cette API.
// Les adresses seront précisées quand chaque frontend aura son port.
builder.Services.AddCors(o => o.AddPolicy("Frontends", p =>
    p.AllowAnyHeader().AllowAnyMethod().SetIsOriginAllowed(_ => true)));

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    // En développement : applique les migrations et ajoute les données de départ.
    // Il faut que MySQL soit démarré dans XAMPP.
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<NetPressDbContext>();
    await db.Database.MigrateAsync();
    // false par défaut : pas de faux clients ni de fausses commandes.
    // Pour en avoir en local, mets "NetPress": { "DonneesDeTest": true } dans appsettings.Development.json.
    var donneesDeTest = builder.Configuration.GetValue<bool>("NetPress:DonneesDeTest");
    await DbInitializer.SeedAsync(db, donneesDeTest);
}

app.UseHttpsRedirection();
app.UseCors("Frontends");
app.UseAuthorization();
app.MapControllers();

app.MapGet("/api/sante", () => Results.Ok(new { application = "NetPress", statut = "ok" }));

app.Run();
