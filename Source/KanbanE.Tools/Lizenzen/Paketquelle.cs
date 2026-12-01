using System.Xml.Linq;

namespace KanbanE.Tools.Lizenzen;

internal sealed class Paketquelle(string[] paketordner, string standardtexte)
{
    public Paketangaben LiesAngaben(NuGetPaket paket)
    {
        var ordner = FindePaketordner(paket);
        var spezifikationen = Directory.GetFiles(ordner, "*.nuspec");
        var hatSpezifikation = spezifikationen.Length == 1;
        if (!hatSpezifikation)
        {
            throw new InvalidDataException($"NuGet-Paket {paket}: genau eine .nuspec-Datei in [{ordner}] erwartet.");
        }

        var nuspec = spezifikationen[0];
        var wurzel = XElement.Load(nuspec);
        var namensraum = wurzel.Name.Namespace;
        var metadaten = wurzel.Element(namensraum + "metadata");
        var lizenz = metadaten?.Element(namensraum + "license");
        if (lizenz is null || string.IsNullOrWhiteSpace(lizenz.Value))
        {
            throw new InvalidDataException($"NuGet-Paket {paket}: Lizenzangabe in [{nuspec}] fehlt.");
        }

        var urheber = metadaten?.Element(namensraum + "copyright")?.Value.Trim();
        var haupttext = LiesHaupttext(paket, ordner, lizenz);
        var hinweise = LiesHinweise(paket, ordner, haupttext.Titel);
        return new Paketangaben(paket, urheber, haupttext, hinweise);
    }

    public Laufzeitangaben LiesLaufzeit(NuGetPaket paket)
    {
        var ordner = FindePaketordner(paket);
        var hinweise = LiesHinweise(paket, ordner, "");
        var hatDritthinweise = hinweise.Any(hinweis => hinweis.Titel.EndsWith("/THIRD-PARTY-NOTICES.TXT", StringComparison.OrdinalIgnoreCase));
        if (!hatDritthinweise)
        {
            throw new InvalidDataException($"Laufzeitpaket {paket}: THIRD-PARTY-NOTICES.TXT fehlt.");
        }

        return new Laufzeitangaben(paket, hinweise);
    }

    private string FindePaketordner(NuGetPaket paket)
    {
        var pfade = paketordner.Select(ordner => Path.Combine(ordner, paket.Name.ToLowerInvariant(), paket.Version.ToLowerInvariant()));
        var gefunden = pfade.FirstOrDefault(Directory.Exists);
        if (gefunden is null)
        {
            throw new InvalidDataException($"NuGet-Paket {paket} fehlt im NuGet-Zwischenspeicher.");
        }

        return gefunden;
    }

    private Lizenzdokument LiesHaupttext(NuGetPaket paket, string ordner, XElement lizenz)
    {
        var wert = lizenz.Value.Trim();
        var typ = (string?)lizenz.Attribute("type");
        return typ switch
        {
            "expression" => new Lizenzdokument(wert, LiesText(paket, Path.Combine(standardtexte, Lizenztext.Standarddatei(paket, wert)))),
            "file" => LiesLizenzdatei(paket, ordner, wert),
            _ => throw new InvalidDataException($"NuGet-Paket {paket}: unbekannte Lizenzangabe [{typ}: {wert}].")
        };
    }

    private static Lizenzdokument LiesLizenzdatei(NuGetPaket paket, string ordner, string datei)
    {
        var relativ = datei.Replace('\\', '/');
        var liegtImPaket = relativ.Split('/').All(IstPaketpfadsegment);
        if (!liegtImPaket)
        {
            throw new InvalidDataException($"NuGet-Paket {paket}: ungültiger Lizenzdateipfad [{datei}].");
        }

        var pfad = Path.Combine(ordner, relativ);
        return new Lizenzdokument($"{paket}/{relativ}", LiesText(paket, pfad));
    }

    private static bool IstPaketpfadsegment(string segment) => segment.Length > 0 && segment is not "." and not ".." && !segment.Contains(':');

    private static Lizenzdokument[] LiesHinweise(NuGetPaket paket, string ordner, string titelDerLizenzdatei)
    {
        var dateien = Directory.EnumerateFiles(ordner, "*", SearchOption.AllDirectories).Where(IstHinweisdatei);
        var namen = dateien.Select(datei => Path.GetRelativePath(ordner, datei).Replace('\\', '/')).Order(StringComparer.Ordinal);
        var dokumente = new List<Lizenzdokument>();
        foreach (var name in namen)
        {
            var titel = $"{paket}/{name}";
            if (!titel.Equals(titelDerLizenzdatei, StringComparison.OrdinalIgnoreCase))
            {
                dokumente.Add(new Lizenzdokument(titel, LiesText(paket, Path.Combine(ordner, name))));
            }
        }

        return dokumente.ToArray();
    }

    private static bool IstHinweisdatei(string datei)
    {
        var name = Path.GetFileName(datei);
        return name.StartsWith("LICENSE", StringComparison.OrdinalIgnoreCase)
            || name.StartsWith("NOTICE", StringComparison.OrdinalIgnoreCase)
            || name.Equals("THIRD-PARTY-NOTICES.TXT", StringComparison.OrdinalIgnoreCase);
    }

    private static string LiesText(NuGetPaket paket, string pfad)
    {
        var fehlt = !File.Exists(pfad);
        if (fehlt)
        {
            throw new InvalidDataException($"NuGet-Paket {paket}: Lizenztext [{pfad}] fehlt.");
        }

        var text = File.ReadAllText(pfad);
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new InvalidDataException($"NuGet-Paket {paket}: Lizenztext [{pfad}] ist leer.");
        }

        return text;
    }
}
