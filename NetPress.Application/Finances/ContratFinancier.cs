// Déclare le namespace 'NetPress.Application.Finances' : regroupe les contrats et modèles liés à la gestion financière ; ';' termine la ligne.
namespace NetPress.Application.Finances;

// Déclare l'interface publique 'IServiceFinancier' : définit le contrat des opérations financières de NetPress.
public interface IServiceFinancier
{
    // Calcule et retourne le rapport financier agrégé entre 'debut' et 'fin' (inclus), avec prise en charge de l'annulation.
    Task<RapportFinancier> ObtenirRapportAsync(DateOnly debut, DateOnly fin, CancellationToken cancellationToken = default);

    // Enregistre une nouvelle dépense, un salaire, une prime ou une avance selon 'NouvelleDepenseFinanciere'.
    Task AjouterDepenseAsync(NouvelleDepenseFinanciere demande, CancellationToken cancellationToken = default);

    // Génère et retourne les octets ('byte[]') d'un rapport financier au format PDF pour la période demandée.
    Task<byte[]> GenererRapportPdfAsync(DateOnly debut, DateOnly fin, CancellationToken cancellationToken = default);
}