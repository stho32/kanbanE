using KanbanE.BL.Reservierungen;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Personen;

namespace KanbanE.BL.Aufgaben.Reservierung;

// Wer darf lösen (ADR-0099 Festlegung 6, PO #37 Frage 1): der Halter selbst oder ein Mensch; ein Agent nie für eine fremde lebende Reservierung.
// Ohne lebende Reservierung gibt es nichts zu lösen. Die Art kommt aus der handelnden Person, nie aus einem Kopf.
internal static class Reservierungsentscheidung
{
    public static Freigabeentscheidung Entscheide(Reservierungszeile? zeile, DateTimeOffset jetzt, Reservierungshalter? aufrufer, Personenart handelnderArt)
    {
        var gibtEsKeineLebendeReservierung = zeile is null || !Reservierungsfrist.Gilt(zeile.Beginn, jetzt);
        if (gibtEsKeineLebendeReservierung)
        {
            return Freigabeentscheidung.OhneSchloss;
        }

        var istEigene = aufrufer is not null && aufrufer == zeile!.Halter;
        var istMensch = handelnderArt == Personenart.Mensch;
        var darfLoesen = istEigene || istMensch;
        if (darfLoesen)
        {
            return Freigabeentscheidung.Loesen;
        }

        return Freigabeentscheidung.Vergeben;
    }
}

internal enum Freigabeentscheidung
{
    OhneSchloss,
    Loesen,
    Vergeben
}
