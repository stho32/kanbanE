using KanbanE.BL.Datenzugriff;

namespace KanbanE.BL.Boards.Fever;

// Der einzige Schreiber von dbo.BoardFever (ADR-0086 Entscheidung 1). Geschrieben wird nur unter der Sperre der Boardzeile (Boardeinstellungszugang): die Zeile mit UPDLOCK lesen, mischen,
// dann INSERT oder UPDATE — beide nennen nur die Spalten der geänderten Felder, alle anderen bleiben, wie sie sind (nie ein Feld mit NULL überschrieben). Die Boardzeile wird nie geschrieben.
internal sealed class BoardFeverRepository
{
    // Die Spalten je Feld: eine Zone ist eine Einheit aus zwei Spalten. Feste Namen aus dem Code, nie aus dem Körper einer Anfrage.
    private static readonly Dictionary<string, string[]> SpaltenJeFeld = new()
    {
        [Feverfelder.Puffer] = ["Puffer"],
        [Feverfelder.Perzentil] = ["Perzentil"],
        [Feverfelder.Wochentage] = ["Wochentage"],
        [Feverfelder.Gelb] = ["GelbVon", "GelbBis"],
        [Feverfelder.Rot] = ["RotVon", "RotBis"],
        [Feverfelder.Aufloesung] = ["Aufloesung"],
        [Feverfelder.Zieltermin] = ["Zieltermin"]
    };

    private const string LiesZeile = """
        SELECT Puffer, Perzentil, Wochentage, GelbVon, GelbBis, RotVon, RotBis, Aufloesung, Zieltermin
          FROM dbo.BoardFever WITH (UPDLOCK, ROWLOCK)
         WHERE BoardId = @BoardId;
        """;

    // Duplizieren (ADR-0086 Entscheidung 6): eine mengenorientierte Anweisung ohne Abbildung — nichts in der Zeile verweist auf eine Id des Boards. Alle sieben Werte unverändert,
    // das Audit ist das des Kopierers. Eine Vorlage ohne Zeile ergibt keine Zeile (die Kopie liest die Vorgaben).
    private const string KopiereZeile = """
        INSERT INTO dbo.BoardFever (BoardId, Puffer, Perzentil, Wochentage, GelbVon, GelbBis, RotVon, RotBis, Aufloesung, Zieltermin, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)
             SELECT @BoardId, v.Puffer, v.Perzentil, v.Wochentage, v.GelbVon, v.GelbBis, v.RotVon, v.RotBis, v.Aufloesung, v.Zieltermin, @Jetzt, @BenutzerId, @Jetzt, @BenutzerId
               FROM dbo.BoardFever v
              WHERE v.BoardId = @VorlageId;
        """;

    // Liest die Zeile unter der Sperre; null heißt: das Board hat noch keine.
    internal async Task<Feverzeile?> LiesZeileAsync(SqlTransaktion tx, int boardId, CancellationToken ct)
    {
        var zeilen = await tx.LiesAsync(LiesZeile, [new("@BoardId", boardId)], LiesEineZeile, ct);
        return zeilen.SingleOrDefault();
    }

