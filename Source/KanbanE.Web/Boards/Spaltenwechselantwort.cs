using System.Collections.ObjectModel;
using System.Text.Json.Serialization;
using KanbanE.BL.Spaltenwechsel;
using KanbanE.BL.Personen;

namespace KanbanE.Web.Boards;

// Die Antwort der Spaltenwechsel (ADR-0111, Angriffsmatrix I0043 F1): die Feldmenge ist in einem Test festgeschrieben, ein neues Feld macht ihn rot. `weiter` ist der Cursor oder null.
// Die Aufgabe nennt nur ihre Kennung, wenn der Leser sie heute nicht sieht; nie Anmeldename, Benutzer-Id, Personen-Id oder Board-Id. `nr` ist die globale Ereignisnummer (Ausnahme 9, A00144).
internal sealed record Spaltenwechselantwort(ReadOnlyCollection<Spaltenwechselantwort.Eintrag> Wechsel, string? Weiter)
{
    public static Spaltenwechselantwort Aus(Spaltenwechselseite seite)
    {
        string? weiter = null;
        if (seite.Weiter is not null)
        {
            weiter = seite.Weiter.AlsText();
        }

        return new Spaltenwechselantwort(seite.Wechsel.Select(Eintrag.Aus).ToList().AsReadOnly(), weiter);
    }

    public sealed record Eintrag(long Nr, Aufgabenangabe Aufgabe, Spaltenangabe? Von, Spaltenangabe Nach, DateTimeOffset Zeitpunkt, DateTimeOffset GeschriebenAm, bool Nachgetragen,
        Personenangabe Person, Personenangabe? Ueber)
    {
        public static Eintrag Aus(Spaltenwechselzeile zeile)
        {
            Spaltenangabe? von = null;
            if (zeile.Von is not null)
            {
                von = Spaltenangabe.Aus(zeile.Von);
            }

            Personenangabe? ueber = null;
            if (zeile.Ueber is not null)
            {
                ueber = Personenangabe.Aus(zeile.Ueber);
            }

            return new Eintrag(zeile.Nr, Aufgabenangabe.Aus(zeile.Aufgabe), von, Spaltenangabe.Aus(zeile.Nach), zeile.Zeitpunkt, zeile.GeschriebenAm, zeile.Nachgetragen,
                Personenangabe.Aus(zeile.Person), ueber);
        }
    }

    // Kennung immer; Nummer und Titel nur für eine Aufgabe, die der Leser sieht — sonst fehlen die Schlüssel ganz (nicht null).
    public sealed record Aufgabenangabe(Guid Id, [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] Nummernantwort? Nummer,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Titel)
    {
        public static Aufgabenangabe Aus(KanbanE.BL.Aufgaben.Lesen.Aufgabenangabe angabe)
        {
            if (!angabe.IstSichtbar)
            {
                return new Aufgabenangabe(angabe.Id, null, null);
            }

            Nummernantwort? nummer = null;
            if (angabe.Nummer is not null)
            {
                nummer = Nummernantwort.Aus(angabe.Nummer);
            }

            return new Aufgabenangabe(angabe.Id, nummer, angabe.Titel);
        }
    }

    public sealed record Spaltenangabe(int Id, string? Name, bool Entfernt)
    {
        public static Spaltenangabe Aus(Wechselspalte spalte) => new(spalte.Id, spalte.Name, spalte.Entfernt);
    }

    public sealed record Personenangabe(string Kuerzel, string Name)
    {
        public static Personenangabe Aus(Historienperson person) => new(person.Kuerzel, person.Name);
    }
}
