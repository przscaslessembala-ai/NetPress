using NetPress.Domain.Entities;

namespace NetPress.Shared.Dtos;

public record LigneFactureDto(string Designation, int Quantite, long PrixUnitaire)
{
    public long Total => Quantite * PrixUnitaire;
}

public record FactureDto(
    string Numero,
    string NumeroCommande,
    DateTime DateEmission,
    string NomClient,
    List<LigneFactureDto> Lignes,
    long SupplementExpress,
    long Remise,
    long MontantTotal,
    long TotalPaye)
{
    public long ResteAPayer => MontantTotal - TotalPaye;
}

public record RecuDto(
    string NumeroRecu,
    string NumeroCommande,
    string NomClient,
    DateTime DatePaiement,
    string ModePaiement,
    string? Reference,
    long MontantPaye,
    long ResteApres);

public record PaiementRequest(int CommandeId, long Montant, ModePaiement Mode, string? Reference);

public record PaiementResultDto(int PaiementId, string NumeroRecu, long ResteAPayer, string? RecuChemin);

public record ImpayeDto(int CommandeId, string NumeroCommande, string NomClient,
    long Total, long Paye, long Reste, int AncienneteJours, string Tranche);

public record SoldeClientDto(int ClientId, string NomClient, long ResteTotal,
    long Tranche0a7, long Tranche8a30, long Tranche30Plus);

public record MesFactureDto(int CommandeId, string NumeroCommande, string NumeroFacture,
    DateTime DateEmission, long Total, long Paye, long Reste);

public record MesPaiementDto(int Id, int CommandeId, string NumeroCommande,
    DateTime DatePaiement, long Montant, string Mode, string? Reference);

public record CommandeClientDto(int Id, string Numero, string Statut,
    DateTime DateDepot, DateTime? DateLivraisonPrevue, long Total);

public record RapportFinancierDto(int Annee, int Mois, long Recettes, long Depenses, long Benefice);