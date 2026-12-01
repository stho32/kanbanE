using System.Text;
using System.Text.RegularExpressions;

namespace KanbanE.Tools.Lizenzen;

internal static class Lizenzsatz
{
    public static string Setze(string eigenlizenz, string schriftlizenz, string[] schriftfamilien,
        string[] uebernommeneDateien, Paketangaben[] pakete, Laufzeitangaben[] laufzeit)
    {
        var hinweise = new StringBuilder("# Lizenzhinweise\n\nErzeugt mit `KanbanE.Tools lizenzen`. Nicht von Hand ändern.\n\n");
        hinweise.Append("kanbanE steht unter der MIT-Lizenz.\n\n");
        FuegeVolltextAn(hinweise, eigenlizenz);
        SetzeSchriften(hinweise, schriftlizenz, schriftfamilien);
        var dateinamen = string.Join(", ", uebernommeneDateien.Select(datei => $"`{datei}`"));
        hinweise.Append($"## Übernommene Gestaltung\n\n{dateinamen} und die Schriften der Oberfläche stammen aus kanbanD.\n")
            .Append("Die Gestaltung steht unter der MIT-Lizenz (Stefan Hoffmann), die Schriften unter der oben genannten Schriftlizenz.\n\n");

        var lizenztexte = new Lizenzsammlung();
        hinweise.Append("## NuGet-Pakete\n\n");
        foreach (var paket in pakete)
        {
            SetzePaket(hinweise, lizenztexte, paket);
        }

        hinweise.Append("## Lizenztexte\n\n");
        lizenztexte.FuegeVolltexteAn(hinweise);
        SetzeLaufzeit(hinweise, lizenztexte, laufzeit);
        return hinweise.ToString();
    }

    private static void SetzeSchriften(StringBuilder hinweise, string schriftlizenz, string[] familien)
    {
        var urheber = Regex.Match(schriftlizenz, @"\ACopyright \d{4} (?<urheber>.+?) All rights reserved\.");
        if (!urheber.Success)
        {
            throw new InvalidDataException("Urheberzeile in fonts/LICENSE-OFL.txt fehlt.");
        }

        hinweise.Append("## Schriften\n\n");
        foreach (var familie in familien)
        {
            hinweise.Append($"- {familie} ({urheber.Groups["urheber"].Value}), SIL Open Font License 1.1\n");
        }

        hinweise.Append('\n');
        FuegeVolltextAn(hinweise, schriftlizenz);
    }

    private static void SetzePaket(StringBuilder hinweise, Lizenzsammlung lizenztexte, Paketangaben paket)
    {
        hinweise.Append($"### {paket.Paket}\nLizenz: {paket.Lizenz.Titel}\n");
        var hatUrheber = !string.IsNullOrWhiteSpace(paket.Urheber);
        if (hatUrheber)
        {
            hinweise.Append($"Urheber: {paket.Urheber}\n");
        }

        var istSni = paket.Paket.Name.Equals("Microsoft.Data.SqlClient.SNI.runtime", StringComparison.OrdinalIgnoreCase);
        if (istSni)
        {
            hinweise.Append("Dieses NuGet-Paket steht nicht unter der MIT-Lizenz, sondern unter den folgenden Bedingungen; Ziffer 3 regelt die Weitergabe.\n");
        }

        var titel = lizenztexte.Merke(paket.Lizenz);
        hinweise.Append($"Volltext: {titel}\n");
        SetzeHinweisverweise(hinweise, lizenztexte, paket.Hinweise);
        hinweise.Append('\n');
    }

    private static void SetzeLaufzeit(StringBuilder hinweise, Lizenzsammlung lizenztexte, Laufzeitangaben[] laufzeit)
    {
        hinweise.Append("## Laufzeit\n\n");
        foreach (var paket in laufzeit)
        {
            hinweise.Append($"### {paket.Paket}\n");
            SetzeHinweisverweise(hinweise, lizenztexte, paket.Hinweise);
            hinweise.Append('\n');
        }

        lizenztexte.FuegeVolltexteAn(hinweise);
    }

    private static void SetzeHinweisverweise(StringBuilder hinweise, Lizenzsammlung lizenztexte, Lizenzdokument[] dokumente)
    {
        foreach (var dokument in dokumente)
        {
            var titel = lizenztexte.Merke(dokument);
            hinweise.Append($"- {dokument.Titel}");
            if (titel != dokument.Titel)
            {
                hinweise.Append($" (Volltext: {titel})");
            }

            hinweise.Append('\n');
        }
    }

    private static void FuegeVolltextAn(StringBuilder hinweise, string text)
    {
        var volltext = text.ReplaceLineEndings("\n");
        hinweise.Append(volltext);
        if (!volltext.EndsWith('\n'))
        {
            hinweise.Append('\n');
        }

        hinweise.Append('\n');
    }

    private sealed class Lizenzsammlung
    {
        private readonly Dictionary<string, string> _titelNachText = new(StringComparer.Ordinal);
        private readonly List<Lizenzdokument> _neueVolltexte = [];

        public string Merke(Lizenzdokument dokument)
        {
            var text = dokument.Text.ReplaceLineEndings("\n");
            var istBekannt = _titelNachText.TryGetValue(text, out var titel);
            if (istBekannt)
            {
                return titel!;
            }

            _titelNachText.Add(text, dokument.Titel);
            _neueVolltexte.Add(new Lizenzdokument(dokument.Titel, text));
            return dokument.Titel;
        }

        public void FuegeVolltexteAn(StringBuilder hinweise)
        {
            foreach (var dokument in _neueVolltexte)
            {
                hinweise.Append($"### {dokument.Titel}\n\n");
                FuegeVolltextAn(hinweise, dokument.Text);
            }

            _neueVolltexte.Clear();
        }
    }
}
