using KanbanE.BL.Aufgaben.Lesen;

namespace KanbanE.BL.Aufgaben.Teilaufgaben;

// Was an einer Teilaufgabe wirklich anders wird: derselbe Wert schreibt nichts (R00051 „eine Änderung ohne Wirkung“); Text und Haken
// vergleicht der Plan ordinal auf dem geprüften Text.
internal sealed record Aenderungsplan(string NeuerText, bool NeuErledigt, bool TextAendert, bool ErledigtAendert, bool VerschiebtSich)
{
    public bool IstLeer => !TextAendert && !ErledigtAendert && !VerschiebtSich;

    public static Aenderungsplan Plane(Teilaufgabenzeile zeile, Teilaufgabenaenderung aenderung, Zielstelle ziel)
    {
        var alt = zeile.Eintrag;
        var neuerText = aenderung.Text ?? alt.Text;
        var neuErledigt = aenderung.Erledigt ?? alt.Erledigt;
        var textAendert = !string.Equals(neuerText, alt.Text, StringComparison.Ordinal);
        var verschiebtSich = ziel.IstGenannt && ziel.Position != zeile.Position - 1 && ziel.Position != zeile.Position;
        return new Aenderungsplan(neuerText, neuErledigt, textAendert, neuErledigt != alt.Erledigt, verschiebtSich);
    }

    public IEnumerable<Teilaufgabenereignis> Ereignisse(Teilaufgabeneintrag alt, Zielstelle ziel)
    {
        if (ErledigtAendert)
        {
            var art = "teilaufgabe.geoeffnet";
            if (NeuErledigt)
            {
                art = "teilaufgabe.erledigt";
            }

            yield return new Teilaufgabenereignis(art, null, new { teilaufgabeId = alt.Id });
        }

        if (TextAendert)
        {
            yield return new Teilaufgabenereignis("teilaufgabe.text", new { teilaufgabeId = alt.Id, text = alt.Text },
                new { teilaufgabeId = alt.Id, text = NeuerText });
        }

        if (VerschiebtSich)
        {
            yield return new Teilaufgabenereignis("teilaufgabe.verschoben", null, new { teilaufgabeId = alt.Id, nach = ziel.Nach });
        }
    }
}

internal sealed record Teilaufgabenereignis(string Art, object? AlterWert, object? NeuerWert);
