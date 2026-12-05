using System.Globalization;
using Microsoft.Extensions.Localization;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using Sleeptrack_SaaS.Models;
using Sleeptrack_SaaS.Models.ViewModels;

namespace Sleeptrack_SaaS.Services;

public interface IReportPdfService
{
    /// <summary>Rend le rapport en PDF. Rien n'est écrit sur disque.</summary>
    byte[] Render(ReportDetailsViewModel model);

    /// <summary>Nom de fichier proposé au téléchargement et en pièce jointe.</summary>
    string FileName(ReportDetailsViewModel model);
}

/// <summary>
/// US-39 — génération du PDF d'un rapport avec QuestPDF.
///
/// Le PDF est produit à la demande et n'est jamais stocké : la colonne Report.PdfPath
/// reste donc vide. C'est volontaire. Un fichier sur disque demanderait un dossier
/// inscriptible, une purge, et une invalidation si le rapport change ; ici le contenu
/// vient toujours de ScoresJson, qui est la source de vérité. Le coût est négligeable
/// (quelques dizaines de millisecondes) et il n'y a rien à nettoyer.
/// </summary>
public sealed class ReportPdfService(IStringLocalizer<SharedResource> localizer) : IReportPdfService
{
    // Chaîne de replis : QuestPDF essaie les polices dans l'ordre, caractère par
    // caractère, et passe à la suivante quand la précédente ne sait pas dessiner un
    // glyphe. Les quatre premières sont livrées avec Windows et couvrent à elles
    // seules les neuf langues de l'application ; Lato est embarquée dans QuestPDF et
    // sert de filet, elle est donc toujours disponible.
    //
    //   Segoe UI          latin, arabe, ourdou
    //   Nirmala UI        devanagari (hindi)
    //   Yu Gothic UI      japonais
    //   Microsoft YaHei   chinois simplifié
    private static readonly string[] Polices =
        ["Segoe UI", "Nirmala UI", "Yu Gothic UI", "Microsoft YaHei", "Lato"];

    public string FileName(ReportDetailsViewModel model) =>
        $"sleeptrack-rapport-{model.Report.Id}.pdf";

