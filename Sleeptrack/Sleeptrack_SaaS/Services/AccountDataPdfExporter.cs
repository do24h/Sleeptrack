using System.Globalization;
using System.Text;

namespace Sleeptrack_SaaS.Services;

public sealed record AccountDataPdfSheet(string Title, string[] Headers, List<string[]> Rows);

public sealed record AccountDataPdfOverview(
    string Title,
    string Subtitle,
    string Description,
    string GeneratedLabel,
    string NightsLabel,
    string AverageScoreLabel,
    string HabitsLabel,
    string ReportsLabel,
    string ContentsTitle,
    string PrivacyNote,
    string Footer,
    string PageLabel,
    string NightsValue,
    string AverageScoreValue,
    string HabitsValue,
    string ReportsValue,
    DateTime GeneratedAt);

/// <summary>Creates a compact, paginated, branded PDF data export without a third-party PDF dependency.</summary>
public static class AccountDataPdfExporter
{
    private const double PageWidth = 842;
    private const double PageHeight = 595;
    private const double Left = 44;
    private const double Right = 44;
    private const double Bottom = 48;
    private const double ContentWidth = PageWidth - Left - Right;
    private static readonly Encoding WinAnsi = CreateWinAnsiEncoding();

    public static byte[] Generate(AccountDataPdfOverview overview, IReadOnlyList<AccountDataPdfSheet> sheets)
    {
        var pdf = new Composer();
        pdf.DrawCover(overview, sheets);
        foreach (var sheet in sheets) pdf.DrawSection(sheet);
        return pdf.ToPdf(overview);
    }

