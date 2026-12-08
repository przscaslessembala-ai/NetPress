// Importe 'NetPress.Domain.Enums' : donne accès à 'TypeDepense' pour catégoriser les mouvements financiers ; ';' termine la directive.
using NetPress.Domain.Enums;

// Déclare le namespace 'NetPress.Application.Finances' : regroupe les contrats et modèles du module financier ; ';' termine la ligne.
namespace NetPress.Application.Finances;

// Enregistrement immuable résumant les recettes, dépenses et charges salariales sur une période, en FCFA.
public sealed record RapportFinancier(
    DateOnly DateDebut,
    DateOnly DateFin,
    long RecettesConfirmees,
    long SalairesVerses,
    long PrimesVersees,
    long AvancesVersees,
    long AutresDepenses,
    long SalaireMensuelDeBase,
    IReadOnlyList<EmployeFinancier> Employes)
{
    // Calcule dynamiquement le total des dépenses de la période (salaires, primes, avances et autres dépenses).
    public long TotalDepenses => SalairesVerses + PrimesVersees + AvancesVersees + AutresDepenses;

    // Calcule le solde net de trésorerie sur la période (recettes confirmées moins dépenses totales).
    public long Benefice => RecettesConfirmees - TotalDepenses;
}

// Enregistrement immuable représentant les informations salariales d'un employé pour le rapport.
public sealed record EmployeFinancier(int Id, string NomComplet, long SalaireMensuel);

// Enregistrement immuable décrivant une nouvelle dépense, un salaire, une prime ou une avance à enregistrer.
public sealed record NouvelleDepenseFinanciere(TypeDepense Type, string Libelle, int? EmployeId, long Montant, DateTime DateUtc);