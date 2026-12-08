using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Keys;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Migrationen;

namespace KanbanE.BL.IntegrationTests.Benutzer.Keys;

// Angriffsmatrix I0029 B4, B5, C3, C5: Eigentum und Zustand des Einzelwiderrufs stehen im Statement, nicht im Code davor.
[TestFixture]
public sealed class ApiKeyWiderrufRepositoryTests
{
    private static readonly DateTimeOffset Erster = new(2026, 12, 8, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Zweiter = Erster.AddMinutes(5);
    private static readonly CancellationToken Ct = CancellationToken.None;

    [Test]
    public async Task Wenn_der_Eigentuemer_einen_Key_widerruft_dann_ist_nur_dieser_Key_widerrufen()
    {
        await using var welt = await WeltAsync();
        var factory = await welt.LegeKeyAnAsync(welt.Mi, "factory");
        var sensor = await welt.LegeKeyAnAsync(welt.Mi, "sensor");

        var ausgang = await welt.Repository.WiderrufeEinenAsync(welt.Mi, factory.Eintrag.Id, Erster, Ct);

        Assert.That(ausgang, Is.EqualTo(Widerrufsversuch.Widerrufen));
        Assert.That(await welt.WiderrufenAmAsync(factory.Eintrag.Id), Is.EqualTo(Erster));
        Assert.That(await welt.WiderrufenAmAsync(sensor.Eintrag.Id), Is.Null, "Nachbar-Key desselben Benutzers bleibt aktiv");
        Assert.That((await welt.Repository.FindeBenutzerZumKeyAsync(factory.Hash, Ct))?.IstWiderrufen, Is.True);
        Assert.That((await welt.Repository.FindeBenutzerZumKeyAsync(sensor.Hash, Ct))?.IstWiderrufen, Is.False);
    }

    [Test]
    public async Task Wenn_ein_anderer_Benutzer_die_Kennung_widerruft_dann_ist_sie_unbekannt_und_der_Key_lebt()
    {
        await using var welt = await WeltAsync();
        var factory = await welt.LegeKeyAnAsync(welt.Mi, "factory");

        var vonJb = await welt.Repository.WiderrufeEinenAsync(welt.Jb, factory.Eintrag.Id, Erster, Ct);
        var nieVergeben = await welt.Repository.WiderrufeEinenAsync(welt.Mi, Guid.NewGuid(), Erster, Ct);

        Assert.That(vonJb, Is.EqualTo(Widerrufsversuch.Unbekannt));
        Assert.That(nieVergeben, Is.EqualTo(Widerrufsversuch.Unbekannt));
        Assert.That(await welt.WiderrufenAmAsync(factory.Eintrag.Id), Is.Null);
    }

    [Test]
    public async Task Wenn_ein_Key_zweimal_widerrufen_wird_dann_bleibt_der_erste_Zeitpunkt()
    {
        await using var welt = await WeltAsync();
        var factory = await welt.LegeKeyAnAsync(welt.Mi, "factory");

        var erster = await welt.Repository.WiderrufeEinenAsync(welt.Mi, factory.Eintrag.Id, Erster, Ct);
        var zweiter = await welt.Repository.WiderrufeEinenAsync(welt.Mi, factory.Eintrag.Id, Zweiter, Ct);

        Assert.That((erster, zweiter), Is.EqualTo((Widerrufsversuch.Widerrufen, Widerrufsversuch.SchonWiderrufen)));
        Assert.That(await welt.WiderrufenAmAsync(factory.Eintrag.Id), Is.EqualTo(Erster));
    }

    [Test]
    public async Task Wenn_viele_gleichzeitig_widerrufen_dann_gewinnt_genau_einer_und_alle_anderen_sehen_den_Key_als_schon_widerrufen()
    {
        await using var welt = await WeltAsync();
        var factory = await welt.LegeKeyAnAsync(welt.Mi, "factory");

        var ausgaenge = await Task.WhenAll(Enumerable.Range(0, 8).Select(nummer =>
            welt.Repository.WiderrufeEinenAsync(welt.Mi, factory.Eintrag.Id, Erster.AddSeconds(nummer), Ct)));

        Assert.That(ausgaenge.Count(ausgang => ausgang == Widerrufsversuch.Widerrufen), Is.EqualTo(1));
        Assert.That(ausgaenge.Count(ausgang => ausgang == Widerrufsversuch.SchonWiderrufen), Is.EqualTo(7));
        var zeitpunkt = await welt.WiderrufenAmAsync(factory.Eintrag.Id);
        Assert.That(zeitpunkt, Is.InRange(Erster, Erster.AddSeconds(7)));
    }

    [Test]
    public async Task Wenn_ein_anderer_Widerruf_noch_nicht_abgeschlossen_ist_dann_wartet_der_zweite_und_schreibt_nichts_mehr()
    {
        await using var welt = await WeltAsync();
        var factory = await welt.LegeKeyAnAsync(welt.Mi, "factory");
        Task<Widerrufsversuch>? zweiter = null;

        await new SqlZugriff().MitVerbindungAsync(welt.Testdb.Verbindungszeichenfolge, verbindung =>
            verbindung.InTransaktionAsync(async transaktion =>
            {
                var zeilen = await transaktion.FuehreAusAsync(
                    "UPDATE dbo.ApiKey SET WiderrufenAm = @WiderrufenAm WHERE KeyId = @KeyId;",
                    [new("@WiderrufenAm", Erster), new("@KeyId", factory.Eintrag.Id)], Ct);
                Assert.That(zeilen, Is.EqualTo(1));
                zweiter = welt.Repository.WiderrufeEinenAsync(welt.Mi, factory.Eintrag.Id, Zweiter, Ct);
                await welt.WarteBisEineAbfrageBlockiertIstAsync();
                Assert.That(zweiter.IsCompleted, Is.False, "Kontrolle: der zweite Widerruf wartet auf die Sperre des ersten");
                return true;
            }, Ct), Ct);

        Assert.That(await zweiter!, Is.EqualTo(Widerrufsversuch.SchonWiderrufen));
        Assert.That(await welt.WiderrufenAmAsync(factory.Eintrag.Id), Is.EqualTo(Erster));
    }

    [Test]
    public async Task Wenn_Benutzer_loeschen_und_Einzelwiderruf_sich_ueberlappen_dann_bleibt_der_erste_Zeitpunkt()
    {
        await using var welt = await WeltAsync();
        var vorLoeschen = await welt.LegeKeyAnAsync(welt.Mi, "vorher");
        var nachLoeschen = await welt.LegeKeyAnAsync(welt.Mi, "nachher");

        Task<Widerrufsversuch>? einzeln = null;
        await new SqlZugriff().MitVerbindungAsync(welt.Testdb.Verbindungszeichenfolge, verbindung =>
            verbindung.InTransaktionAsync(async transaktion =>
            {
                await welt.Repository.WiderrufeAlleAsync(transaktion, welt.Mi, Erster, Ct);
                einzeln = welt.Repository.WiderrufeEinenAsync(welt.Mi, vorLoeschen.Eintrag.Id, Zweiter, Ct);
                await welt.WarteBisEineAbfrageBlockiertIstAsync();
                return true;
            }, Ct), Ct);

        Assert.That(await einzeln!, Is.EqualTo(Widerrufsversuch.SchonWiderrufen));
        Assert.That(await welt.WiderrufenAmAsync(vorLoeschen.Eintrag.Id), Is.EqualTo(Erster));

        var ersterEinzeln = await welt.Repository.WiderrufeEinenAsync(welt.Mi, nachLoeschen.Eintrag.Id, Zweiter, Ct);
        Assert.That(ersterEinzeln, Is.EqualTo(Widerrufsversuch.SchonWiderrufen));
        Assert.That(await welt.WiderrufenAmAsync(nachLoeschen.Eintrag.Id), Is.EqualTo(Erster), "Alle-Widerruf zuerst: sein Zeitpunkt bleibt");
    }

    [Test]
    public async Task Wenn_der_Einzelwiderruf_zuerst_kam_dann_ueberschreibt_der_Widerruf_aller_ihn_nicht()
    {
        await using var welt = await WeltAsync();
        var factory = await welt.LegeKeyAnAsync(welt.Mi, "factory");
        var sensor = await welt.LegeKeyAnAsync(welt.Mi, "sensor");
        await welt.Repository.WiderrufeEinenAsync(welt.Mi, factory.Eintrag.Id, Erster, Ct);

        await new SqlZugriff().MitVerbindungAsync(welt.Testdb.Verbindungszeichenfolge, verbindung =>
            verbindung.InTransaktionAsync(transaktion => welt.Repository.WiderrufeAlleAsync(transaktion, welt.Mi, Zweiter, Ct), Ct), Ct);

        Assert.That(await welt.WiderrufenAmAsync(factory.Eintrag.Id), Is.EqualTo(Erster));
        Assert.That(await welt.WiderrufenAmAsync(sensor.Eintrag.Id), Is.EqualTo(Zweiter));
    }

    [Test]
    public async Task Wenn_ein_Key_widerrufen_ist_dann_wird_der_Name_frei_und_die_Obergrenze_zaehlt_nur_aktive()
    {
        await using var welt = await WeltAsync();
        var erste = await welt.LegeKeyAnAsync(welt.Mi, "factory");
        for (var nummer = 1; nummer < 20; nummer++)
        {
            await welt.LegeKeyAnAsync(welt.Mi, $"Key {nummer}");
        }
        var einundzwanzigster = Neu("extra");
        var vorDemWiderruf = await welt.Repository.LegeAnAsync(welt.Mi, einundzwanzigster.Eintrag, einundzwanzigster.Hash, Ct);

        await welt.Repository.WiderrufeEinenAsync(welt.Mi, erste.Eintrag.Id, Erster, Ct);
        var gleicherName = Neu("factory");
        var wiederAngelegt = await welt.Repository.LegeAnAsync(welt.Mi, gleicherName.Eintrag, gleicherName.Hash, Ct);
        var zuViele = Neu("extra");
        var einzuviel = await welt.Repository.LegeAnAsync(welt.Mi, zuViele.Eintrag, zuViele.Hash, Ct);

        Assert.That(vorDemWiderruf, Is.EqualTo(Keyanlegeausgang.ZuViele));
        Assert.That(wiederAngelegt, Is.EqualTo(Keyanlegeausgang.Angelegt));
        Assert.That(einzuviel, Is.EqualTo(Keyanlegeausgang.ZuViele));
        var liste = await welt.Repository.LiesEigeneAsync(welt.Mi, Ct);
        var namen = new List<string>();
        foreach (var key in liste)
        {
            namen.Add(key.Name);
        }
        Assert.That(namen.Count(name => name == "factory"), Is.EqualTo(2));
        Assert.That(liste.Anzahl, Is.EqualTo(21));
    }

    [Test]
    public async Task Wenn_Zeile_oder_Benutzer_widerrufen_bzw_geloescht_sind_dann_entscheidet_die_Suche_je_Zustand_richtig()
    {
        await using var welt = await WeltAsync();
        var aktiv = await welt.LegeKeyAnAsync(welt.Mi, "aktiv");
        var widerrufen = await welt.LegeKeyAnAsync(welt.Mi, "widerrufen");
        var vonGeloeschtem = await welt.LegeKeyAnAsync(welt.Jb, "geloescht");
        var beides = await welt.LegeKeyAnAsync(welt.Jb, "beides");
        await welt.Repository.WiderrufeEinenAsync(welt.Mi, widerrufen.Eintrag.Id, Erster, Ct);
        await welt.Repository.WiderrufeEinenAsync(welt.Jb, beides.Eintrag.Id, Erster, Ct);
        await Datenbank.FuehreAusAsync(welt.Testdb.Verbindungszeichenfolge,
            $"UPDATE dbo.Benutzer SET GeloeschtAm = SYSDATETIMEOFFSET() WHERE Id = {welt.Jb}");

        var ergebnis = new[]
        {
            (await welt.Repository.FindeBenutzerZumKeyAsync(aktiv.Hash, Ct))?.IstWiderrufen,
            (await welt.Repository.FindeBenutzerZumKeyAsync(widerrufen.Hash, Ct))?.IstWiderrufen,
            (await welt.Repository.FindeBenutzerZumKeyAsync(vonGeloeschtem.Hash, Ct))?.IstWiderrufen,
            (await welt.Repository.FindeBenutzerZumKeyAsync(beides.Hash, Ct))?.IstWiderrufen
        };

        Assert.That(ergebnis, Is.EqualTo(new bool?[] { false, true, null, null }));
    }

    private static async Task<Welt> WeltAsync()
    {
        var datenbank = await Testdatenbank.AnlegenAsync();
        try
        {
            await new MigrationenEinspielen().EinspielenAsync(datenbank.Verbindungszeichenfolge, Erster, Ct);
            var mi = await LegeBenutzerAnAsync(datenbank, "mi");
            var jb = await LegeBenutzerAnAsync(datenbank, "jb");
            return new Welt(datenbank, new ApiKeyRepository(datenbank.Verbindungszeichenfolge), mi, jb);
        }
        catch
        {
            await datenbank.DisposeAsync();
            throw;
        }
    }

    private static async Task<int> LegeBenutzerAnAsync(Testdatenbank datenbank, string kuerzel)
    {
        await Datenbank.FuehreAusAsync(datenbank.Verbindungszeichenfolge, $"""
            INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm)
                 VALUES (N'{kuerzel}', N'Person {kuerzel}', 1, SYSDATETIMEOFFSET());

            INSERT INTO dbo.Benutzer (PersonId, Anmeldename, PasswortHash, IstSuperadmin, MussPasswortAendern, AngelegtAm)
                 VALUES (SCOPE_IDENTITY(), N'{kuerzel}', 'Test-Hash', 0, 0, SYSDATETIMEOFFSET());
            """);
        return (int)(await Datenbank.LiesWertAsync(datenbank.Verbindungszeichenfolge, $"SELECT Id FROM dbo.Benutzer WHERE Anmeldename = N'{kuerzel}'"))!;
    }

    private static (Keyeintrag Eintrag, string Hash) Neu(string name)
    {
        var eintrag = new Keyeintrag(Guid.NewGuid(), name, Erster, null);
        var wert = Schluesselwert.StelleAus(new Zufall().Bytes(Schluesselwert.ZufallInByte));
        return (eintrag, Schluesselwert.HashVon(wert));
    }

    private sealed class Welt(Testdatenbank datenbank, ApiKeyRepository repository, int mi, int jb) : IAsyncDisposable
    {
        public Testdatenbank Testdb => datenbank;

        public ApiKeyRepository Repository => repository;

        public int Mi => mi;

        public int Jb => jb;

        public async Task<(Keyeintrag Eintrag, string Hash)> LegeKeyAnAsync(int benutzerId, string name)
        {
            var key = Neu(name);
            var ausgang = await repository.LegeAnAsync(benutzerId, key.Eintrag, key.Hash, Ct);
            Assert.That(ausgang, Is.EqualTo(Keyanlegeausgang.Angelegt));
            return key;
        }

        public async Task<DateTimeOffset?> WiderrufenAmAsync(Guid keyId)
        {
            foreach (var benutzerId in new[] { mi, jb })
            {
                foreach (var key in await repository.LiesEigeneAsync(benutzerId, Ct))
                {
                    if (key.Id == keyId)
                    {
                        return key.WiderrufenAm;
                    }
                }
            }

            throw new InvalidOperationException("Key nicht gefunden.");
        }

        public async Task WarteBisEineAbfrageBlockiertIstAsync()
        {
            var frist = DateTime.UtcNow.AddSeconds(15);
            while (DateTime.UtcNow < frist)
            {
                var blockierte = await Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge,
                    "SELECT COUNT(*) FROM sys.dm_exec_requests WHERE blocking_session_id <> 0 AND database_id = DB_ID()");
                if (blockierte > 0)
                {
                    return;
                }

                await Task.Delay(20, Ct);
            }

            Assert.Fail("Keine blockierte Abfrage in der Test-Datenbank innerhalb von 15 s.");
        }

        public ValueTask DisposeAsync() => datenbank.DisposeAsync();
    }
}