    public byte[] Render(ReportDetailsViewModel model)
    {
        var data = model.Data;
        var culture = CultureInfo.CurrentCulture;

        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(36);
                page.DefaultTextStyle(style => style.FontSize(10).FontFamily(Polices).FontColor("#1d2825"));

                // Pour l'arabe et l'ourdou, QuestPDF sait inverser le sens de la mise en
                // page. Décommenter la ligne suivante après avoir vérifié le rendu :
                // if (CultureInfo.CurrentUICulture.TextInfo.IsRightToLeft) page.ContentFromRightToLeft();

                page.Header().Column(entete =>
                {
                    entete.Item().Text("Sleeptrack").FontSize(20).Bold().FontColor("#3e5ce1");
                    entete.Item().PaddingTop(2).Text(localizer["Reports.DetailsTitle", model.RangeLabel].Value)
                        .FontSize(13).SemiBold();
                    entete.Item().PaddingTop(2).Text(localizer["Reports.SentTo", model.Email].Value)
                        .FontSize(9).FontColor("#53615c");
                    entete.Item().PaddingTop(10).LineHorizontal(1).LineColor("#dce4e1");
                });

                page.Content().PaddingVertical(14).Column(corps =>
                {
                    corps.Spacing(14);

                    // --- Les quatre moyennes ---
                    corps.Item().Row(ligne =>
                    {
                        ligne.Spacing(10);
                        Tuile(ligne, localizer["Reports.Average"].Value, Score(data.AvgTotal, culture), "#3e5ce1");
                        Tuile(ligne, localizer["Dashboard.Duration"].Value, Score(data.AvgDuration, culture), "#7b53c1");
                        Tuile(ligne, localizer["Nights.ShortQuality"].Value, Score(data.AvgQuality, culture), "#1d93a8");
                        Tuile(ligne, localizer["Dashboard.Regularity"].Value, Score(data.AvgRoutine, culture), "#b8457f");
                    });

                    // --- Meilleure et moins bonne nuit, nombre de nuits ---
                    corps.Item().Row(ligne =>
                    {
                        ligne.Spacing(10);
                        Tuile(ligne, localizer["Reports.PdfBest"].Value,
                            $"{data.BestTotal.ToString(culture)} · {data.BestDate.ToString("d", culture)}", "#2f7d4f");
                        Tuile(ligne, localizer["Reports.PdfWorst"].Value,
                            $"{data.WorstTotal.ToString(culture)} · {data.WorstDate.ToString("d", culture)}", "#9a4b2a");
                        Tuile(ligne, localizer["Reports.PdfNights"].Value,
                            data.DaysCount.ToString(culture), "#53615c");
                    });

                    // --- Résumé narratif (US-63), s'il existe ---
                    if (!string.IsNullOrWhiteSpace(model.AiSummary))
                    {
                        corps.Item().Background("#eef7fa").Padding(10)
                            .Text(model.AiSummary).FontSize(10).LineHeight(1.35f);
                    }

                    // --- Recommandations ---
                    if (model.Recommendations.Count > 0)
                    {
                        corps.Item().Text(localizer["Reports.Recommendations"].Value).FontSize(12).SemiBold();
                        foreach (var conseil in model.Recommendations)
                        {
                            // Les recommandations sont stockées sous forme de clés depuis
                            // l'US-53 : Advice() les traduit dans la langue courante.
                            corps.Item().PaddingLeft(10)
                                .Text("• " + DisplayHelpers.Advice(localizer, conseil))
                                .FontSize(10).LineHeight(1.35f);
                        }
                    }

                    // --- Détail nuit par nuit ---
                    if (data.Points.Count > 0)
                    {
                        corps.Item().PaddingTop(4).Text(localizer["Reports.TrendTitle"].Value)
                            .FontSize(12).SemiBold();

                        corps.Item().Table(table =>
                        {
                            table.ColumnsDefinition(colonnes =>
                            {
                                colonnes.RelativeColumn(3);
                                colonnes.RelativeColumn(2);
                                colonnes.RelativeColumn(2);
                                colonnes.RelativeColumn(2);
                                colonnes.RelativeColumn(2);
                            });

                            table.Header(entete =>
                            {
                                EnTete(entete, localizer["Nights.Date"].Value);
                                EnTete(entete, localizer["Dashboard.SleepScore"].Value);
                                EnTete(entete, localizer["Dashboard.Duration"].Value);
                                EnTete(entete, localizer["Nights.ShortQuality"].Value);
                                EnTete(entete, localizer["Dashboard.Regularity"].Value);
                            });

                            foreach (var point in data.Points)
                            {
                                Cellule(table, point.Date.ToString("d", culture));
                                Cellule(table, point.Total.ToString(culture));
                                Cellule(table, point.Duration.ToString(culture));
                                Cellule(table, point.Quality.ToString(culture));
                                Cellule(table, point.Routine.ToString(culture));
                            }
                        });
                    }

                    corps.Item().PaddingTop(6).Text(localizer["Reports.Disclaimer"].Value)
                        .FontSize(8).Italic().FontColor("#53615c");
                });

                page.Footer().AlignCenter().Text(texte =>
                {
                    texte.DefaultTextStyle(style => style.FontSize(8).FontColor("#53615c"));
                    // Cette clé attend DEUX paramètres : « Généré le {0} · {1} crédit
                    // utilisé ». En n'en passant qu'un, string.Format lève une exception.
                    texte.Span(localizer["Reports.GeneratedOn",
                        model.Report.CreatedAt.ToLocalTime().ToString("d", culture),
                        ReportService.Cost].Value);
                    texte.Span("   ·   ");
                    texte.CurrentPageNumber();
                    texte.Span(" / ");
                    texte.TotalPages();
                });
            });
        }).GeneratePdf();
    }

    private static string Score(double valeur, CultureInfo culture) =>
        valeur.ToString("0.#", culture);

    private static void Tuile(RowDescriptor ligne, string titre, string valeur, string couleur) =>
        ligne.RelativeItem().Background("#f4f7f5").Padding(8).Column(colonne =>
        {
            colonne.Item().Text(titre).FontSize(8).FontColor("#53615c");
            colonne.Item().PaddingTop(2).Text(valeur).FontSize(15).Bold().FontColor(couleur);
        });

    private static void EnTete(TableCellDescriptor entete, string texte) =>
        entete.Cell().Background("#eef2f0").Padding(5).Text(texte).FontSize(9).SemiBold();

    private static void Cellule(TableDescriptor table, string texte) =>
        table.Cell().BorderBottom(1).BorderColor("#e6ebe8").Padding(5).Text(texte).FontSize(9);
}
