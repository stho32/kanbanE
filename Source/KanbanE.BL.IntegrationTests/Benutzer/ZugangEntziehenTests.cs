using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Keys;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.IntegrationTests.Boards.Rechte;
using KanbanE.BL.IntegrationTests.Testhilfen;
using Serilog.Core;

namespace KanbanE.BL.IntegrationTests.Benutzer;

// B0409: Sitzungen beenden und Keys widerrufen als eigene Bausteine mit der Transaktion des Aufrufers (ADR-0043, A00091).
[TestFixture]
public sealed class ZugangEntziehenTests
{
    private static readonly DateTimeOffset Widerrufszeit = new(2026, 12, 2, 11, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset FruehererWiderruf = new(2026, 11, 30, 9, 0, 0, TimeSpan.Zero);

    [Test]
    public async Task Wenn_alle_Sitzungen_von_jb_beendet_werden_dann_sind_es_drei_und_die_von_mi_bleibt()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        await LegeSitzungenAnAsync(welt, welt.Jb.Id, "jb", 3);
        await LegeSitzungenAnAsync(welt, welt.Mi.Id, "mi", 1);
        var repository = new BenutzerRepository(welt.Verbindung);

        var beendet = await InTransaktionAsync(welt.Verbindung, tx => repository.BeendeAlleSitzungenAsync(tx, welt.Jb.Id, default));
        var nochmal = await InTransaktionAsync(welt.Verbindung, tx => repository.BeendeAlleSitzungenAsync(tx, welt.Jb.Id, default));

        Assert.That((beendet, nochmal), Is.EqualTo((3, 0)));
        Assert.That(await SitzungenAsync(welt), Is.EqualTo($"{welt.Mi.Id}"));
    }

    [Test]
    public async Task Wenn_alle_Keys_von_jb_widerrufen_werden_dann_bleiben_die_Zeilen_mit_Widerrufszeit_und_ein_frueherer_Widerruf_behaelt_seine()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var factory = await LegeKeyAnAsync(welt, welt.Jb.Id, "factory");
        var skript = await LegeKeyAnAsync(welt, welt.Jb.Id, "skript");
        await LegeKeyAnAsync(welt, welt.Jb.Id, "alt", FruehererWiderruf);
        var vonMi = await LegeKeyAnAsync(welt, welt.Mi.Id, "mi-key");
        var keys = new ApiKeyRepository(welt.Verbindung);
        var aufloesung = new Schluesselaufloesung(keys, new GestellteUhr(FruehererWiderruf), Logger.None);
        var vorher = await aufloesung.AufloesenAsync(factory, default);

        var widerrufen = await InTransaktionAsync(welt.Verbindung, tx => keys.WiderrufeAlleAsync(tx, welt.Jb.Id, Widerrufszeit, default));
        var nochmal = await InTransaktionAsync(welt.Verbindung, tx => keys.WiderrufeAlleAsync(tx, welt.Jb.Id, Widerrufszeit.AddHours(1), default));

