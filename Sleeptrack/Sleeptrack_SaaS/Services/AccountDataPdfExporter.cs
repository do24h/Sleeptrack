using System.Globalization;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Sleeptrack_SaaS.Services;

public sealed record AccountDataPdfSheet(
    string Title,
    string[] Headers,
    List<string[]> Rows,
    string EmptyMessage = "No data recorded.");

public sealed record AccountDataPdfOverview(
    string Title,
    string Subtitle,
    string Description,
    string GeneratedLabel,
    string NightsLabel,
    string HabitsLabel,
    string ScoresLabel,
    string ContentsTitle,
    string PrivacyNote,
    string Footer,
    string PageLabel,
    string NightsValue,
    string HabitsValue,
    string ScoresValue,
    DateTime GeneratedAt);

/// <summary>Creates a portrait, paginated, branded PDF copy of a member's account data.</summary>
public static class AccountDataPdfExporter
{
    private static readonly string[] Fonts = ["Segoe UI", "Nirmala UI", "Yu Gothic UI", "Microsoft YaHei", "Lato"];
    private const string Ink = "#1d2825";
    private const string Muted = "#53615c";
    private const string Border = "#dce4e1";
    private const string Blue = "#3e5ce1";
    private const string Light = "#f4f7f5";

    public static byte[] Generate(AccountDataPdfOverview overview, IReadOnlyList<AccountDataPdfSheet> sheets)
    {
        var culture = CultureInfo.CurrentCulture;
        return Document.Create(document => document.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(36);
            page.DefaultTextStyle(style => style.FontSize(9).FontFamily(Fonts).FontColor(Ink));

            page.Header().Column(header =>
            {
                header.Item().Text("Sleeptrack").FontSize(20).Bold().FontColor(Blue);
                header.Item().PaddingTop(2).Text(overview.Title).FontSize(13).SemiBold();
                header.Item().PaddingTop(2).Text(overview.GeneratedLabel + " " + overview.GeneratedAt.ToString("d", culture))
                    .FontSize(9).FontColor(Muted);
                header.Item().PaddingTop(10).LineHorizontal(1).LineColor(Border);
            });

            page.Content().PaddingVertical(14).Column(content =>
            {
                content.Spacing(14);
                content.Item().Text(overview.Subtitle).FontSize(17).Bold();
                content.Item().Text(overview.Description).FontSize(9.5f).LineHeight(1.35f).FontColor(Muted);

                content.Item().Row(row =>
                {
                    row.Spacing(10);
                    Metric(row, overview.NightsLabel, overview.NightsValue, Blue);
                    Metric(row, overview.HabitsLabel, overview.HabitsValue, "#b8457f");
                    Metric(row, overview.ScoresLabel, overview.ScoresValue, "#1d93a8");
                });

                content.Item().Background("#eef7fa").Padding(10).Column(included =>
                {
                    included.Spacing(5);
                    included.Item().Text(overview.ContentsTitle).FontSize(11).SemiBold();
                    foreach (var sheet in sheets)
                        included.Item().Text("• " + sheet.Title).FontSize(9).FontColor(Muted);
                });

                foreach (var sheet in sheets)
                {
                    content.Item().PaddingTop(4).Text(sheet.Title).FontSize(13).SemiBold();
                    content.Item().ExtendHorizontal().LineHorizontal(1).LineColor(Border);

                    if (sheet.Rows.Count == 0)
                    {
                        content.Item().Background(Light).Padding(10)
                            .Text(sheet.EmptyMessage).FontColor(Muted).Italic();
                        continue;
                    }

                    foreach (var dataRow in sheet.Rows)
                    {
                        if (sheet.Headers.Length == 2)
                        {
                            // Profile rows are already label/value pairs.
                            var label = ValueAt(dataRow, 0);
                            var value = ValueAt(dataRow, 1);
                            content.Item().Background(Light).Padding(8).Row(row =>
                            {
                                row.ConstantItem(150).Text(label).FontSize(8).FontColor(Muted);
                                row.RelativeItem().Text(string.IsNullOrWhiteSpace(value) ? "—" : value).FontSize(9).SemiBold();
                            });
                        }
                        else
                        {
                            // Each dated record is a compact portrait card. Field/value pairs
                            // flow in two columns, so long datasets never need a landscape page.
                            var titleIndex = Array.FindIndex(sheet.Headers, header =>
                                header.Contains("date", StringComparison.OrdinalIgnoreCase)
                                || header.Contains("fecha", StringComparison.OrdinalIgnoreCase)
                                || header.Contains("créé", StringComparison.OrdinalIgnoreCase)
                                || header.Contains("created", StringComparison.OrdinalIgnoreCase));
                            if (titleIndex < 0 && dataRow.Length > 0) titleIndex = 0;
                            var title = titleIndex >= 0 && titleIndex < dataRow.Length
                                ? sheet.Headers[titleIndex] + " · " + dataRow[titleIndex]
                                : sheet.Title;
                            content.Item().Background(Light).Padding(10).Column(card =>
                            {
                                card.Spacing(7);
                                card.Item().Text(title).FontSize(9.5f).SemiBold().FontColor(Blue);
                                var fieldCount = Math.Min(sheet.Headers.Length, dataRow.Length);
                                var fieldIndices = Enumerable.Range(0, fieldCount).Where(i => i != titleIndex).ToArray();
                                for (var i = 0; i < fieldIndices.Length; i += 2)
                                {
                                    var firstIndex = fieldIndices[i];
                                    var firstLabel = sheet.Headers[firstIndex];
                                    var firstValue = string.IsNullOrWhiteSpace(dataRow[firstIndex]) ? "—" : dataRow[firstIndex];
                                    var hasSecond = i + 1 < fieldIndices.Length;
                                    var secondIndex = hasSecond ? fieldIndices[i + 1] : 0;
                                    var secondLabel = hasSecond ? sheet.Headers[secondIndex] : string.Empty;
                                    var secondValue = hasSecond && !string.IsNullOrWhiteSpace(dataRow[secondIndex]) ? dataRow[secondIndex] : "—";
                                    card.Item().Row(fields =>
                                    {
                                        fields.Spacing(10);
                                        Field(fields, firstLabel, firstValue);
                                        if (hasSecond) Field(fields, secondLabel, secondValue);
                                    });
                                }
                            });
                        }
                    }
                }

                content.Item().PaddingTop(4).Text(overview.PrivacyNote)
                    .FontSize(8).Italic().LineHeight(1.3f).FontColor(Muted);
            });

            page.Footer().Row(footer =>
            {
                footer.RelativeItem().Text(overview.Footer).FontSize(8).FontColor(Muted);
                footer.AutoItem().Text(text =>
                {
                    text.DefaultTextStyle(style => style.FontSize(8).FontColor(Muted));
                    text.Span(overview.PageLabel + " ");
                    text.CurrentPageNumber();
                    text.Span(" / ");
                    text.TotalPages();
                });
            });
        })).GeneratePdf();
    }

    private static string ValueAt(string[] values, int index) =>
        index < values.Length ? values[index] : string.Empty;

    private static void Metric(RowDescriptor row, string title, string value, string color) =>
        row.RelativeItem().Background(Light).Padding(9).Column(card =>
        {
            card.Item().Text(title).FontSize(8).FontColor(Muted);
            card.Item().PaddingTop(3).Text(value).FontSize(15).Bold().FontColor(color);
        });

    private static void Field(RowDescriptor row, string label, string value) =>
        row.RelativeItem().Column(field =>
        {
            field.Item().Text(label).FontSize(7.5f).FontColor(Muted);
            field.Item().PaddingTop(1).Text(value).FontSize(8.5f);
        });
}
