// Déclare le namespace 'NetPress.Application.TableauDeBord' : regroupe les contrats et modèles liés au tableau de bord ; ';' termine la ligne.
namespace NetPress.Application.TableauDeBord;

// Contrat de lecture métier des indicateurs destinés au gérant : 'public' rend l'interface visible aux autres projets ; 'interface' définit un contrat sans implémentation.
public interface ITableauDeBordService
{
    // Calcule les indicateurs à la date UTC fournie : retourne une 'Task<IndicateursTableauDeBord>' asynchrone et accepte un 'CancellationToken' optionnel.
    Task<IndicateursTableauDeBord> ObtenirIndicateursAsync(DateTime maintenantUtc, CancellationToken cancellationToken = default);
}