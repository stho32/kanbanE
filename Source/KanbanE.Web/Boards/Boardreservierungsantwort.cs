using KanbanE.BL.Reservierungen;
using System.Collections.ObjectModel;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Aufgaben.Reservierung;

namespace KanbanE.Web.Boards;

// Die Antwort der Liste der Reservierungen (R00165, A00177): genau {anzahl, reservierungen: [{aufgabe, nummer, titel, reservierung}], weiter}; „reservierung“ ist genau das Bild des Aufgaben-Lesens
// (person {kuerzel, name}, instanz, beginn, laeuftAb), nie ein Benutzer, eine Person-Kennung oder ein Anmeldename (Angriffsmatrix I0074 H1).
internal sealed record Boardreservierungsantwort(int Anzahl, ReadOnlyCollection<Boardreservierungsantwort.Zeile> Reservierungen, string? Weiter)
{
    public static Boardreservierungsantwort Aus(Boardreservierungsergebnis.Gefunden gefunden)
    {
        var zeilen = new List<Zeile>(gefunden.Zeilen.Count);
        foreach (var zeile in gefunden.Zeilen)
        {
            Nummernantwort? nummer = null;
            if (zeile.Nummer is not null)
            {
                nummer = Nummernantwort.Aus(zeile.Nummer);
            }

            zeilen.Add(new Zeile(zeile.Aufgabe, nummer, zeile.Titel, zeile.Reservierung));
        }

        string? weiter = null;
        if (gefunden.Weiter is not null)
        {
            weiter = gefunden.Weiter.AlsText();
        }

        return new Boardreservierungsantwort(gefunden.Anzahl, zeilen.AsReadOnly(), weiter);
    }

    public sealed record Zeile(Guid Aufgabe, Nummernantwort? Nummer, string Titel, Reservierungsbild Reservierung);
}