    // Schreibt genau die Spalten der geänderten Felder. Die erste Zeile eines Boards trägt nur diese Werte; alle anderen Spalten bleiben NULL.
    internal Task SchreibeAsync(SqlTransaktion tx, int boardId, bool hatZeile, Feverzeile neu, IReadOnlyList<string> geaenderteFelder, int benutzerId, DateTimeOffset jetzt, CancellationToken ct)
    {
        List<Abfrageparameter> werte = [];
        List<string> spalten = [];
        foreach (var feld in Feverfelder.Alle.Where(geaenderteFelder.Contains))
        {
            var namen = SpaltenJeFeld[feld];
            spalten.AddRange(namen);
            werte.AddRange(namen.Select((name, nr) => new Abfrageparameter("@" + name, SpaltenwertVon(neu, feld, nr))));
        }

        Abfrageparameter[] gemeinsam = [new("@BoardId", boardId), new("@BenutzerId", benutzerId), new("@Jetzt", jetzt)];
        if (hatZeile)
        {
            var zuweisungen = string.Join(", ", spalten.Select(name => $"{name} = @{name}"));
            var aendern = $"UPDATE dbo.BoardFever SET {zuweisungen}, GeaendertAm = @Jetzt, GeaendertVonBenutzerId = @BenutzerId WHERE BoardId = @BoardId;";
            return tx.FuehreAusAsync(aendern, [.. werte, .. gemeinsam], ct);
        }

        var spaltenliste = string.Join(", ", spalten);
        var parameterliste = string.Join(", ", spalten.Select(name => "@" + name));
        var einfuegen = $"INSERT INTO dbo.BoardFever (BoardId, {spaltenliste}, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId) VALUES (@BoardId, {parameterliste}, @Jetzt, @BenutzerId, @Jetzt, @BenutzerId);";
        return tx.FuehreAusAsync(einfuegen, [.. werte, .. gemeinsam], ct);
    }

    internal Task<int> FeverKopierenAsync(SqlTransaktion tx, int vorlageId, int boardId, int benutzerId, DateTimeOffset jetzt, CancellationToken ct) =>
        tx.FuehreAusAsync(KopiereZeile, [new("@VorlageId", vorlageId), new("@BoardId", boardId), new("@BenutzerId", benutzerId), new("@Jetzt", jetzt)], ct);

    // Liest eine Zeile der neun Wertspalten (Reihenfolge wie LiesZeile), auch für die Lesestelle.
    internal static Feverzeile LiesEineZeile(Microsoft.Data.SqlClient.SqlDataReader leser)
    {
        return new Feverzeile(
            LiesZahl(leser, 0), LiesZahl(leser, 1), LiesZahl(leser, 2), LiesZone(leser, 3), LiesZone(leser, 5), LiesZahl(leser, 7), LiesTag(leser, 8));
    }

    private static int? LiesZahl(Microsoft.Data.SqlClient.SqlDataReader leser, int nr)
    {
        if (leser.IsDBNull(nr))
        {
            return null;
        }

        return Convert.ToInt32(leser.GetValue(nr), System.Globalization.CultureInfo.InvariantCulture);
    }

    private static Feverzone? LiesZone(Microsoft.Data.SqlClient.SqlDataReader leser, int nr)
    {
        var von = LiesZahl(leser, nr);
        var bis = LiesZahl(leser, nr + 1);
        if (von is null || bis is null)
        {
            return null;
        }

        return new Feverzone(von.Value, bis.Value);
    }

    private static DateOnly? LiesTag(Microsoft.Data.SqlClient.SqlDataReader leser, int nr)
    {
        if (leser.IsDBNull(nr))
        {
            return null;
        }

        return DateOnly.FromDateTime(leser.GetDateTime(nr));
    }

    private static object SpaltenwertVon(Feverzeile zeile, string feld, int nr) => feld switch
    {
        Feverfelder.Puffer => (object?)zeile.Puffer ?? DBNull.Value,
        Feverfelder.Perzentil => (object?)zeile.Perzentil ?? DBNull.Value,
        Feverfelder.Wochentage => (object?)zeile.Wochentage ?? DBNull.Value,
        Feverfelder.Gelb => ZonenspalteVon(zeile.Gelb, nr),
        Feverfelder.Rot => ZonenspalteVon(zeile.Rot, nr),
        Feverfelder.Aufloesung => (object?)zeile.Aufloesung ?? DBNull.Value,
        Feverfelder.Zieltermin => zeile.Zieltermin is DateOnly tag ? tag.ToDateTime(TimeOnly.MinValue) : DBNull.Value,
        _ => throw new InvalidOperationException("Das Fever-Feld ist unbekannt.")
    };

    private static object ZonenspalteVon(Feverzone? zone, int nr)
    {
        if (zone is not Feverzone gesetzt)
        {
            return DBNull.Value;
        }

        return nr == 0 ? gesetzt.Von : gesetzt.Bis;
    }
}
