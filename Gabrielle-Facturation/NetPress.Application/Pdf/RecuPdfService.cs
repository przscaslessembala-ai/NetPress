using NetPress.Application.Facturation;
using NetPress.Shared.Dtos;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace NetPress.Application.Pdf;

public class RecuPdfService
{
    public RecuPdfService()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    // Un reçu n'est jamais modifié : nom unique à chaque génération
    public string Generer(RecuDto r, string dossierRecus)
    {
        Directory.CreateDirectory(dossierRecus);
        var chemin = Path.Combine(dossierRecus, $"Recu_{r.NumeroRecu}_{Guid.NewGuid():N}.pdf");

        Document.Create(doc => doc.Page(page =>
        {
            page.Size(PageSizes.A5);
            page.Margin(25);

            page.Header().Column(col =>
            {
                col.Item().Text("NetPress").FontSize(22).Bold().FontColor("#0B1F4B");
                col.Item().Text($"REÇU N° {r.NumeroRecu}").FontSize(14).Bold();
            });

            page.Content().PaddingVertical(15).Column(col =>
            {
                col.Spacing(5);
                col.Item().Text($"Client : {r.NomClient}");
                col.Item().Text($"Commande : {r.NumeroCommande}");
                col.Item().Text($"Date : {r.DatePaiement:dd/MM/yyyy HH:mm}");
                col.Item().Text($"Moyen de paiement : {r.ModePaiement}");
                if (!string.IsNullOrWhiteSpace(r.Reference))
                    col.Item().Text($"Référence : {r.Reference}");
                col.Item().PaddingTop(8).Text($"Montant payé : {CalculFacture.Fcfa(r.MontantPaye)}").Bold().FontSize(13);
                col.Item().Text($"Reste à payer : {CalculFacture.Fcfa(r.ResteApres)}");
            });

            page.Footer().AlignCenter().Text("Clean · Care · Style").FontSize(9);
        })).GeneratePdf(chemin);

        return chemin;
    }
}