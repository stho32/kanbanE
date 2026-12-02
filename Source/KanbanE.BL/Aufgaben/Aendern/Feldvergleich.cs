namespace KanbanE.BL.Aufgaben.Aendern;

// Was sich gegenüber dem gesperrten Stand wirklich ändert: Titel und Labels nach Zeichen und Reihenfolge (F7), Klasse nach Identität.
internal static class Feldvergleich
{
    public static Feldaenderungen Vergleiche(GesperrterAufgabenstand gespeichert, Labelliste gespeicherteLabels, GepruefteAenderung aenderung,
        Klassenziel? klasse) =>
        new(Titelwechsel(gespeichert, aenderung.Titel), Klassenwechsel(gespeichert, klasse), Labelwechsel(gespeicherteLabels, aenderung.Labels),
            Faelligkeitswechsel(gespeichert, aenderung.Faellig), Beschreibungswechsel(gespeichert, aenderung.Beschreibung));

    private static Feldwechsel<string>? Titelwechsel(GesperrterAufgabenstand gespeichert, string? titel)
    {
        var titelWechselt = titel is not null && !string.Equals(titel, gespeichert.Titel, StringComparison.Ordinal);
        if (!titelWechselt)
        {
            return null;
        }

        return new Feldwechsel<string>(gespeichert.Titel, titel!);
    }

    private static Feldwechsel<int?>? Klassenwechsel(GesperrterAufgabenstand gespeichert, Klassenziel? klasse)
    {
        var klasseWechselt = klasse is not null && klasse.KlasseId != gespeichert.KlasseId;
        if (!klasseWechselt)
        {
            return null;
        }

        return new Feldwechsel<int?>(gespeichert.KlasseId, klasse!.KlasseId);
    }

    private static Feldwechsel<Labelliste>? Labelwechsel(Labelliste gespeichert, Labelliste? labels)
    {
        var labelsWechseln = labels is not null && !SindGleich(gespeichert, labels);
        if (!labelsWechseln)
        {
            return null;
        }

        return new Feldwechsel<Labelliste>(gespeichert, labels!);
    }

    private static Feldwechsel<DateOnly?>? Faelligkeitswechsel(GesperrterAufgabenstand gespeichert, Faelligkeitsangabe? faellig)
    {
        var faelligWechselt = faellig is not null && faellig.Tag != gespeichert.Faellig;
        if (!faelligWechselt)
        {
            return null;
        }

        return new Feldwechsel<DateOnly?>(gespeichert.Faellig, faellig!.Tag);
    }

    private static Aufgabenbeschreibung? Beschreibungswechsel(GesperrterAufgabenstand gespeichert, Aufgabenbeschreibung? beschreibung)
    {
        var beschreibungWechselt = beschreibung is not null && !string.Equals(beschreibung.Text, gespeichert.Text, StringComparison.Ordinal);
        if (!beschreibungWechselt)
        {
            return null;
        }

        return beschreibung;
    }

    private static bool SindGleich(Labelliste gespeichert, Labelliste neu)
    {
        if (gespeichert.Labelanzahl != neu.Labelanzahl)
        {
            return false;
        }

        for (var index = 0; index < neu.Labelanzahl; index++)
        {
            var istGleich = string.Equals(gespeichert[index].Text, neu[index].Text, StringComparison.Ordinal);
            if (!istGleich)
            {
                return false;
            }
        }

        return true;
    }
}
