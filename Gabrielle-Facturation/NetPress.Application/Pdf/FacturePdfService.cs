using NetPress.Application.Facturation;
using NetPress.Shared.Dtos;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace NetPress.Application.Pdf;

public class FacturePdfService
{
    private const string BleuMarine = "#0B1F4B";
    private const string Emeraude = "#0E8F6A";

    public FacturePdfService()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public string Generer(FactureDto f, string dossier)
    {
        Directory.CreateDirectory(dossier);
        var chemin = Path.Combine(dossier, $"Facture_{f.Numero}.pdf");

        Document.Create(doc => doc.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(30);
            page.DefaultTextStyle(t => t.FontSize(11));

            page.Header().Column(col =>
            {
                col.Item().Text("NetPress").FontSize(24).Bold().FontColor(BleuMarine);
                col.Item().Text("Clean · Care · Style").FontColor(Emeraude);
                col.Item().PaddingTop(10).Text($"FACTURE N° {f.Numero}").FontSize(16).Bold();
            });

            page.Content().PaddingVertical(15).Column(col =>
            {
                col.Spacing(6);
                col.Item().Text($"Client : {f.NomClient}");
                col.Item().Text($"Commande : {f.NumeroCommande}");
                col.Item().Text($"Date : {f.DateEmission:dd/MM/yyyy}");

                col.Item().PaddingTop(10).Table(t =>
                {
                    t.ColumnsDefinition(c =>
                    {
                        c.RelativeColumn(4);
                        c.RelativeColumn(1);
                        c.RelativeColumn(2);
                        c.RelativeColumn(2);
                    });

                    t.Header(h =>
                    {
                        h.Cell().Background(BleuMarine).Padding(4).Text("Article").FontColor(Colors.White).Bold();
                        h.Cell().Background(BleuMarine).Padding(4).Text("Qté").FontColor(Colors.White).Bold();
                        h.Cell().Background(BleuMarine).Padding(4).Text("Prix unit.").FontColor(Colors.White).Bold();
                        h.Cell().Background(BleuMarine).Padding(4).Text("Total").FontColor(Colors.White).Bold();
                    });

                    foreach (var l in f.Lignes)
                    {
                        t.Cell().BorderBottom(0.5f).Padding(4).Text(l.Designation);
                        t.Cell().BorderBottom(0.5f).Padding(4).Text(l.Quantite.ToString());
                        t.Cell().BorderBottom(0.5f).Padding(4).Text($"{l.PrixUnitaire:N0}");
                        t.Cell().BorderBottom(0.5f).Padding(4).Text($"{l.Total:N0}");
                    }
                });

                col.Item().PaddingTop(10).AlignRight().Column(r =>
                {
                    if (f.SupplementExpress > 0)
                        r.Item().Text($"Supplément express : {CalculFacture.Fcfa(f.SupplementExpress)}");
                    if (f.Remise > 0)
                        r.Item().Text($"Remise : -{CalculFacture.Fcfa(f.Remise)}");
                    r.Item().Text($"Total : {CalculFacture.Fcfa(f.MontantTotal)}").Bold();
                    r.Item().Text($"Payé : {CalculFacture.Fcfa(f.TotalPaye)}");
                    r.Item().Text($"Reste à payer : {CalculFacture.Fcfa(f.ResteAPayer)}")
                        .Bold().FontColor(f.ResteAPayer > 0 ? "#B42318" : Emeraude);
                });
            });

            page.Footer().AlignCenter().Text("NetPress · Merci de votre confiance").FontSize(9);
        })).GeneratePdf(chemin);

        return chemin;
    }
}