using System.Collections.ObjectModel;
using System.Text.Json.Serialization;
using KanbanE.BL.Aufgaben.Liste;
using KanbanE.BL.Boards.Ansicht;
using KanbanE.BL.Boards.Platzierung;
using KanbanE.Web.Boards;

namespace KanbanE.Web.Aufgaben;

// Die Antwort der Liste: die Elemente sind die Karte der Boardsicht plus die Boards, die der Aufrufer sieht (nur Slug, Titel und Spalte). Weder Beschreibung noch Kommentare noch
// Teilaufgaben, kein Eingang und keine Rechte: die Feldliste ist in einem Test festgeschrieben, ein neues Feld macht ihn rot. `weiter` ist der Cursor oder null.
internal sealed record Aufgabenlisteantwort(ReadOnlyCollection<Aufgabenlisteantwort.Element> Aufgaben, string? Weiter,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] int? Gesamt = null)
{
    public static Aufgabenlisteantwort Aus(Aufgabenseite seite)
    {
        var elemente = seite.Aufgaben.Select(Element.Aus).ToList();
        string? weiter = null;
        if (seite.Weiter is not null)
        {
            weiter = seite.Weiter.AlsText();
        }

        return new Aufgabenlisteantwort(elemente.AsReadOnly(), weiter, seite.Gesamt);
    }

    public sealed record Element(Guid Aufgabe, Nummernantwort? Nummer, string Titel, ReadOnlyCollection<string> Zustaendige, ReadOnlyCollection<string> Signale,
        string? Klasse, ReadOnlyCollection<string> Labels, DateOnly? Faellig, ReadOnlyCollection<Kartenseitenantwort.Herkunftsangabe> Herkunft,
        Kartenfortschritt? Fortschritt, ReadOnlyCollection<Boardangabe> Boards)
    {
        public static Element Aus(Aufgabenlistenelement element)
        {
            var karte = Kartenseitenantwort.Kartenantwort.Aus(element.Karte);
            var boards = element.Boards.Select(Boardangabe.Aus).ToList();
            return new Element(karte.Aufgabe, karte.Nummer, karte.Titel, karte.Zustaendige, karte.Signale, karte.Klasse, karte.Labels, karte.Faellig, karte.Herkunft,
                karte.Fortschritt, boards.AsReadOnly());
        }
    }

    public sealed record Boardangabe(string Slug, string Titel, Spaltenangabe Spalte)
    {
        public static Boardangabe Aus(Aufgabenboard board) => new(board.Slug, board.Titel, new Spaltenangabe(board.SpalteId, board.Spaltenname));
    }

    public sealed record Spaltenangabe(int Id, string Name);
}
