using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Datenzugriff;

namespace KanbanE.BL.Boards.Einstellungen;

// Wer an den Einstellungen einer Gruppe einrichten darf (ADR-0101 Festlegung 6, E2): nur eine Sitzung (Vorgabe, fail-closed: Fever, Berichtsbasis, Anwendungen, Transkripte) oder auch ein Key,
// der als sein Benutzer selbst handelt (Spalten, Klassen, Termine, Rechte). Ein Key als Agent ist in keiner Gruppe zugelassen.
public enum Einstellungszugangsart
{
    NurSitzung,
    SitzungOderKeyAlsEigenePerson
}

// Der gemeinsame Zugang der Handlungen an den Einstellungen eines Boards (Spalten, Klassen, später die weiteren Einstellungen; ADR-0082 Entscheidung 5):
// Zugang (Sitzung, je Gruppe auch ein Key als eigene Person), Sichtbarkeit und Recht vor dem Körper ohne Sperre; danach jede Handlung in einer Transaktion, die als Erstes die Boardzeile sperrt (UPDLOCK) und
// das Recht unter der Sperre noch einmal liest. Die Schreiber schreiben die Boardzeile nie — nur so bleibt die Sperrfolge Board → Einstellung ohne Wartekreis (X00007).
// Der einzige Ort dieser Sperre: kein Topic baut sich einen zweiten Zugang mit UPDLOCK auf dbo.Board.
public sealed class Boardeinstellungszugang(string verbindung, Einstellungszugangsart art = Einstellungszugangsart.NurSitzung)
{
    private static readonly string SperreBoardzeile = $$"""
        SELECT Id
          FROM dbo.Board b WITH (UPDLOCK, ROWLOCK)
         WHERE Id = @BoardId
           AND {{Boardzustand.Aktiv("b")}};
        """;

    private readonly SqlZugriff _sql = new();
    private readonly RechteRepository _rechte = new(verbindung);

    // Die strenge Vorprüfung vor jeder Adresse und jedem Körper: nur eine Sitzung richtet ein, ein Key nie (Angriffsmatrix I0075 A2, I0077).
    public static bool HatSitzung(AngemeldeterBenutzer benutzer) => benutzer.Zugang == Zugangsart.Sitzung;

    // Die weite Vorprüfung (Spalten, Klassen, Termine, Rechte): eine Sitzung oder ein Key als eigene Person — nie ein Key mit dem Kopf eines Agenten. Das zweite Schloss:
    // der Host weist einen Agenten schon vorher mit agent.einstellung-gesperrt ab; fiele er aus, bliebe der Agent hier 403 (anmeldung.sitzung-erforderlich).
    public static bool DarfEinrichten(AngemeldeterBenutzer benutzer) =>
        HatSitzung(benutzer) || (benutzer.Zugang == Zugangsart.Key && !benutzer.HandeltAlsAgent);

    // Der Wächter der Schreiber, die keinen Zugang durchlaufen (Rechte setzen und entziehen): ein Agent erreicht sie nur, wenn der Host ihn nicht abgewiesen hat — ein Programmierfehler,
    // darum ein Wurf vor jeder Abfrage statt einer Antwort an den Aufrufer (ADR-0101 Festlegung 6).
    public static void VerlangeDarfEinrichten(AngemeldeterBenutzer benutzer)
    {
        var darfEinrichten = DarfEinrichten(benutzer);
        if (!darfEinrichten)
        {
            throw new InvalidOperationException("Ein Agent richtet keine Einstellung eines Boards ein; der Host hätte ihn vorher abweisen müssen.");
        }
    }

    private bool DarfEinrichtenHier(AngemeldeterBenutzer benutzer)
    {
        if (art == Einstellungszugangsart.SitzungOderKeyAlsEigenePerson)
        {
            return DarfEinrichten(benutzer);
        }

        return HatSitzung(benutzer);
    }

    public async Task<Einstellungszugriff> PruefeAsync(AngemeldeterBenutzer benutzer, string slug, CancellationToken ct)
    {
        var zugangErlaubt = DarfEinrichtenHier(benutzer);
        if (!zugangErlaubt)
        {
            return new Einstellungszugriff.SitzungErforderlich();
        }

        var board = await _rechte.FindeSichtbaresAsync(benutzer, slug, ct);
        if (board is null)
        {
            return new Einstellungszugriff.BoardUnbekannt();
        }

        var darfEinrichten = RechteRepository.Darf(benutzer, board, Boardstufe.Administrator);
        if (!darfEinrichten)
        {
            return new Einstellungszugriff.KeinRecht(board.Id);
        }

        return new Einstellungszugriff.Erlaubt(board.Id);
    }

    // Liefert die Abweisung (über den Abbilder des Topics) oder das Ergebnis der Handlung, die unter der Sperre der Boardzeile läuft.
    public async Task<TErgebnis> UnterSperreAsync<TErgebnis>(AngemeldeterBenutzer benutzer, int boardId, Func<SqlTransaktion, Task<TErgebnis>> aktion,
        Func<Einstellungsabweisung, TErgebnis> beiAbweisung, Func<CancellationToken, Task>? vorSperre, CancellationToken ct)
    {
        var zugangErlaubt = DarfEinrichtenHier(benutzer);
        if (!zugangErlaubt)
        {
            return beiAbweisung(new Einstellungsabweisung.SitzungErforderlich());
        }

        if (vorSperre is not null)
        {
            await vorSperre(ct);
        }

        return await _sql.MitVerbindungAsync(verbindung,
            sql => sql.InTransaktionAsync(tx => PruefeUnterSperreAsync(tx, benutzer, boardId, aktion, beiAbweisung, ct), ct), ct);
    }

    private async Task<TErgebnis> PruefeUnterSperreAsync<TErgebnis>(SqlTransaktion tx, AngemeldeterBenutzer benutzer, int boardId,
        Func<SqlTransaktion, Task<TErgebnis>> aktion, Func<Einstellungsabweisung, TErgebnis> beiAbweisung, CancellationToken ct)
    {
        var istAktiv = await SperreBoardAsync(tx, boardId, ct);
        if (!istAktiv)
        {
            return beiAbweisung(new Einstellungsabweisung.BoardUnbekannt());
        }

        var stufe = await _rechte.LiesWirksameStufeAsync(tx, benutzer, boardId, ct);
        if (stufe is null)
        {
            return beiAbweisung(new Einstellungsabweisung.BoardUnbekannt());
        }

        var darfEinrichten = stufe >= Boardstufe.Administrator;
        if (!darfEinrichten)
        {
            return beiAbweisung(new Einstellungsabweisung.KeinRecht(boardId));
        }

        return await aktion(tx);
    }

    private static async Task<bool> SperreBoardAsync(SqlTransaktion tx, int boardId, CancellationToken ct)
    {
        var boards = await tx.LiesAsync(SperreBoardzeile, [new("@BoardId", boardId)], leser => leser.GetInt32(0), ct);
        return boards.Count == 1;
    }
}
