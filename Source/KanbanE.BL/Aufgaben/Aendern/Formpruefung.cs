namespace KanbanE.BL.Aufgaben.Aendern;

// Alles, was nicht von der Aufgabe abhängt, vor der Datenbank: dieselbe Antwort für sichtbare, unsichtbare und unbekannte Aufgaben (F1).
internal static class Formpruefung
{
    public static Formergebnis Pruefe(Aenderungsanfrage anfrage)
    {
        Aufgabenbeschreibung? beschreibung = null;
        if (anfrage.Beschreibung is string rohtext)
        {
            var pruefung = Aufgabenbeschreibungspruefung.Pruefe(rohtext);
            if (pruefung is Beschreibungsergebnis.BeschreibungUngueltig ungueltig)
            {
                return new Formergebnis.Formfehler(new Aenderungsergebnis.AenderungUngueltig(ungueltig.Grund));
            }

            beschreibung = ((Beschreibungsergebnis.BeschreibungGueltig)pruefung).Beschreibung;
        }

        string? titel = null;
        if (anfrage.Titel is string rohtitel)
        {
            titel = Titelregel.Pruefe(rohtitel);
            if (titel is null)
            {
                return Abgewiesen(Feldgrund.TitelUngueltig);
            }
        }

        Labelliste? labels = null;
        if (anfrage.Labels is { } rohlabels)
        {
            labels = Labelregel.Pruefe(rohlabels);
            if (labels is null)
            {
                return Abgewiesen(Feldgrund.LabelsUngueltig);
            }
        }

        var faelligIstUngueltig = anfrage.Faellig is { Wert: string rohtag } && Faelligkeitsregel.Pruefe(rohtag) is null;
        if (faelligIstUngueltig)
        {
            return Abgewiesen(Feldgrund.FaelligUngueltig);
        }

        return new Formergebnis.FormGeprueft(new GepruefteAenderung(beschreibung, titel, anfrage.Klasse, labels, FaelligkeitAus(anfrage.Faellig)));
    }

    private static Faelligkeitsangabe? FaelligkeitAus(Feldwert? faellig)
    {
        if (faellig is null)
        {
            return null;
        }

        if (faellig.Wert is not string roh)
        {
            return new Faelligkeitsangabe(null);
        }

        return new Faelligkeitsangabe(Faelligkeitsregel.Pruefe(roh));
    }

    private static Formergebnis.Formfehler Abgewiesen(Feldgrund grund) => new(new Aenderungsergebnis.FeldUngueltig(grund));
}

internal abstract record Formergebnis
{
    private Formergebnis() { }

    public sealed record FormGeprueft(GepruefteAenderung Aenderung) : Formergebnis;
    public sealed record Formfehler(Aenderungsergebnis Ergebnis) : Formergebnis;
}
