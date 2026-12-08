// Déclare le namespace 'NetPress.Application.Tickets' : regroupe les contrats et modèles liés aux tickets de commande ; ';' termine la ligne.
namespace NetPress.Application.Tickets;

// Définit la recherche d'une commande par le code porté sur son ticket : 'public' rend l'interface visible aux autres projets ; 'interface' définit un contrat sans implémentation.
public interface IServiceTickets
{
    // Recherche une commande précise à partir du numéro scanné : retourne 'TicketCommande?' (null si introuvable) de manière asynchrone.
    Task<TicketCommande?> RechercherAsync(string numeroCommande, CancellationToken cancellationToken = default);

    // Retourne les tickets des dépôts les plus récents : 'nombre = 25' fixe la limite par défaut à 25 éléments ; retourne une liste en lecture seule.
    Task<IReadOnlyList<TicketCommande>> ListerRecentsAsync(int nombre = 25, CancellationToken cancellationToken = default);
}