        Assert.That(vorher.Benutzer?.Kuerzel, Is.EqualTo("jb"), "Positivkontrolle: vor dem Widerruf gilt der Key");
        Assert.That((widerrufen, nochmal), Is.EqualTo((2, 0)));
        Assert.That(await KeysAsync(welt), Is.EqualTo(
            $"{welt.Mi.Id}:mi-key:-;{welt.Jb.Id}:alt:{FruehererWiderruf:O};{welt.Jb.Id}:factory:{Widerrufszeit:O};{welt.Jb.Id}:skript:{Widerrufszeit:O}"));
        Assert.That(await aufloesung.AufloesenAsync(factory, default), Is.EqualTo(new Keyaufloesung(null, Schluesselaufloesung.WiderrufenerKey)));
        Assert.That(await aufloesung.AufloesenAsync(skript, default), Is.EqualTo(new Keyaufloesung(null, Schluesselaufloesung.WiderrufenerKey)));
        Assert.That((await aufloesung.AufloesenAsync(vonMi, default)).Benutzer?.Kuerzel, Is.EqualTo("mi"));
    }

    [Test]
    public async Task Wenn_die_Transaktion_nach_Beenden_und_Widerrufen_scheitert_dann_sind_Sitzungen_und_Keys_wieder_da()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        await LegeSitzungenAnAsync(welt, welt.Jb.Id, "jb", 2);
        await LegeKeyAnAsync(welt, welt.Jb.Id, "factory");
        var vorher = (await SitzungenAsync(welt), await KeysAsync(welt));
        var repository = new BenutzerRepository(welt.Verbindung);
        var keys = new ApiKeyRepository(welt.Verbindung);

        Assert.ThrowsAsync<InvalidOperationException>(() => InTransaktionAsync<int>(welt.Verbindung, async tx =>
        {
            await repository.BeendeAlleSitzungenAsync(tx, welt.Jb.Id, default);
            await keys.WiderrufeAlleAsync(tx, welt.Jb.Id, Widerrufszeit, default);
            throw new InvalidOperationException("Abbruch nach beiden Schritten");
        }));

        Assert.That((await SitzungenAsync(welt), await KeysAsync(welt)), Is.EqualTo(vorher));
    }

    private static Task<T> InTransaktionAsync<T>(string verbindung, Func<SqlTransaktion, Task<T>> aktion) =>
        new SqlZugriff().MitVerbindungAsync(verbindung, sql => sql.InTransaktionAsync(aktion, default));

    private static async Task LegeSitzungenAnAsync(Rechtewelt welt, int benutzerId, string kuerzel, int anzahl)
    {
        for (var nummer = 0; nummer < anzahl; nummer++)
        {
            var idHash = Sitzungswert.IdHashVon($"sitzung-{kuerzel}-{nummer}");
            await Datenbank.FuehreAusAsync(welt.Verbindung, $"""
                INSERT INTO dbo.Sitzung (IdHash, BenutzerId, Beginn, ZuletztGesehen, Ablauf)
                     VALUES ('{idHash}', {benutzerId}, SYSDATETIMEOFFSET(), SYSDATETIMEOFFSET(), DATEADD(DAY, 1, SYSDATETIMEOFFSET()));
                """);
        }
    }

    private static async Task<string> LegeKeyAnAsync(Rechtewelt welt, int benutzerId, string name, DateTimeOffset? widerrufenAm = null)
    {
        var schluessel = Schluesselwert.StelleAus(new Zufall().Bytes(Schluesselwert.ZufallInByte));
        var widerruf = "NULL";
        if (widerrufenAm is DateTimeOffset zeit)
        {
            widerruf = $"'{zeit:O}'";
        }

        await Datenbank.FuehreAusAsync(welt.Verbindung, $"""
            INSERT INTO dbo.ApiKey (KeyId, BenutzerId, Name, SchluesselHash, AngelegtAm, WiderrufenAm)
                 VALUES (NEWID(), {benutzerId}, N'{name}', '{Schluesselwert.HashVon(schluessel)}', SYSDATETIMEOFFSET(), {widerruf});
            """);
        return schluessel;
    }

    private static async Task<string> SitzungenAsync(Rechtewelt welt) =>
        (string)(await Datenbank.LiesWertAsync(welt.Verbindung,
            "SELECT ISNULL(STRING_AGG(CAST(BenutzerId AS VARCHAR(10)), ',') WITHIN GROUP (ORDER BY BenutzerId), '') FROM dbo.Sitzung;"))!;

    private static async Task<string> KeysAsync(Rechtewelt welt) =>
        (string)(await Datenbank.LiesWertAsync(welt.Verbindung, """
            SELECT STRING_AGG(CONCAT(BenutzerId, ':', Name, ':', ISNULL(FORMAT(WiderrufenAm, 'O'), '-')), ';')
                   WITHIN GROUP (ORDER BY BenutzerId, Name)
              FROM dbo.ApiKey;
            """))!;
}
