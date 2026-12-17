using KanbanE.BL.Reservierungen;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Text.Json.Serialization;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Klassenvorgabe;

namespace KanbanE.Web.Aufgaben;

internal sealed record Aufgabenleseantwort(string Id, Nummernantwort? Nummer, string Titel, ReadOnlyCollection<Aufgabenleseantwort.Zustaendigenangabe> Zustaendige,
    ReadOnlyCollection<Aufgabenleseantwort.Herkunftsangabe> Herkunft, ReadOnlyCollection<Aufgabenleseantwort.Commitangabe> Commits,
    ReadOnlyCollection<Aufgabenleseantwort.Signalangabe> Signale,
    ReadOnlyCollection<Aufgabenleseantwort.Boardangabe> Boards, ReadOnlyCollection<string> Ansichten, string Beschreibung, int Version, bool DarfBearbeiten,
    Aufgabenleseantwort.Klassenangabe? Klasse, ReadOnlyCollection<string> Labels, string? Faellig, ReadOnlyCollection<Aufgabenleseantwort.Klassenangabe> Klassen,
    ReadOnlyCollection<Teilaufgabenantwort> Teilaufgaben,
    Fortschrittsbild? Fortschritt, Reservierungsbild? Reservierung, Aufgabenleseantwort.Abhaengigkeitenangabe Abhaengigkeiten,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] Aufgabenleseantwort.Quellangabe? AusgegliedertAus = null)
{
    public static Aufgabenleseantwort Aus(Aufgabenbild bild)
    {
        var kopf = bild.Kopf;
        Nummernantwort? nummer = null;
        if (kopf.Nummer is not null)
        {
            nummer = Nummernantwort.Aus(kopf.Nummer);
        }

        return new Aufgabenleseantwort(kopf.Kennung.Text, nummer, kopf.Titel, ZustaendigeAus(bild.Zustaendige), HerkunftAus(bild.Herkunft), CommitsAus(bild.Commits),
            SignaleAus(bild.Signale),
            BoardsAus(bild), AnsichtenAus(bild.Ansichten),
            kopf.Beschreibung, kopf.Version, bild.DarfBearbeiten, KlasseAus(bild.Felder.Klasse), LabelsAus(bild.Felder.Labels), FaelligkeitAus(bild.Felder.Faellig),
            KlassenAus(bild.Felder.Waehlbar), TeilaufgabenAus(bild.Teilaufgaben), bild.Fortschritt, kopf.Reservierung, AbhaengigkeitenAus(bild.Abhaengigkeiten ?? Abhaengigkeitenbild.Keine), QuelleAus(kopf.Quelle));
    }

    // Das Feld fehlt, wenn der Leser die Quelle nicht sehen darf: die Antwort gleicht dann der einer nie ausgegliederten Aufgabe (ADR-0056 Festlegung 7).
    private static Quellangabe? QuelleAus(Aufgabenquelle? quelle)
    {
        if (quelle is null)
        {
            return null;
        }

        Nummernantwort? nummer = null;
        if (quelle.Nummer is not null)
        {
            nummer = Nummernantwort.Aus(quelle.Nummer);
        }

        return new Quellangabe(quelle.Kennung.Text, nummer, quelle.Titel);
    }

    // Nur sichtbare Gegenstücke, geordnet nach Kreis und Nummer; kein Feld „insgesamt“ und nichts über Unsichtbares (R00166, ADR-0120 Entscheidung 6).
    private static Abhaengigkeitenangabe AbhaengigkeitenAus(Abhaengigkeitenbild bild) =>
        new(KantenAus(bild.Braucht), KantenAus(bild.GebrauchtVon), KantenAus(bild.Verwandt));

    private static ReadOnlyCollection<Kantenangabe> KantenAus(ReadOnlyCollection<Abhaengigkeitseintrag> eintraege)
    {
        var kanten = new List<Kantenangabe>(eintraege.Count);
        foreach (var eintrag in eintraege)
        {
            kanten.Add(new Kantenangabe(eintrag.Aufgabe.Text, eintrag.Nummer?.Kreis, eintrag.Nummer?.Nummer, eintrag.Titel, eintrag.Wartet));
        }

        return kanten.AsReadOnly();
    }

    private static Klassenangabe? KlasseAus(Aufgabenklasse? klasse)
    {
        if (klasse is null)
        {
            return null;
        }

        return new Klassenangabe(klasse.Schluessel, klasse.Bezeichnung, klasse.Farbe);
    }

    private static ReadOnlyCollection<string> LabelsAus(Labeltexte labels)
    {
        var texte = new List<string>(labels.Labelanzahl);
        foreach (var label in labels)
        {
            texte.Add(label);
        }

        return texte.AsReadOnly();
    }

    private static string? FaelligkeitAus(DateOnly? faellig)
    {
        if (faellig is not DateOnly tag)
        {
            return null;
        }

        return tag.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }

    private static ReadOnlyCollection<Klassenangabe> KlassenAus(Klassenliste waehlbar)
    {
        var klassen = new List<Klassenangabe>();
        foreach (var klasse in waehlbar)
        {
            klassen.Add(new Klassenangabe(klasse.Schluessel, klasse.Bezeichnung, klasse.Farbe));
        }

        return klassen.AsReadOnly();
    }

    private static ReadOnlyCollection<Zustaendigenangabe> ZustaendigeAus(Zustaendigenliste liste)
    {
        var zustaendige = new List<Zustaendigenangabe>(liste.Zustaendigenanzahl);
        foreach (var zustaendiger in liste)
        {
            zustaendige.Add(new Zustaendigenangabe(zustaendiger.Kuerzel, zustaendiger.Name, zustaendiger.Stillgelegt));
        }

        return zustaendige.AsReadOnly();
    }

    private static ReadOnlyCollection<Herkunftsangabe> HerkunftAus(Herkunftsliste liste)
    {
        var herkunft = new List<Herkunftsangabe>(liste.Herkunftsanzahl);
        foreach (var angabe in liste)
        {
            herkunft.Add(new Herkunftsangabe(angabe.Kuerzel, angabe.Verweis));
        }

        return herkunft.AsReadOnly();
    }

    private static ReadOnlyCollection<Commitangabe> CommitsAus(Commitliste liste)
    {
        var commits = new List<Commitangabe>(liste.Commitanzahl);
        foreach (var eintrag in liste)
        {
            commits.Add(new Commitangabe(eintrag.Kuerzel, eintrag.Hash));
        }

        return commits.AsReadOnly();
    }

    private static ReadOnlyCollection<Signalangabe> SignaleAus(Aufgabensignalliste liste)
    {
        var signale = new List<Signalangabe>(liste.Signalanzahl);
        foreach (var signal in liste)
        {
            signale.Add(new Signalangabe(signal.Schluessel, signal.Bezeichnung, signal.Farbe));
        }

        return signale.AsReadOnly();
    }

    private static ReadOnlyCollection<Teilaufgabenantwort> TeilaufgabenAus(Teilaufgabenliste liste)
    {
        var teilaufgaben = new List<Teilaufgabenantwort>(liste.Teilaufgabenanzahl);
        foreach (var teilaufgabe in liste)
        {
            teilaufgaben.Add(Teilaufgabenantwort.Aus(teilaufgabe));
        }

        return teilaufgaben.AsReadOnly();
    }

    private static ReadOnlyCollection<Boardangabe> BoardsAus(Aufgabenbild bild)
    {
        var boards = new List<Boardangabe>(bild.Boards.Platzanzahl);
        foreach (var platz in bild.Boards)
        {
            boards.Add(new Boardangabe(platz.Slug, platz.Boardtitel, new Spaltenangabe(platz.SpalteId, platz.Spaltenname)));
        }

        return boards.AsReadOnly();
    }

    private static ReadOnlyCollection<string> AnsichtenAus(Ansichtenliste liste)
    {
        var ansichten = new List<string>(liste.Ansichtenanzahl);
        foreach (var name in liste)
        {
            ansichten.Add(name);
        }

        return ansichten.AsReadOnly();
    }

    public sealed record Abhaengigkeitenangabe(ReadOnlyCollection<Kantenangabe> Braucht, ReadOnlyCollection<Kantenangabe> GebrauchtVon, ReadOnlyCollection<Kantenangabe> Verwandt);

    public sealed record Kantenangabe(string Aufgabe, string? Kreis, long? Nummer, string Titel, bool Wartet);

    public sealed record Quellangabe(string Id, Nummernantwort? Nummer, string Titel);

    public sealed record Zustaendigenangabe(string Kuerzel, string Name, bool Stillgelegt);

    public sealed record Herkunftsangabe(string Anwendung, string Verweis);

    public sealed record Commitangabe(string Anwendung, string Hash);

    // Ein entferntes Signal nennt Bezeichnung und Farbe ausdrücklich als null (R00050).
    public sealed record Signalangabe(string Schluessel, string? Bezeichnung, string? Farbe);

    public sealed record Boardangabe(string Slug, string Titel, Spaltenangabe Spalte);

    public sealed record Spaltenangabe(int Id, string Name);

    // Bezeichnung und Farbe fehlen, wenn kein Board der Aufgabe die Klasse mehr führt (R00045 K3).
    public sealed record Klassenangabe(string Schluessel,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Bezeichnung,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Farbe);
}
