namespace KanbanE.BL.Aufgaben.Aendern;

internal static class Aenderungsmessung
{
    public static Aenderungsmass Miss(Feldaenderungen aenderungen)
    {
        var felder = new List<string>();
        int? titellaenge = null;
        if (aenderungen.Titel is { } titel)
        {
            felder.Add("titel");
            titellaenge = Codepunkte(titel.Neu);
        }

        int? klasseId = null;
        if (aenderungen.Klasse is { } klasse)
        {
            felder.Add("klasse");
            klasseId = klasse.Neu;
        }

        int? labelanzahl = null;
        int? labelcodepunkte = null;
        if (aenderungen.Labels is { } labels)
        {
            felder.Add("labels");
            labelanzahl = labels.Neu.Labelanzahl;
            labelcodepunkte = LabelCodepunkte(labels.Neu);
        }

        if (aenderungen.Faellig is not null)
        {
            felder.Add("faellig");
        }

        int? beschreibungslaenge = null;
        if (aenderungen.Beschreibung is { } beschreibung)
        {
            felder.Add("beschreibung");
            beschreibungslaenge = beschreibung.Laenge;
        }

        return new Aenderungsmass(string.Join(',', felder), beschreibungslaenge, titellaenge, labelanzahl, labelcodepunkte, klasseId);
    }

    private static int LabelCodepunkte(Labelliste labels)
    {
        var summe = 0;
        foreach (var label in labels)
        {
            summe += Codepunkte(label.Text);
        }

        return summe;
    }

    private static int Codepunkte(string text) => text.EnumerateRunes().Count();
}
