using System.Collections.ObjectModel;
using KanbanE.BL.Boards.Anwendungen;
using KanbanE.BL.Boards.Ansicht;
using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Klassenvorgabe;
using KanbanE.BL.Signale;
using KanbanE.Web.Nummernkreise;

namespace KanbanE.Web.Boards;

internal sealed class Boardsichtantwort
{
    private Boardsichtantwort(Boardsicht sicht, List<Spaltenantwort> spalten, Klassenliste klassenliste, List<Signalangabe> signale, Anwendungsbindungsliste anwendungen)
    {
        Slug = sicht.Slug;
        Titel = sicht.Titel;
        Recht = Rechtname(sicht.Recht);
        Nummernkreis = Kreisantwort.Aus(sicht.Nummernkreis);
        Spalten = spalten.AsReadOnly();
        Klassen = Array.AsReadOnly([.. klassenliste]);
        Klassenquelle = Klassenquellen.Wort(klassenliste.Quelle);
        Signale = signale.AsReadOnly();
        Anwendungen = Array.AsReadOnly([.. anwendungen]);
    }

    public string Slug { get; }
    public string Titel { get; }
    public string Recht { get; }
    public Kreisantwort Nummernkreis { get; }
    public ReadOnlyCollection<Spaltenantwort> Spalten { get; }
    public ReadOnlyCollection<Klasse> Klassen { get; }
    public string Klassenquelle { get; }
    public ReadOnlyCollection<Signalangabe> Signale { get; }
    public ReadOnlyCollection<GebundeneAnwendung> Anwendungen { get; }

    public static Boardsichtantwort Aus(Boardsicht sicht, Klassenliste klassen, Signalliste signale, Anwendungsbindungsliste anwendungen)
    {
        var spalten = new List<Spaltenantwort>(sicht.Spalten.Spaltenanzahl);
        foreach (var spalte in sicht.Spalten)
        {
            var seite = Kartenseitenantwort.Aus(spalte.Seite);
            spalten.Add(new Spaltenantwort(spalte.Id, spalte.Name, spalte.IstAbschluss, seite.Anzahl, seite.Karten, seite.Weiter, Spalteneinstellungsantwort.Aus(spalte.Einstellung)));
        }

        return new Boardsichtantwort(sicht, spalten, klassen, EingerichteteAus(signale), anwendungen);
    }

    // Einmal je Antwort die eingerichteten Signale mit Bezeichnung und Farbe; „Fällig“ trägt keine Karte als Signal (I0069 rechnet es).
    private static List<Signalangabe> EingerichteteAus(Signalliste signale)
    {
        var eingerichtete = new List<Signalangabe>();
        foreach (var signal in signale)
        {
            if (!signal.Eingebaut)
            {
                eingerichtete.Add(new Signalangabe(signal.Schluessel, signal.Bezeichnung, signal.Farbe));
            }
        }

        return eingerichtete;
    }

    private static string Rechtname(Boardstufe stufe) => stufe switch
    {
        Boardstufe.Eingeladen => "eingeladen",
        Boardstufe.Bearbeiten => "bearbeiten",
        Boardstufe.Administrator => "administrator",
        _ => throw new ArgumentOutOfRangeException(nameof(stufe), stufe, "Unbekannte Stufe eines Board-Rechts.")
    };

    public sealed record Signalangabe(string Schluessel, string Bezeichnung, string Farbe);

    public sealed record Spaltenantwort(int Id, string Name, bool Abschluss, int Anzahl,
        ReadOnlyCollection<Kartenseitenantwort.Kartenantwort> Karten, string? Weiter, Spalteneinstellungsantwort Einstellungen);
}
