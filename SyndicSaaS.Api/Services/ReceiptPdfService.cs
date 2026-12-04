using System.Globalization;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using SyndicSaaS.Api.Models;

namespace SyndicSaaS.Api.Services;

public interface IReceiptPdfService
{
    byte[] GenerateReceipt(Residence residence, Apartment apartment, Payment payment);
}

public class ReceiptPdfService : IReceiptPdfService
{
    private static readonly CultureInfo FrCulture = new("fr-FR");

    public byte[] GenerateReceipt(Residence residence, Apartment apartment, Payment payment)
    {
        var monthName = FrCulture.TextInfo.ToTitleCase(FrCulture.DateTimeFormat.GetMonthName(payment.Month));
        var residentName = string.IsNullOrWhiteSpace(apartment.Resident?.FullName)
            ? "Non renseigné"
            : apartment.Resident.FullName;

        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A5);
                page.Margin(28);
                page.PageColor(Colors.White);
                page.DefaultTextStyle(x => x.FontSize(10).FontColor(Colors.Grey.Darken3));

                page.Header().Column(col =>
                {
                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Column(left =>
                        {
                            left.Item().Text(residence.Name).FontSize(16).Bold().FontColor(Colors.Blue.Darken3);
                            if (!string.IsNullOrWhiteSpace(residence.Address))
                                left.Item().Text(residence.Address).FontSize(9).FontColor(Colors.Grey.Darken1);
                        });

                        row.ConstantItem(110).AlignRight().Column(right =>
                        {
                            right.Item().Text("REÇU DE PAIEMENT").FontSize(11).Bold().FontColor(Colors.Blue.Darken3);
                            right.Item().Text($"N° {payment.Year}-{payment.Id:D5}").FontSize(9).FontColor(Colors.Grey.Darken1);
                        });
                    });

                    col.Item().PaddingTop(10).LineHorizontal(1).LineColor(Colors.Blue.Darken2);
                });

                page.Content().PaddingVertical(16).Column(col =>
                {
                    col.Spacing(12);

                    col.Item().Background(Colors.Grey.Lighten4).Padding(12).Column(info =>
                    {
                        info.Spacing(6);
                        info.Item().Row(r =>
                        {
                            r.RelativeItem().Text("Appartement :").SemiBold();
                            r.RelativeItem().AlignRight().Text($"N° {apartment.Number} (Étage {apartment.Floor})");
                        });
                        info.Item().Row(r =>
                        {
                            r.RelativeItem().Text("Résident :").SemiBold();
                            r.RelativeItem().AlignRight().Text(residentName);
                        });
                        info.Item().Row(r =>
                        {
                            r.RelativeItem().Text("Période payée :").SemiBold();
                            r.RelativeItem().AlignRight().Text($"{monthName} {payment.Year}");
                        });
                        info.Item().Row(r =>
                        {
                            r.RelativeItem().Text("Mode de paiement :").SemiBold();
                            r.RelativeItem().AlignRight().Text(payment.Method);
                        });
                        info.Item().Row(r =>
                        {
                            r.RelativeItem().Text("Date de paiement :").SemiBold();
                            r.RelativeItem().AlignRight().Text(payment.PaymentDate.ToString("dd/MM/yyyy"));
                        });
                    });

                    col.Item().Border(1).BorderColor(Colors.Blue.Darken2).Background(Colors.Blue.Lighten5)
                        .Padding(12).Row(r =>
                        {
                            r.RelativeItem().Text("MONTANT PAYÉ").FontSize(12).Bold().FontColor(Colors.Blue.Darken3);
                            r.RelativeItem().AlignRight()
                                .Text($"{payment.Amount.ToString("N2", FrCulture)} DH")
                                .FontSize(14).Bold().FontColor(Colors.Blue.Darken3);
                        });
                });

                page.Footer().Column(col =>
                {
                    col.Item().LineHorizontal(0.5f).LineColor(Colors.Grey.Lighten1);
                    col.Item().PaddingTop(6).AlignCenter()
                        .Text("Reçu généré électroniquement — Valable sans signature.")
                        .FontSize(8).Italic().FontColor(Colors.Grey.Darken1);
                });
            });
        }).GeneratePdf();
    }
}

