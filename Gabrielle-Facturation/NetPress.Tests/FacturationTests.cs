using NetPress.Application.Assistant;
using NetPress.Application.Facturation;
using NetPress.Application.Pdf;
using NetPress.Shared.Dtos;
using Xunit;

namespace NetPress.Tests;

public class FacturationTests
{
    [Fact]
    public void Avance_5000_sur_20000_laisse_15000()
        => Assert.Equal(15000, CalculFacture.CalculerReste(20000, new long[] { 5000 }));

    [Fact]
    public void Paiement_15000_ramene_le_reste_a_zero()
        => Assert.Equal(0, CalculFacture.CalculerReste(20000, new long[] { 5000, 15000 }));

    [Fact]
    public void Paiement_16000_sur_reste_15000_est_refuse()
        => Assert.Throws<InvalidOperationException>(() => CalculFacture.VerifierPaiement(16000, 15000));

    [Fact]
    public void Paiement_zero_est_refuse()
        => Assert.Throws<InvalidOperationException>(() => CalculFacture.VerifierPaiement(0, 15000));

    [Fact]
    public void Express_30_pourcent_et_remise()
    {
        long sousTotal = 10000;
        long supp = CalculFacture.CalculerSupplementExpress(sousTotal, true, 30);
        Assert.Equal(3000, supp);
        Assert.Equal(12000, CalculFacture.CalculerTotal(sousTotal, supp, 1000));
    }

    [Theory]
    [InlineData(0, "0-7 j")]
    [InlineData(7, "0-7 j")]
    [InlineData(8, "8-30 j")]
    [InlineData(30, "8-30 j")]
    [InlineData(31, "30+ j")]
    public void Tranche_anciennete_correcte(int jours, string attendu)
        => Assert.Equal(attendu, ImpayeService.Tranche(jours));

    [Theory]
    [InlineData(8, 10000, 0)]
    [InlineData(9, 10000, 1000)]
    [InlineData(19, 20000, 2000)]
    public void Fidelite_remise_au_10e_depot(int nbAvant, long sousTotal, long attendu)
        => Assert.Equal(attendu, FideliteService.CalculerRemise(nbAvant, sousTotal));

    [Fact]
    public void Montant_parle_en_francs_cfa()
    {
        Assert.Contains("francs CFA", AssistantFacturationService.MontantParle(15000, "fr"));
        Assert.Contains("CFA francs", AssistantFacturationService.MontantParle(15000, "en"));
    }

    [Fact]
    public void Le_pdf_de_facture_est_cree()
    {
        var dossier = Path.Combine(Path.GetTempPath(), "netpress_test_" + Guid.NewGuid().ToString("N"));
        var facture = new FactureDto("NP-2026-00012", "NP-2026-00012", DateTime.Now, "Paul Mbarga",
            new List<LigneFactureDto> { new("Chemise (repassage)", 2, 1000), new("Costume (nettoyage à sec)", 1, 5000) },
            0, 0, 7000, 5000);

        var chemin = new FacturePdfService().Generer(facture, dossier);

        Assert.True(File.Exists(chemin));
        Assert.True(new FileInfo(chemin).Length > 0);
    }

    [Fact]
    public void Le_pdf_de_recu_est_cree()
    {
        var dossier = Path.Combine(Path.GetTempPath(), "netpress_recu_" + Guid.NewGuid().ToString("N"));
        var recu = new RecuDto("R-NP-2026-00012-1", "NP-2026-00012", "Paul Mbarga",
            DateTime.Now, "Orange Money", "OM123456", 5000, 2000);

        var chemin = new RecuPdfService().Generer(recu, dossier);

        Assert.True(File.Exists(chemin));
    }
}