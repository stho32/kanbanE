namespace KanbanE.BL.Dateisystem;

internal static class Verweispfad
{
    internal static string LoeseAuf(string pfad)
    {
        var (wurzel, teile) = Zerlege(pfad);
        var ordner = wurzel;
        var offen = new LinkedList<string>(teile);
        var verbleibendeVerweise = 40;
        while (offen.First is { } naechsterTeil)
        {
            offen.RemoveFirst();
            var name = naechsterTeil.Value;
            if (name is "." or "..")
            {
                ordner = name == "." ? ordner : Path.GetDirectoryName(ordner) ?? ordner;
                continue;
            }

            var eintrag = Path.Combine(ordner, name);
            var ziel = new FileInfo(eintrag).LinkTarget;
            if (ziel is null)
            {
                ordner = eintrag;
                continue;
            }

            if (verbleibendeVerweise-- == 0)
            {
                throw new UngueltigeVerweiskette();
            }

            var (zielwurzel, zielteile) = Zerlege(ziel);
            if (zielwurzel.Length > 0)
            {
                ordner = zielwurzel;
            }
            foreach (var teil in zielteile.Reverse())
            {
                offen.AddFirst(teil);
            }
        }
        return ordner;
    }

    private static (string Wurzel, string[] Teile) Zerlege(string pfad)
    {
        var wurzel = Path.GetPathRoot(pfad) ?? "";
        var teile = pfad[wurzel.Length..].Split([Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar],
            StringSplitOptions.RemoveEmptyEntries);
        return (wurzel, teile);
    }
}

internal sealed class UngueltigeVerweiskette : IOException;
