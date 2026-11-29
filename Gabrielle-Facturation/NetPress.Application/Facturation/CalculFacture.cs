namespace NetPress.Application.Facturation;

public static class CalculFacture
{
    public static long CalculerSousTotal(IEnumerable<(long prixUnitaire, int quantite)> lignes)
        => lignes.Sum(l => l.prixUnitaire * l.quantite);

    public static long CalculerSupplementExpress(long sousTotal, bool urgent, int pourcentage)
        => urgent ? sousTotal * pourcentage / 100 : 0;

    // Total = somme(prix x quantité) + supplément express - remise
    public static long CalculerTotal(long sousTotal, long supplement, long remise)
        => Math.Max(sousTotal + supplement - remise, 0);

    public static long CalculerReste(long total, IEnumerable<long> paiements)
        => total - paiements.Sum();

    // Un paiement ne peut pas dépasser le reste
    public static void VerifierPaiement(long montant, long reste)
    {
        if (montant <= 0)
            throw new InvalidOperationException("Le montant doit être positif.");
        if (montant > reste)
            throw new InvalidOperationException(
                $"Paiement refusé : {montant} FCFA dépasse le reste à payer ({reste} FCFA).");
    }

    public static string Fcfa(long montant) => $"{montant:N0} FCFA";
}