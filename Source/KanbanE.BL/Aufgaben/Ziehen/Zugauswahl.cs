using KanbanE.BL.Aufgaben.Reservierung;
using KanbanE.BL.Datenzugriff;

namespace KanbanE.BL.Aufgaben.Ziehen;

// Die Auswahl je Kandidat (B1619, B1626, ADR-0110 Festlegungen 3 und 11): Vorfilter → Aufgabensperre → zweite Linie der Zuständigen → Versuch aus ADR-0099. Über den Besitz entscheidet
// allein der Versuch (keine zweite Regel); `Vergeben` heißt: das Rennen ist verloren, der nächste Kandidat folgt. Die erste Aufgabensperre wartet, jede weitere läuft mit NOWAIT und
// gibt bei 1222 den Kandidaten auf — der Zug wartet nie auf eine Aufgabenzeile, während er schon eine hält.
internal sealed class Zugauswahl(Zugkandidaten kandidaten, AufgabenRepository aufgaben, ReservierungRepository reservierungen, Zughaken haken)
{
    public async Task<Zugwahl> WaehleAsync(SqlTransaktion tx, int boardId, int spalteId, Reservierungshalter halter, int personId, DateTimeOffset jetzt, CancellationToken ct)
    {
        var nachPosition = long.MinValue;
        var geprueft = 0;
        var gesperrt = 0;
        while (true)
        {
            var kandidat = await kandidaten.LiesNaechstenAsync(tx, boardId, spalteId, halter, personId, jetzt, nachPosition, ct);
            if (kandidat is null)
            {
                return new Zugwahl.NichtsFrei(geprueft);
            }

            geprueft++;
            nachPosition = kandidat.Position;
            await Zughaken.RufeAsync(haken.NachDemVorfilter, ct);
            var sperre = await aufgaben.SperreFuerZugAsync(tx, kandidat.AufgabeId, darfWarten: gesperrt == 0, ct);
            if (sperre is not Aufgabensperre.Gesperrt gesperrteAufgabe)
            {
                continue;
            }

            gesperrt++;
            if (haken.NachDerAufgabensperre is not null)
            {
                await haken.NachDerAufgabensperre(gesperrt, ct);
            }

            var gewaehlt = await VersucheAsync(tx, kandidat, gesperrteAufgabe.Version, halter, personId, jetzt, geprueft, ct);
            if (gewaehlt is not null)
            {
                return gewaehlt;
            }
        }
    }

    // Die zweite Linie: kamen zwischen Vorfilter und Sperre Zuständige dazu, ist die Karte unziehbar geworden — überspringen vor dem Versuch, damit kein Schloss entsteht.
    private async Task<Zugwahl.Gewaehlt?> VersucheAsync(SqlTransaktion tx, Zugkandidat kandidat, int version, Reservierungshalter halter, int personId, DateTimeOffset jetzt,
        int geprueft, CancellationToken ct)
    {
        var bestand = await aufgaben.ZaehleZustaendigeAsync(tx, kandidat.AufgabeId, personId, ct);
        var istUnziehbar = !bestand.IstGetragen && bestand.Anzahl >= Zustaendige.ZustaendigeTransaktion.HoechstensZustaendige;
        if (istUnziehbar)
        {
            return null;
        }

        var versuch = await reservierungen.VersucheAsync(tx, kandidat.AufgabeId, halter, personId, jetzt, ct);
        if (versuch is Versuchsergebnis.Vergeben)
        {
            return null;
        }

        return new Zugwahl.Gewaehlt(kandidat.AufgabeId, kandidat.Position, version, versuch, bestand.IstGetragen, geprueft);
    }
}

internal abstract record Zugwahl
{
    private Zugwahl() { }

    public sealed record Gewaehlt(Guid AufgabeId, long Position, int Version, Versuchsergebnis Versuch, bool IstSchonZustaendig, int Kandidaten) : Zugwahl;
    public sealed record NichtsFrei(int Kandidaten) : Zugwahl;
}