    private static Encoding CreateWinAnsiEncoding()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        return Encoding.GetEncoding(1252, EncoderFallback.ReplacementFallback, DecoderFallback.ReplacementFallback);
    }

    private sealed class Composer
    {
        private readonly List<List<string>> _pages = [];
        private List<string> _commands = [];
        private double _y;

        public void DrawCover(AccountDataPdfOverview overview, IReadOnlyList<AccountDataPdfSheet> sheets)
        {
            NewPage();
            Text(Left, 480, overview.Title, 25, bold: true, Color(24, 36, 34));
            Text(Left, 455, overview.Subtitle, 11, bold: false, Color(91, 112, 108));
            Text(Left, 428, overview.Description, 9.5, bold: false, Color(91, 112, 108));
            Text(Left, 407, overview.GeneratedLabel + " " + overview.GeneratedAt.ToString("yyyy-MM-dd HH:mm", CultureInfo.CurrentCulture), 8.5, bold: false, Color(91, 112, 108));

            var metricY = 326d;
            const double gap = 12;
            var cardWidth = (ContentWidth - gap * 3) / 4;
            var metrics = new[]
            {
                (overview.NightsLabel, overview.NightsValue, Color(64, 92, 222)),
                (overview.AverageScoreLabel, overview.AverageScoreValue, Color(24, 177, 198)),
                (overview.HabitsLabel, overview.HabitsValue, Color(201, 73, 144)),
                (overview.ReportsLabel, overview.ReportsValue, Color(165, 111, 191))
            };
            for (var i = 0; i < metrics.Length; i++)
            {
                var x = Left + i * (cardWidth + gap);
                Rect(x, metricY, cardWidth, 68, Color(241, 245, 243));
                Rect(x, metricY, 4, 68, metrics[i].Item3);
                Text(x + 14, metricY + 46, metrics[i].Item1, 8.2, bold: false, Color(91, 112, 108));
                Text(x + 14, metricY + 19, metrics[i].Item2, 17, bold: true, Color(24, 36, 34));
            }

            Text(Left, 287, overview.ContentsTitle, 13, bold: true, Color(24, 36, 34));
            var listY = 263d;
            for (var index = 0; index < sheets.Count; index++)
            {
                var sheet = sheets[index];
                var col = index % 2 == 0 ? 0 : 1;
                var row = index / 2;
                var x = Left + col * 370;
                var y = listY - row * 22;
                Rect(x, y - 3, 5, 5, Color(24, 177, 198));
                Text(x + 13, y, sheet.Title, 9.5, bold: false, Color(55, 72, 68));
            }
            Text(Left, 75, overview.PrivacyNote, 8, bold: false, Color(91, 112, 108));
            _y = 58;
        }

        public void DrawSection(AccountDataPdfSheet sheet)
        {
            StartSection(sheet.Title);
            var widths = GetColumnWidths(sheet);
            var fontSize = sheet.Headers.Length >= 8 ? 6.9 : sheet.Headers.Length >= 6 ? 7.5 : 8.4;
            DrawTableHeader(sheet.Headers, widths, fontSize);

            foreach (var row in sheet.Rows)
            {
                var cells = Enumerable.Range(0, sheet.Headers.Length)
                    .Select(i => Wrap(i < row.Length ? row[i] : string.Empty, widths[i] - 14, fontSize))
                    .ToList();
                var maxLines = Math.Max(1, cells.Max(lines => lines.Count));
                var offset = 0;
                while (offset < maxLines)
                {
                    var availableLines = (int)Math.Floor((_y - Bottom - 10) / (fontSize + 2.4));
                    if (availableLines < 1)
                    {
                        ContinueSection(sheet.Title);
                        DrawTableHeader(sheet.Headers, widths, fontSize);
                        continue;
                    }

                    var lineCount = Math.Min(maxLines - offset, availableLines);
                    var rowHeight = lineCount * (fontSize + 2.4) + 9;
                    var background = (_pages[^1].Count % 2 == 0) ? Color(247, 249, 248) : Color(255, 255, 255);
                    Rect(Left, _y - rowHeight, ContentWidth, rowHeight, background);
                    Line(Left, _y - rowHeight, PageWidth - Right, _y - rowHeight, Color(224, 232, 229), 0.5);

                    var x = Left + 7;
                    for (var column = 0; column < cells.Count; column++)
                    {
                        var lines = cells[column].Skip(offset).Take(lineCount).ToList();
                        if (offset > 0 && lines.Count == 0 && column == 0)
                            lines = ["(continued)"];
                        for (var line = 0; line < lines.Count; line++)
                            Text(x, _y - 8 - fontSize - line * (fontSize + 2.4), lines[line], fontSize, bold: false, Color(45, 59, 55));
                        x += widths[column];
                    }
                    _y -= rowHeight;
                    offset += lineCount;
                    if (offset < maxLines)
                    {
                        ContinueSection(sheet.Title);
                        DrawTableHeader(sheet.Headers, widths, fontSize);
                    }
                }
            }
            _y -= 18;
        }

        public byte[] ToPdf(AccountDataPdfOverview overview)
        {
            for (var i = 0; i < _pages.Count; i++)
            {
                var commands = _pages[i];
                commands.Add($"q {Color(220, 228, 225)} RG 0.6 w {Left} 34 m {PageWidth - Right} 34 l S Q");
                TextOn(commands, Left, 20, overview.Footer, 7.2, false, Color(99, 118, 112));
                TextOn(commands, PageWidth - Right - 75, 20, $"{overview.PageLabel} {i + 1} / {_pages.Count}", 7.2, false, Color(99, 118, 112));
            }
            return WritePdf(_pages);
        }

        private void StartSection(string title)
        {
            if (_y < 105) NewPage();
            Text(Left, _y - 5, title, 15, bold: true, Color(24, 36, 34));
            Rect(Left, _y - 14, 34, 3, Color(24, 177, 198));
            _y -= 32;
        }

        private void ContinueSection(string title)
        {
            NewPage();
            Text(Left, _y - 4, title + " (continued)", 12, bold: true, Color(24, 36, 34));
            _y -= 25;
        }

        private void DrawTableHeader(string[] headers, double[] widths, double fontSize)
        {
            const double height = 27;
            if (_y - height < Bottom) NewPage();
            Rect(Left, _y - height, ContentWidth, height, Color(64, 92, 222));
            var x = Left + 7;
            for (var i = 0; i < headers.Length; i++)
            {
                var lines = Wrap(headers[i], widths[i] - 14, fontSize);
                Text(x, _y - 17, lines[0], fontSize, bold: true, Color(255, 255, 255));
                x += widths[i];
            }
            _y -= height;
        }

        private void NewPage()
        {
            _commands = [];
            _pages.Add(_commands);
            Rect(0, PageHeight - 60, PageWidth, 60, Color(24, 36, 34));
            Rect(0, PageHeight - 63, PageWidth, 3, Color(24, 177, 198));
            Text(Left, PageHeight - 37, "SLEEPTRACK", 16, bold: true, Color(255, 255, 255));
            Text(PageWidth - Right - 182, PageHeight - 36, "SUIVI DU SOMMEIL", 8, bold: true, Color(186, 204, 198));
            _y = PageHeight - 89;
        }

        private void Text(double x, double y, string value, double size, bool bold, string color) =>
            TextOn(_commands, x, y, value, size, bold, color);

        private static void TextOn(List<string> commands, double x, double y, string value, double size, bool bold, string color)
        {
            var bytes = WinAnsi.GetBytes(Normalize(value));
            var hex = Convert.ToHexString(bytes);
            commands.Add($"BT /{(bold ? "F2" : "F1")} {size.ToString("0.##", CultureInfo.InvariantCulture)} Tf {color} rg 1 0 0 1 {N(x)} {N(y)} Tm <{hex}> Tj ET");
        }

        private void Rect(double x, double y, double width, double height, string color) =>
            _commands.Add($"q {color} rg {N(x)} {N(y)} {N(width)} {N(height)} re f Q");

        private void Line(double x1, double y1, double x2, double y2, string color, double width) =>
            _commands.Add($"q {color} RG {N(width)} w {N(x1)} {N(y1)} m {N(x2)} {N(y2)} l S Q");

        private static double[] GetColumnWidths(AccountDataPdfSheet sheet)
        {
            var weights = sheet.Headers.Select(header =>
            {
                var value = header.ToLowerInvariant();
                if (value.Contains("note") || value.Contains("recommend") || value.Contains("objectif") || value.Contains("recommendation")) return 3.2;
                if (value.Contains("date") || value.Contains("created") || value.Contains("créé")) return 1.55;
                if (value.Contains("time") || value.Contains("heure") || value.Contains("coucher") || value.Contains("lever")) return 1.25;
                if (value.Contains("minutes") || value.Contains("minutos")) return 1.6;
                if (value.Contains("score") || value.Contains("puntuación")) return 1.1;
                if (value.Contains("email") || value.Contains("courriel")) return 2.3;
                return 1.25;
            }).ToArray();
            var total = weights.Sum();
            return weights.Select(weight => ContentWidth * weight / total).ToArray();
        }

        private static List<string> Wrap(string value, double width, double size)
        {
            var maxCharacters = Math.Max(5, (int)(width / (size * 0.52)));
            var result = new List<string>();
            foreach (var paragraph in Normalize(value).Split('\n'))
            {
                var words = paragraph.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                var line = new StringBuilder();
                foreach (var word in words)
                {
                    var remaining = word;
                    while (remaining.Length > maxCharacters)
                    {
                        var take = maxCharacters - line.Length - (line.Length == 0 ? 0 : 1);
                        if (take > 2)
                        {
                            if (line.Length > 0) line.Append(' ');
                            line.Append(remaining[..take]);
                            remaining = remaining[take..];
                        }
                        result.Add(line.ToString());
                        line.Clear();
                    }
                    if (line.Length > 0 && line.Length + 1 + remaining.Length > maxCharacters)
                    {
                        result.Add(line.ToString());
                        line.Clear();
                    }
                    if (line.Length > 0) line.Append(' ');
                    line.Append(remaining);
                }
                if (line.Length > 0 || result.Count == 0) result.Add(line.ToString());
            }
            return result;
        }

        private static string Normalize(string value) => value
            .Replace('\r', ' ')
            .Replace('\n', ' ')
            .Replace('\u2011', '-')
            .Replace('\u2013', '-')
            .Replace('\u2014', '-')
            .Replace('\u2022', '-');

        private static string N(double value) => value.ToString("0.##", CultureInfo.InvariantCulture);
        private static string Color(byte red, byte green, byte blue) =>
            $"{(red / 255d).ToString("0.###", CultureInfo.InvariantCulture)} {(green / 255d).ToString("0.###", CultureInfo.InvariantCulture)} {(blue / 255d).ToString("0.###", CultureInfo.InvariantCulture)}";
    }

    private static byte[] WritePdf(IReadOnlyList<List<string>> pages)
    {
        var objects = new List<byte[]>();
        objects.Add([]); // Catalog
        objects.Add([]); // Pages
        objects.Add(Ascii("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>"));
        objects.Add(Ascii("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold /Encoding /WinAnsiEncoding >>"));
        var pageObjectIds = new List<int>();
        var contentObjectIds = new List<int>();
        foreach (var commands in pages)
        {
            var contentId = objects.Count + 1;
            contentObjectIds.Add(contentId);
            var content = Ascii(string.Join("\n", commands) + "\n");
            objects.Add(StreamObject(content));
            var pageId = objects.Count + 1;
            pageObjectIds.Add(pageId);
            objects.Add(Ascii($"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {PageWidth.ToString(CultureInfo.InvariantCulture)} {PageHeight.ToString(CultureInfo.InvariantCulture)}] /Resources << /Font << /F1 3 0 R /F2 4 0 R >> >> /Contents {contentId} 0 R >>"));
        }
        objects[0] = Ascii("<< /Type /Catalog /Pages 2 0 R >>");
        objects[1] = Ascii($"<< /Type /Pages /Kids [{string.Join(' ', pageObjectIds.Select(id => $"{id} 0 R"))}] /Count {pageObjectIds.Count} >>");

        using var output = new MemoryStream();
        Write(output, Ascii("%PDF-1.4\n%Sleeptrack\n"));
        var offsets = new List<long> { 0 };
        for (var i = 0; i < objects.Count; i++)
        {
            offsets.Add(output.Position);
            Write(output, Ascii($"{i + 1} 0 obj\n"));
            Write(output, objects[i]);
            Write(output, Ascii("\nendobj\n"));
        }
        var xrefOffset = output.Position;
        Write(output, Ascii($"xref\n0 {objects.Count + 1}\n0000000000 65535 f \n"));
        for (var i = 1; i < offsets.Count; i++) Write(output, Ascii($"{offsets[i]:0000000000} 00000 n \n"));
        Write(output, Ascii($"trailer\n<< /Size {objects.Count + 1} /Root 1 0 R >>\nstartxref\n{xrefOffset}\n%%EOF"));
        return output.ToArray();
    }

    private static byte[] StreamObject(byte[] content)
    {
        using var stream = new MemoryStream();
        Write(stream, Ascii($"<< /Length {content.Length} >>\nstream\n"));
        Write(stream, content);
        Write(stream, Ascii("endstream"));
        return stream.ToArray();
    }

    private static byte[] Ascii(string value) => Encoding.ASCII.GetBytes(value);
    private static void Write(Stream target, byte[] bytes) => target.Write(bytes, 0, bytes.Length);
}
