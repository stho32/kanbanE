using KanbanE.BL.Reservierungen;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Aufgaben.Reservierung;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Platzierung;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.Ereignisse.Nachtragen;

namespace KanbanE.BL.Aufgaben.Ziehen;

// Der Zug der gewählten Karte (B1620, ADR-0110 Festlegungen 4 und 5): der Aufrufer wird zuständig (hinzugefügt, nie ersetzt, Stand + 1, Historie wie I0106), die Karte liegt zuoberst
// in der Folgespalte (ein Spaltenwechsel in der Historie), und die Reservierung steht in der Historie, wenn sie neu oder übernommen ist. Alles in der Transaktion des Aufrufers und mit
// dem einen Zeitwert des Aufrufs; der Baustein ruft nur die Besitzer der Tabellen und schreibt selbst nichts.
internal sealed class Zug(AufgabenRepository aufgaben, ReservierungRepository reservierungen, PlatzRepository plaetze, EreignisRepository ereignisse, Zughaken haken)
{
    public async Task<Zugbild> FuehreAusAsync(SqlTransaktion tx, AngemeldeterBenutzer benutzer, int boardId, Zugwahl.Gewaehlt wahl, Spaltenort von, Spaltenort nach,
        Reservierungshalter halter, int personId, DateTimeOffset jetzt, CancellationToken ct)
    {
        var aufgabe = wahl.AufgabeId;
        long? letzteAufgabenzeile = null;
        var bildart = Reservierungsart.Neu;
        if (wahl.Versuch is Versuchsergebnis.Verlaengert)
        {
            bildart = Reservierungsart.Verlaengert;
        }

        if (wahl.Versuch is Versuchsergebnis.Neu or Versuchsergebnis.Uebernommen)
        {
            (string Instanz, int PersonId)? abgelaufen = null;
            if (wahl.Versuch is Versuchsergebnis.Uebernommen uebernommen)
            {
                abgelaufen = (uebernommen.AlterHalter.Instanz, uebernommen.AltePersonId);
                bildart = Reservierungsart.Uebernommen;
            }

            letzteAufgabenzeile = await ereignisse.AufgabeReserviertAnhaengenAsync(tx, aufgabe, benutzer, halter.Instanz, personId, abgelaufen, jetzt, ct);
        }

        var wirdZustaendig = !wahl.IstSchonZustaendig;
        if (wirdZustaendig)
        {
            await aufgaben.FuegeZustaendigeEinAsync(tx, aufgabe, personId, ct);
            await aufgaben.ErhoeheStandAsync(tx, aufgabe, wahl.Version, benutzer.Id, jetzt, ct);
            letzteAufgabenzeile = await ereignisse.AufgabeZustaendigeAnhaengenAsync(tx, aufgabe, benutzer, personId, true, jetzt, ct);
        }

        await Zughaken.RufeAsync(haken.NachDenZustaendigen, ct);
        var ort = new Bewegungsort(von, nach, wahl.Position);
        var wurdeVerlegt = await new Platzieren(plaetze).AnAsync(tx, boardId, aufgabe, ort, 0, ct);
        if (!wurdeVerlegt)
        {
            throw new InvalidOperationException("Die gezogene Karte liegt schon an ihrem Platz in der Zielspalte.");
        }

        await Zughaken.RufeAsync(haken.NachDemPlatz, ct);
        var wechsel = new Wechselanlage(aufgabe, boardId, von.Id, nach.Id, benutzer.Id, benutzer.HandelndePersonId, Zeitangabe.Jetzt(jetzt));
        var bewegt = await ereignisse.WechselAnhaengenAsync(tx, wechsel, ct);
        await Zughaken.RufeAsync(haken.NachDerHistorie, ct);
        var bild = await reservierungen.LiesBildAsync(tx, aufgabe, ct);
        return new Zugbild(aufgabe, bild, bildart, bewegt, letzteAufgabenzeile);
    }
}

// Was ein Zug geschrieben hat: die Reservierung, der Wechsel (die Meldung `bewegt`) und die Nummer der letzten Zeile der Aufgabe (null, wenn nur das Schloss verlängert wurde).
internal sealed record Zugbild(Guid Aufgabe, Reservierungsbild Reservierung, Reservierungsart Art, GeschriebenesEreignis Bewegt, long? LetzteAufgabenzeile);
