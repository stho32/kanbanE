using System.Globalization;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Keys;

// R00161 (I0047, F0138, B1692, B1693): Ströme je Benutzer mit Reserve — höchstens 10 gesamt, davon über Keys höchstens 7; die Sitzung behält mindestens 3.
// Der Zugang der Anfrage entscheidet, nie der Wer-Kopf. Angriffsmatrix-I0047 S1–S9, S12–S14.
internal sealed partial class KeyAufrufe
{
    private const string StromAbweisung = """{"fehler":"strom.zu-viele"}""";

    private Task<Stromoeffnung> OeffneStromMitWerAsync(string? bearer, string? cookie, string? wer) =>
        Instanz.OeffneStromAsync(StromPfad, cookie, bearer, Stromfrist, wer);

    private static void PruefeStromAbweisung(Stromoeffnung strom, string wofuer)
    {
        Assert.That((strom.Status, strom.Inhalt), Is.EqualTo((503, StromAbweisung)), wofuer);
        Assert.That(strom.Kopfzeilen, Does.Contain("retry-after: 2"), wofuer);
    }

    // S1, S2, S4, S5, S6, S13: sieben Key-Ströme (drei davon mit Wer-Kopf), die Sitzung bekommt die drei übrigen; Abbruch und Schließen geben den Platz des richtigen Zugangs frei.
    public async Task DannBleibenDreiStromplaetzeFuerDieSitzungFreiAsync()
    {
        await LegeAgentAnAsync("entw");
        var mi = await MiAsync();
        var a = await LegeBearerAnAsync("a", mi);
        var b = await LegeBearerAnAsync("b", mi);
        var offene = new List<Stromoeffnung>();
        try
        {
            string?[] wer = [null, "entw", "entw", null, null, "entw", null];
            for (var nummer = 0; nummer < 7; nummer++)
            {
                var strom = await OeffneStromMitWerAsync(nummer < 4 ? a : b, null, wer[nummer]);
                offene.Add(strom);
                Assert.That(strom.Status, Is.EqualTo(200), $"Key-Strom {nummer + 1} von 7 (Wer-Kopf {wer[nummer] ?? "ohne"} bleibt ein Key-Strom): {strom.Inhalt}");
            }

            using var achter = await OeffneStromAsync(Factory, null);
            PruefeStromAbweisung(achter, "der 8. Key-Strom");
            for (var nummer = 1; nummer <= 3; nummer++)
            {
                var sitzungsstrom = await OeffneStromAsync(null, mi);
                offene.Add(sitzungsstrom);
                Assert.That(sitzungsstrom.Status, Is.EqualTo(200), $"Sitzungsstrom {nummer} (der {7 + nummer}. gesamt): {sitzungsstrom.Inhalt}");
            }

            using var elfterMitSitzung = await OeffneStromAsync(null, mi);
            using var elfterMitKey = await OeffneStromAsync(Factory, null);
            PruefeStromAbweisung(elfterMitSitzung, "der 11. gesamt mit Sitzung");
            Assert.That((elfterMitKey.Status, elfterMitKey.Inhalt, OhneDatum(elfterMitKey.Kopfzeilen)),
                Is.EqualTo((elfterMitSitzung.Status, elfterMitSitzung.Inhalt, OhneDatum(elfterMitSitzung.Kopfzeilen))), "byte-gleich über beide Zugänge");
            Assert.That(achter.Inhalt, Is.EqualTo(elfterMitSitzung.Inhalt));

            offene[0].Dispose();
            offene.RemoveAt(0);
            Assert.That(await _welt.HatDerServerStroemeBeendetAsync(1), Is.True, "der Server hat den Platz freigegeben");
            var ersterNeuer = await OeffneStromAsync(a, null);
            offene.Add(ersterNeuer);
            Assert.That(ersterNeuer.Status, Is.EqualTo(200), "der erste neue Key-Strom nach dem Schließen");
            using var zweiterNeuer = await OeffneStromAsync(a, null);
            PruefeStromAbweisung(zweiterNeuer, "der zweite neue Key-Strom: die Zählung driftet nicht");

            await PruefeStromprotokollAsync();
        }
        finally
        {
            offene.ForEach(strom => strom.Dispose());
        }
    }

    // S13: die Zeile der Abweisung nennt Grund, Zugang und die Zahl der offenen Ströme — nur Zahlen und Kennungen.
    private async Task PruefeStromprotokollAsync()
    {
        Assert.That(await _welt.ProtokollEnthaeltAsync(zeile => zeile.Ereignis == "strom.abgewiesen" && zeile.Text("zugang") == "sitzung"), Is.True);
        var zeilen = Instanz.Konsolenprotokoll().Where(zeile => zeile.Ereignis == "strom.abgewiesen").ToList();
        Assert.That(zeilen.Select(zeile => zeile.Text("grund")), Is.All.EqualTo("strom.zu-viele"));
        var key = zeilen.Where(zeile => zeile.Text("zugang") == "key").ToList();
        var sitzung = zeilen.Where(zeile => zeile.Text("zugang") == "sitzung").ToList();
        Assert.That(key.Select(zeile => zeile.Zahl("offen")), Is.All.AnyOf(7, 10), "Key-Abweisungen bei 7 Key-Strömen bzw. 10 gesamt");
        Assert.That(sitzung.Select(zeile => zeile.Zahl("offen")), Is.All.EqualTo(10));
        Assert.That(key, Is.Not.Empty);
        Assert.That(sitzung, Is.Not.Empty);
    }

