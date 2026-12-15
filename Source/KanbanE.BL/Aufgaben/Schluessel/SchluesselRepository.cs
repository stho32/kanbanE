using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Nummernkreise;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.Aufgaben.Schluessel;

// Einziger Schreiber von dbo.AufgabeSchluessel (A00155, ADR-0100); läuft in der Transaktion des Aufrufers und prüft keine Rechte: wer ihn ruft, hat Board und Recht vorher geprüft.
// Suche und Einfügen vergleichen binär über die Spalte (Latin1_General_100_BIN2) und nehmen nur die Speicherform der Schluesselregel; der Wert ist immer ein Parameter.
internal sealed class SchluesselRepository
{
    // Der Name der Tabelle für die Deklaration der Boardteile (Host): außerhalb dieser Klasse steht er nirgends im Code (Architekturtest I10).
    internal const string Tabelle = "dbo.AufgabeSchluessel";

    private const string Schluesselname = "UQ_AufgabeSchluessel_Schluessel";

    // Die Karte des Schlüssels mit ihrem gespeicherten Stand: ein Treffer ist per Konstruktion eine Karte dieses Boards (Fremdschlüssel auf dbo.Platz).
    private static readonly string LiesKarte = $$"""
        SELECT a.Id, k.Kennung, a.Nummer, a.Titel, b.Id, b.Slug, s.Id, s.Name, k.Art, sk.Schluessel
          FROM dbo.AufgabeSchluessel sk
          JOIN dbo.Aufgabe           a  ON a.Id = sk.AufgabeId
          JOIN dbo.Nummernkreis      k  ON k.Id = a.NummernkreisId
          JOIN dbo.Board             b  ON b.Id = sk.BoardId
          JOIN dbo.Platz             p  ON p.BoardId = sk.BoardId
                                       AND p.AufgabeId = sk.AufgabeId
          JOIN dbo.Spalte            s  ON s.Id = p.SpalteId
         WHERE sk.BoardId = @BoardId
           AND sk.Schluessel = @Schluessel
           AND {{Boardzustand.Aktiv("b")}};
        """;

    private const string LiesZustaendige = """
        SELECT p.Kuerzel
          FROM dbo.AufgabeZustaendige z
          JOIN dbo.Person             p ON p.Id = z.PersonId
         WHERE z.AufgabeId = @AufgabeId
         ORDER BY p.Kuerzel;
        """;

    private const string FuegeSchluesselEin = """
        INSERT INTO dbo.AufgabeSchluessel (BoardId, Schluessel, AufgabeId)
             VALUES (@BoardId, @Schluessel, @AufgabeId);
        """;

    public async Task<AngelegteAufgabe?> SucheAsync(SqlTransaktion tx, int boardId, string schluessel, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@BoardId", boardId), new("@Schluessel", schluessel)];
        var karten = await tx.LiesAsync(LiesKarte, parameter, LiesZeile, ct);
        var karte = karten.SingleOrDefault();
        if (karte is null)
        {
            return null;
        }

        var kuerzel = await tx.LiesAsync(LiesZustaendige, [new("@AufgabeId", karte.Id)], leser => leser.GetString(0), ct);
        return karte with { Zustaendige = new Kuerzelliste(kuerzel) };
    }

    // Fängt allein die Verletzung von UQ_AufgabeSchluessel_Schluessel (Fehlernummer und Name des Schlüssels ohne den Wert in der Meldung); jede andere Verletzung bleibt ein Fehler.
    public async Task FuegeEinAsync(SqlTransaktion tx, int boardId, Guid aufgabeId, string schluessel, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@BoardId", boardId), new("@Schluessel", schluessel), new("@AufgabeId", aufgabeId)];
        try
        {
            await tx.FuehreAusAsync(FuegeSchluesselEin, parameter, ct);
        }
        catch (SqlException fehler) when (SqlEindeutigkeitsverletzung.NenntSchluessel(fehler.Number, fehler.Message, Schluesselname))
        {
            throw new SchluesselWettlaufException();
        }
    }

    private static AngelegteAufgabe LiesZeile(SqlDataReader leser) =>
        new(leser.GetGuid(0), leser.GetString(1), leser.GetInt64(2), leser.GetString(3), leser.GetInt32(4), leser.GetString(5), leser.GetInt32(6),
            leser.GetString(7), new Kuerzelliste([]), Nummernkreisarten.Aus(leser.GetString(8)), Schluessel: leser.GetString(9));
}