    // S6: hundert Key-Ströme werden geöffnet und vom Client abgebrochen; danach sind alle sieben Key-Plätze frei (kein Leck).
    public async Task DannGibtJederAbbruchDenKeyPlatzFreiAsync()
    {
        var a = await LegeBearerAnAsync("a", await MiAsync());
        for (var nummer = 1; nummer <= 100; nummer++)
        {
            using var strom = await OeffneStromAsync(a, null);
            Assert.That(strom.Status, Is.EqualTo(200), $"abgebrochener Strom {nummer}: {strom.Inhalt}");
        }

        Assert.That(await _welt.HatDerServerStroemeBeendetAsync(100), Is.True, "alle hundert Abbrüche sind beim Server angekommen");
        var offene = new List<Stromoeffnung>();
        try
        {
            for (var nummer = 1; nummer <= 7; nummer++)
            {
                offene.Add(await OeffneStromAsync(a, null));
                Assert.That(offene[^1].Status, Is.EqualTo(200), $"Key-Strom {nummer} von 7 nach hundert Abbrüchen");
            }
        }
        finally
        {
            offene.ForEach(strom => strom.Dispose());
        }
    }

    // S9: der Superadmin hat keine Ausnahme; sein Key hat dieselbe Grenze von sieben.
    public async Task DannGiltDieKeyGrenzeAuchFuerDenSuperadminAsync()
    {
        var offene = new List<Stromoeffnung>();
        try
        {
            for (var nummer = 1; nummer <= 7; nummer++)
            {
                offene.Add(await OeffneStromAsync(Admin, null));
                Assert.That(offene[^1].Status, Is.EqualTo(200), $"Key-Strom {nummer} von 7");
            }

            using var achter = await OeffneStromAsync(Admin, null);
            PruefeStromAbweisung(achter, "der 8. Key-Strom des Superadmin");
        }
        finally
        {
            offene.ForEach(strom => strom.Dispose());
        }
    }

    // S14: ein widerrufener Key beendet seine Ströme am Herzschlag, und der Platz genau dieses Zugangs wird frei — nicht der der Sitzung.
    public async Task DannGibtDerWiderrufDieKeyPlaetzeUndNichtDieDerSitzungFreiAsync()
    {
        var mi = await MiAsync();
        var a = await LegeBearerAnAsync("a", mi);
        var b = await LegeBearerAnAsync("b", mi);
        var offene = new List<Stromoeffnung>();
        var keystroemeVonB = new List<Stromoeffnung>();
        try
        {
            for (var nummer = 1; nummer <= 4; nummer++)
            {
                offene.Add(await OeffneStromAsync(a, null));
            }

            for (var nummer = 1; nummer <= 3; nummer++)
            {
                keystroemeVonB.Add(await OeffneStromAsync(b, null));
            }

            for (var nummer = 1; nummer <= 3; nummer++)
            {
                offene.Add(await OeffneStromAsync(null, mi));
            }

            Assert.That(offene.Concat(keystroemeVonB).Select(strom => strom.Status), Is.All.EqualTo(200), "7 Key- und 3 Sitzungsströme");
            await WiderrufeAsync("b");
            foreach (var strom in keystroemeVonB)
            {
                await LiesBisZumEndeAsync(strom);
            }

            Assert.That(await _welt.HatDerServerStroemeBeendetAsync(3), Is.True);
            for (var nummer = 1; nummer <= 3; nummer++)
            {
                var neu = await OeffneStromAsync(a, null);
                offene.Add(neu);
                Assert.That(neu.Status, Is.EqualTo(200), $"der freigegebene Key-Platz {nummer} von 3");
            }

            using var weitererKeyStrom = await OeffneStromAsync(a, null);
            PruefeStromAbweisung(weitererKeyStrom, "die Key-Grenze ist wieder erreicht");
            using var weitererSitzungsstrom = await OeffneStromAsync(null, mi);
            PruefeStromAbweisung(weitererSitzungsstrom, "die Sitzung hat keinen Platz dazubekommen");
        }
        finally
        {
            offene.ForEach(strom => strom.Dispose());
            keystroemeVonB.ForEach(strom => strom.Dispose());
        }
    }

    // S12: die Grenzen sind Einstellungen — drei gesamt, davon zwei über Keys.
    public async Task DannWirkenEingestellteStromgrenzenAsync()
    {
        var mi = await MiAsync();
        var offene = new List<Stromoeffnung>();
        try
        {
            for (var nummer = 1; nummer <= 2; nummer++)
            {
                offene.Add(await OeffneStromAsync(Factory, null));
                Assert.That(offene[^1].Status, Is.EqualTo(200), $"Key-Strom {nummer} von 2");
            }

            using var dritterKey = await OeffneStromAsync(Factory, null);
            PruefeStromAbweisung(dritterKey, "der 3. Key-Strom bei benutzer-key-stroeme 2");
            offene.Add(await OeffneStromAsync(null, mi));
            Assert.That(offene[^1].Status, Is.EqualTo(200), "der 3. gesamt über die Sitzung");
            using var vierter = await OeffneStromAsync(null, mi);
            PruefeStromAbweisung(vierter, "der 4. gesamt bei benutzer-stroeme 3");
        }
        finally
        {
            offene.ForEach(strom => strom.Dispose());
        }
    }
}
