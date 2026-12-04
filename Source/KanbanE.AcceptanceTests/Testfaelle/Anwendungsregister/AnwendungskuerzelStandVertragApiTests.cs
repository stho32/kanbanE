using System.Collections.Immutable;
using System.Text;
using KanbanE.AcceptanceTests.Testsprache.Anwendungsregister;
using KanbanE.AcceptanceTests.Testsprache.Personen;
using KanbanE.AcceptanceTests.Treiber;
using static KanbanE.AcceptanceTests.Testsprache.Anwendungsregister.Registerpflege;

namespace KanbanE.AcceptanceTests.Testfaelle.Anwendungsregister;

// B0828 (Angriffsmatrix I0201 G1–G9, G30): der Vertrag des Stands ist für Anwendungen derselbe wie für Personen — dieselben Angaben aus
// Standvertrag, derselbe Aufbau der Proben (Kreuzprodukt, jede Form roh, Reihenfolge, Gestalt der 412, Äquivalenz, Nicht-Superadmin, Protokoll).
[TestFixture, Category("Akzeptanz")]
public sealed class AnwendungskuerzelStandVertragApiTests
{
    private const string Ausgetauscht = """{"fehler":"anwendung.ausgetauscht"}""";
    private static readonly Anwendungszeile Fuenf = new("5", "Fünf", null);
    private static readonly Anwendungszeile Lang = new("kdabcdef", "kanbanD lang", null);

    [Test]
    public async Task G1_G5_Wenn_Folgen_und_Wechsel_antworten_dann_nennt_nur_die_Folgen_mit_200_den_Stand_der_Anwendung_und_nie_ein_Rumpf()
    {
        await using var register = await GegebenVierAnwendungenAsync();
        var staende = new Dictionary<string, string>();
        foreach (var kuerzel in Kuerzel)
        {
            staende[kuerzel] = await register.LiesStandDerWarnungAsync(kuerzel, "x1");
            Assert.That(staende[kuerzel], Is.EqualTo($"\"anwendung-{await register.AnwendungIdAsync(kuerzel)}\""), "der Stand nennt die Id");
        }

        Assert.That(staende.Values.Distinct().Count(), Is.EqualTo(staende.Count), "paarweise verschieden");
        var mi = await register.MeldeMiAnAsync();
        var abweisungen = new List<Rohantwort>
        {
            await register.SendeRohAsync("PUT", "/api/anwendungen/kd/kuerzel", register.CookieDesSuperadmins, Bestaetigt("KX"), false, $"If-Match: {staende["kd"]}"),
            await register.SendeRohAsync("PUT", "/api/anwendungen/kd/kuerzel", mi, Bestaetigt("x1"), false, $"If-Match: {staende["kd"]}"),
            await register.SendeRohAsync("PUT", "/api/anwendungen/zz/kuerzel", register.CookieDesSuperadmins, Bestaetigt("x1"), false, $"If-Match: {staende["kd"]}"),
            await register.SendeRohAsync("PUT", "/api/anwendungen/kd/kuerzel", register.CookieDesSuperadmins, Bestaetigt("gw"), false, $"If-Match: {staende["kd"]}"),
            await register.SendeRohAsync("PUT", "/api/anwendungen/kd/kuerzel", register.CookieDesSuperadmins, Bestaetigt("x1"), false, $"If-Match: {staende["gw"]}"),
            await register.SendeRohAsync("PUT", "/api/anwendungen/kd/kuerzel", register.CookieDesSuperadmins, new string(' ', 16385), false, $"If-Match: {staende["kd"]}"),
            await register.SendeRohAsync("PUT", "/api/anwendungen/kd/kuerzel", register.CookieDesSuperadmins, Bestaetigt("x1"), false, $"If-Match: {staende["kd"]}",
                "Content-Type: text/plain")
        };
        foreach (var (ziel, neu, cookie, status) in new[]
        {
            ("kd", "KX", register.CookieDesSuperadmins, 400), ("kd", "x1", mi, 403), ("zz", "x1", register.CookieDesSuperadmins, 404), ("kd", "gw", register.CookieDesSuperadmins, 409)
        })
        {
            var folgen = await register.SendeRohAsync("GET", $"/api/anwendungen/{ziel}/kuerzel-folgen?neu={neu}", cookie, null, false);
            Assert.That(folgen.Status, Is.EqualTo(status));
            abweisungen.Add(folgen);
        }

        Assert.That(abweisungen.Take(7).Select(antwort => antwort.Status), Is.EqualTo(new[] { 400, 403, 404, 409, 412, 413, 415 }));
        foreach (var antwort in abweisungen)
        {
            Assert.That(antwort.Kopfzeilen, Has.None.StartWith("etag:"), antwort.Status.ToString());
            Assert.That(Encoding.UTF8.GetString(antwort.Koerper), Does.Not.Contain("anwendung-"), antwort.Status.ToString());
        }

        var gelungen = await register.SendeRohAsync("PUT", "/api/anwendungen/kd/kuerzel", register.CookieDesSuperadmins, Bestaetigt("x1"), false, $"If-Match: {staende["kd"]}");
        Assert.That(gelungen.Status, Is.EqualTo(200));
        Assert.That(gelungen.Kopfzeilen, Has.None.StartWith("etag:"));
    }

    [Test]
    public async Task G2_Wenn_die_Bestaetigung_den_Stand_einer_anderen_Anwendung_nennt_dann_412_fuer_jedes_Paar_und_nichts_ist_geschrieben()
    {
        await using var register = await GegebenVierAnwendungenAsync();
        var staende = new Dictionary<string, string>();
        foreach (var kuerzel in Kuerzel)
        {
            staende[kuerzel] = await register.LiesStandDerWarnungAsync(kuerzel, "x1");
        }

        var vorher = await register.StandAsync();
        var antworten = new List<Rohantwort>();
        foreach (var ziel in Kuerzel)
        {
            foreach (var fremd in Kuerzel.Where(andere => andere != ziel))
            {
                var antwort = await register.SendeRohAsync("PUT", $"/api/anwendungen/{ziel}/kuerzel", register.CookieDesSuperadmins, Bestaetigt("x1"), false,
                    $"If-Match: {staende[fremd]}");

                Assert.That((antwort.Status, Encoding.UTF8.GetString(antwort.Koerper)), Is.EqualTo((412, Ausgetauscht)), $"{ziel} mit dem Stand von {fremd}");
                antworten.Add(antwort);
            }
        }

        await register.ErwarteStandUnveraendertAsync(vorher);
        PruefeGestaltDer412(antworten);
        foreach (var ziel in Kuerzel)
        {
            var eigen = await register.SendeRohAsync("PUT", $"/api/anwendungen/{ziel}/kuerzel", register.CookieDesSuperadmins, Bestaetigt($"{ziel[..1]}z{ziel.Length}"), false,
                $"If-Match: {staende[ziel]}");

            Assert.That(eigen.Status, Is.EqualTo(200), $"Kontrolle: {ziel} mit dem eigenen Stand");
        }
    }

    [Test]
    public async Task G3_G4_Wenn_der_If_Match_unlesbar_oder_falsch_geformt_ist_dann_412_nie_500_und_nichts_geschrieben()
    {
        await using var register = await GegebenVierAnwendungenAsync();
        var stand = await register.LiesStandDerWarnungAsync("kd", "kx");
        var id = await register.AnwendungIdAsync("kd");
        var andereId = await register.AnwendungIdAsync("gw");
        var vorher = await register.StandAsync();
        var antworten = new List<Rohantwort>();
        var angaben = Standvertrag.UnlesbareAngaben("anwendung", id, "person").Concat(Standvertrag.Listen("anwendung", id, andereId))
            .Concat(["\"anwendung-" + new string('1', 1000) + "\"", "\"anwendung-" + new string('1', 16 * 1024) + "\"", Standvertrag.UeberlangeAngabe("anwendung")]).ToArray();

        foreach (var angabe in angaben)
        {
            var antwort = await register.SendeRohAsync("PUT", "/api/anwendungen/kd/kuerzel", register.CookieDesSuperadmins, Bestaetigt("kx"), true, $"If-Match: {angabe}");

            Assert.That(antwort.Status, Is.Not.EqualTo(500).And.Not.EqualTo(200), $"If-Match: {Kurz(angabe)}");
            Assert.That(Standvertrag.ErlaubteStatus(angabe), Does.Contain(antwort.Status), $"If-Match: {Kurz(angabe)} ({angabe.Length} Zeichen)");
            if (antwort.Status == 412)
            {
                antworten.Add(antwort);
            }
        }

        foreach (var kopf in Standvertrag.ZweiKoepfe("anwendung", id, andereId))
        {
            var zweiKoepfe = await register.SendeRohAsync("PUT", "/api/anwendungen/kd/kuerzel", register.CookieDesSuperadmins, Bestaetigt("kx"), false, kopf);

            Assert.That((zweiKoepfe.Status, Encoding.UTF8.GetString(zweiKoepfe.Koerper)), Is.EqualTo((412, Ausgetauscht)), string.Join(" / ", kopf));
            antworten.Add(zweiKoepfe);
        }

        var ohneWert = await register.SendeRohAsync("PUT", "/api/anwendungen/kd/kuerzel", register.CookieDesSuperadmins, Bestaetigt("kx"), false, "If-Match:");
        Assert.That((ohneWert.Status, Encoding.UTF8.GetString(ohneWert.Koerper)), Is.EqualTo((412, Ausgetauscht)), "ohne Wert heißt: der Aufrufer wollte binden");
        antworten.Add(ohneWert);
        await register.ErwarteStandUnveraendertAsync(vorher);
        PruefeGestaltDer412(antworten);
        var kleinerName = await register.SendeRohAsync("PUT", "/api/anwendungen/gw/kuerzel", register.CookieDesSuperadmins, Bestaetigt("gx"), false,
            $"if-match: \"anwendung-{andereId}\"");
        Assert.That(kleinerName.Status, Is.EqualTo(200), "der Kopfname zählt ohne Groß und Klein");
        Assert.That((await register.SendeRohAsync("PUT", "/api/anwendungen/kd/kuerzel", register.CookieDesSuperadmins, Bestaetigt("kx"), false, $"If-Match: {stand}")).Status,
            Is.EqualTo(200), "Kontrolle: der eigene Stand gelingt");
    }

    [Test]
    public async Task G6_Wenn_der_Stand_fremd_ist_und_ein_zweiter_Fehler_vorliegt_dann_gilt_die_Reihenfolge_und_mit_eigenem_Stand_das_uebrige()
    {
        await using var register = await GegebenVierAnwendungenAsync();
        var mi = await register.MeldeMiAnAsync();
        var fremd = await register.LiesStandDerWarnungAsync("gw", "x1");
        var eigen = await register.LiesStandDerWarnungAsync("kd", "x1");
        await register.WechsleKuerzelAsync(Fuenf, "fu");
        var vorher = await register.StandAsync();
        var zeilen = new (string Name, string Pfad, string Koerper, string? Cookie, string[] Koepfe, int FremdStatus, string FremdCode, int EigenStatus, string EigenCode)[]
        {
            ("ohne Anmeldung", "kd", Bestaetigt("x1"), null, [], 401, "anmeldung.erforderlich", 401, "anmeldung.erforderlich"),
            ("ohne Recht", "kd", Bestaetigt("x1"), mi, [], 403, "recht.fehlt", 403, "recht.fehlt"),
            ("fremde Herkunft", "kd", Bestaetigt("x1"), register.CookieDesSuperadmins, ["Origin: https://boese.example"], 403, "herkunft.unzulaessig", 403, "herkunft.unzulaessig"),
            ("Inhaltstyp", "kd", Bestaetigt("x1"), register.CookieDesSuperadmins, ["Content-Type: text/plain"], 415, "anfrage.kein-json", 415, "anfrage.kein-json"),
            ("Größe", "kd", new string(' ', 16385), register.CookieDesSuperadmins, [], 413, "anfrage.zu-gross", 413, "anfrage.zu-gross"),
            ("Typ falsch", "kd", """{"neu":5,"bestaetigt":true}""", register.CookieDesSuperadmins, [], 400, "anfrage.ungueltig", 400, "anfrage.ungueltig"),
            ("unbekannt", "zz", Bestaetigt("x1"), register.CookieDesSuperadmins, [], 404, "anwendung.unbekannt", 404, "anwendung.unbekannt"),
            ("Großbuchstaben", "KD", Bestaetigt("x1"), register.CookieDesSuperadmins, [], 404, "anwendung.unbekannt", 404, "anwendung.unbekannt"),
            ("Leerzeichen", "kd%20", Bestaetigt("x1"), register.CookieDesSuperadmins, [], 404, "anwendung.unbekannt", 404, "anwendung.unbekannt"),
            ("abgelöstes Kürzel", "5", Bestaetigt("x1"), register.CookieDesSuperadmins, [], 404, "anwendung.unbekannt", 404, "anwendung.unbekannt"),
            ("neu ungültig", "kd", Bestaetigt("KX"), register.CookieDesSuperadmins, [], 412, "anwendung.ausgetauscht", 400, "anwendung.kuerzel-ungueltig"),
            ("neu unverändert", "kd", Bestaetigt("kd"), register.CookieDesSuperadmins, [], 412, "anwendung.ausgetauscht", 400, "kuerzel.unveraendert"),
            ("neu vergeben", "kd", Bestaetigt("gw"), register.CookieDesSuperadmins, [], 412, "anwendung.ausgetauscht", 409, "anwendung.kuerzel-vergeben"),
            ("neu früher vergeben", "kd", Bestaetigt("5"), register.CookieDesSuperadmins, [], 412, "anwendung.ausgetauscht", 409, "anwendung.kuerzel-vergeben"),
            ("unbestätigt", "kd", """{"neu":"x1"}""", register.CookieDesSuperadmins, [], 412, "anwendung.ausgetauscht", 400, "kuerzel.unbestaetigt")
        };

        foreach (var (name, pfad, koerper, cookie, koepfe, fremdStatus, fremdCode, eigenStatus, eigenCode) in zeilen)
        {
            var mitFremdem = await register.SendeRohAsync("PUT", $"/api/anwendungen/{pfad}/kuerzel", cookie, koerper, false, [.. koepfe, $"If-Match: {fremd}"]);
            var mitEigenem = await register.SendeRohAsync("PUT", $"/api/anwendungen/{pfad}/kuerzel", cookie, koerper, false, [.. koepfe, $"If-Match: {eigen}"]);

            Assert.That((mitFremdem.Status, Fehlercode(mitFremdem)), Is.EqualTo((fremdStatus, fremdCode)), $"{name} mit fremdem Stand");
            Assert.That((mitEigenem.Status, Fehlercode(mitEigenem)), Is.EqualTo((eigenStatus, eigenCode)), $"{name} mit eigenem Stand");
        }

        await register.ErwarteStandUnveraendertAsync(vorher);
        var abgewiesen = await register.SendeRohAsync("PUT", "/api/anwendungen/kd/kuerzel", register.CookieDesSuperadmins, Bestaetigt("x1"), false, $"If-Match: {fremd}");
        Assert.That((abgewiesen.Status, Fehlercode(abgewiesen)), Is.EqualTo((412, "anwendung.ausgetauscht")), "alles in Ordnung außer dem Stand");
        var gelungen = await register.SendeRohAsync("PUT", "/api/anwendungen/kd/kuerzel", register.CookieDesSuperadmins, Bestaetigt("x1"), false, $"If-Match: {eigen}");
        Assert.That(gelungen.Status, Is.EqualTo(200), "Kontrolle: mit dem eigenen Stand schreibt der Weg");
    }

    [Test]
    public async Task G7_Wenn_ein_Nicht_Superadmin_mit_richtigem_fremdem_oder_ohne_Stand_sendet_dann_sind_die_Antworten_byte_gleich()
    {
        await using var register = await GegebenVierAnwendungenAsync();
        var mi = await register.MeldeMiAnAsync();
        var key = await register.HoleKeyAsync();
        var richtig = await register.LiesStandDerWarnungAsync("kd", "x1");
        var fremd = await register.LiesStandDerWarnungAsync("gw", "x1");
        var vorher = await register.StandAsync();

        foreach (var (name, cookie, koepfe) in new (string, string?, string[])[] { ("mi", mi, []), ("Key", null, [$"Authorization: {key}"]) })
        {
            var antworten = new List<Rohantwort>();
            foreach (var stand in new[] { richtig, fremd, null })
            {
                string[] kopf = stand is null ? koepfe : [.. koepfe, $"If-Match: {stand}"];
                antworten.Add(await register.SendeRohAsync("PUT", "/api/anwendungen/kd/kuerzel", cookie, Bestaetigt("x1"), false, kopf));
            }

            Assert.That(antworten[0].Status, Is.EqualTo(403), name);
            Assert.That(antworten.Select(antwort => $"{antwort.Status}\n{string.Join('\n', antwort.VergleichbareKopfzeilen)}\n{Convert.ToHexString(antwort.Koerper)}").Distinct().Count(),
                Is.EqualTo(1), $"{name}: der Stand verrät einem Nicht-Superadmin nichts");
        }

        await register.ErwarteStandUnveraendertAsync(vorher);
    }

    [Test]
    public async Task G9_Wenn_derselbe_Wechsel_mit_und_ohne_richtigen_Stand_gesendet_wird_dann_sind_Antwort_und_Zustand_gleich()
    {
        await using var register = await GegebenVierAnwendungenAsync();
        var mi = await register.MeldeMiAnAsync();
        var stand = await register.LiesStandDerWarnungAsync("kd", "x1");
        var zeilen = new (string Name, string Pfad, string Koerper, string? Cookie)[]
        {
            ("unbekannt", "zz", Bestaetigt("x1"), register.CookieDesSuperadmins), ("Großbuchstaben", "KD", Bestaetigt("x1"), register.CookieDesSuperadmins),
            ("neu ungültig", "kd", Bestaetigt("KX"), register.CookieDesSuperadmins), ("neu unverändert", "kd", Bestaetigt("kd"), register.CookieDesSuperadmins),
            ("neu vergeben", "kd", Bestaetigt("gw"), register.CookieDesSuperadmins), ("unbestätigt", "kd", """{"neu":"x1"}""", register.CookieDesSuperadmins),
            ("Typ falsch", "kd", """{"neu":5,"bestaetigt":true}""", register.CookieDesSuperadmins), ("ohne Recht", "kd", Bestaetigt("x1"), mi),
            ("ohne Anmeldung", "kd", Bestaetigt("x1"), null), ("zu groß", "kd", new string(' ', 16385), register.CookieDesSuperadmins)
        };

        foreach (var (name, pfad, koerper, cookie) in zeilen)
        {
            var vorher = await register.StandAsync();
            var ohne = await register.SendeRohAsync("PUT", $"/api/anwendungen/{pfad}/kuerzel", cookie, koerper, false);
            var mit = await register.SendeRohAsync("PUT", $"/api/anwendungen/{pfad}/kuerzel", cookie, koerper, false, $"If-Match: {stand}");

            Assert.That((mit.Status, Encoding.UTF8.GetString(mit.Koerper)), Is.EqualTo((ohne.Status, Encoding.UTF8.GetString(ohne.Koerper))), name);
            Assert.That(mit.VergleichbareKopfzeilen, Is.EqualTo(ohne.VergleichbareKopfzeilen), name);
            Assert.That(ohne.Status, Is.Not.EqualTo(200).And.Not.EqualTo(412), $"{name}: die Zeile misst den Stand nicht, wenn sie schon ohne ihn scheitert");
            await register.ErwarteStandUnveraendertAsync(vorher);
        }

        var ohneStand = await register.SendeRohAsync("PUT", "/api/anwendungen/gw/kuerzel", register.CookieDesSuperadmins, Bestaetigt("gx"), false);
        var mitStand = await register.SendeRohAsync("PUT", "/api/anwendungen/kd/kuerzel", register.CookieDesSuperadmins, Bestaetigt("kx"), false, $"If-Match: {stand}");
        Assert.That((ohneStand.Status, mitStand.Status), Is.EqualTo((200, 200)));
        Assert.That(Encoding.UTF8.GetString(mitStand.Koerper).Length, Is.GreaterThan(0));
    }

    [Test]
    public async Task G9_Wenn_jede_Matrixzeile_in_zwei_gleichen_Welten_ohne_und_mit_eigenem_Stand_gesendet_wird_dann_sind_Status_Rumpf_und_Zustand_gleich()
    {
        await using var registerOhne = await GegebenVierAnwendungenAsync();
        await using var registerMit = await GegebenVierAnwendungenAsync();
        var ohne = await Anwendungswelt.GegebenAsync(registerOhne);
        var mit = await Anwendungswelt.GegebenAsync(registerMit);

        await Standaequivalenz.PruefeAsync(ohne, mit, ZeilenDerMatrix());
    }

    [Test]
    public async Task G30_Wenn_eine_Marke_als_Stand_gesendet_wird_dann_steht_weder_Marke_noch_Stand_im_Protokoll()
    {
        const string marke = "Marke228x";
        await using var register = await GegebenVierAnwendungenAsync();
        var stand = await register.LiesStandDerWarnungAsync("kd", "x1");

        var alsStand = await register.SendeRohAsync("PUT", "/api/anwendungen/kd/kuerzel", register.CookieDesSuperadmins, Bestaetigt("x1"), false, $"If-Match: {marke}");
        var inAnfuehrung = await register.SendeRohAsync("PUT", "/api/anwendungen/kd/kuerzel", register.CookieDesSuperadmins, Bestaetigt("x1"), false, $"If-Match: \"{marke}\"");
        var alsPfad = await register.SendeRohAsync("PUT", $"/api/anwendungen/{marke}/kuerzel", register.CookieDesSuperadmins, Bestaetigt("x1"), false, $"If-Match: {stand}");
        var gelungen = await register.SendeRohAsync("PUT", "/api/anwendungen/kd/kuerzel", register.CookieDesSuperadmins, Bestaetigt("x1"), false, $"If-Match: {stand}");

        Assert.That((alsStand.Status, inAnfuehrung.Status, alsPfad.Status, gelungen.Status), Is.EqualTo((412, 412, 404, 200)), "die Marke erreicht den Weg");
        Assert.That(await register.ProtokollenthaeltAbweisungenAsync(3), Is.True);
        var zeilen = register.Konsolenausgabe();
        Assert.That(zeilen.Where(zeile => zeile.Contains(marke, StringComparison.Ordinal)), Is.Empty, "weder Marke noch Stand im Protokoll");
        Assert.That(zeilen.Any(zeile => zeile.Contains("anwendung-", StringComparison.Ordinal)), Is.False);
        Assert.That(zeilen.Any(zeile => zeile.Contains("anwendung.kuerzel-geaendert", StringComparison.Ordinal) && zeile.Contains("anwendungId=", StringComparison.Ordinal)), Is.True);
    }

    // Angriffsmatrix I0201 G9: die Zeilen der Tabellen A, P, N, F, R und Z mit Wechsel, dazu die Erfolgsfälle desselben Ziels.
    private static List<Wechselzeile> ZeilenDerMatrix()
    {
        var zeilen = Standaequivalenz.GemeinsameZeilen("kd", "kx", "kx", "gw", "zz");

        void Fuege(string name, string ziel, string pfad, string koerper, int status) =>
            zeilen.Add(new Wechselzeile(name, ziel, pfad, koerper, Wechselakteur.Superadmin, [], status));

        Fuege("P7: die Id der Anwendung als Pfad", "kd", "3", Bestaetigt("kx"), 404);
        Fuege("P7: die Id einer anderen Anwendung als Pfad", "kd", "2", Bestaetigt("kx"), 404);
        foreach (var zusatz in new[] { "\"name\":\"X\"", "\"repository\":\"y\"", "\"id\":1", "\"kuerzel\":\"gw\"" })
        {
            Fuege($"N6: Massenzuweisung {zusatz}", "kd", "kd", "{\"neu\":\"kx\",\"bestaetigt\":true," + zusatz + "}", 400);
        }

        Fuege("Wechsel gelingt", "kd", "kd", Bestaetigt("kx"), 200);
        Fuege("F1: eine andere Anwendung nimmt das abgelöste Kürzel", "gw", "gw", Bestaetigt("kd"), 409);
        Fuege("F2: Rückkehr zum abgelösten Kürzel", "kd", "kx", Bestaetigt("kd"), 409);
        Fuege("P8: das abgelöste Kürzel im Pfad", "kd", "kd", Bestaetigt("ky"), 404);
        Fuege("zweiter Wechsel derselben Anwendung", "kd", "kx", Bestaetigt("ky"), 200);
        Fuege("F2: Rückkehr zum ersten abgelösten Kürzel", "kd", "ky", Bestaetigt("kd"), 409);
        Fuege("F2: Rückkehr zum zweiten abgelösten Kürzel", "kd", "ky", Bestaetigt("kx"), 409);
        Fuege("Ziffernkürzel gelingt", "5", "5", Bestaetigt("fu"), 200);
        Fuege("langes Kürzel gelingt", "kdabcdef", "kdabcdef", Bestaetigt("lang2"), 200);
        return zeilen;
    }

    private sealed class Anwendungswelt : IWechselwelt
    {
        private readonly Registerpflege _register;
        private readonly string _mi;
        private readonly string _key;
        private readonly ImmutableDictionary<string, string> _staende;

        private Anwendungswelt(Registerpflege register, string mi, string key, ImmutableDictionary<string, string> staende)
        {
            _register = register;
            _mi = mi;
            _key = key;
            _staende = staende;
        }

        public static async Task<Anwendungswelt> GegebenAsync(Registerpflege register)
        {
            var mi = await register.MeldeMiAnAsync();
            var key = await register.HoleKeyAsync();
            var staende = ImmutableDictionary.CreateBuilder<string, string>();
            foreach (var kuerzel in Kuerzel)
            {
                staende[kuerzel] = await register.LiesStandDerWarnungAsync(kuerzel, "x1");
            }

            return new Anwendungswelt(register, mi, key, staende.ToImmutable());
        }

        public string StandVon(string ziel) => _staende[ziel];

        public Task<Rohantwort> WechselAsync(Wechselzeile zeile, string? stand)
        {
            var koepfe = new List<string>(zeile.Koepfe);
            if (stand is not null)
            {
                koepfe.Add($"If-Match: {stand}");
            }

            string? cookie = zeile.Akteur switch
            {
                Wechselakteur.Superadmin => _register.CookieDesSuperadmins,
                Wechselakteur.Mi => _mi,
                _ => null
            };
            if (zeile.Akteur == Wechselakteur.Key)
            {
                koepfe.Add($"Authorization: {_key}");
            }

            return _register.SendeRohAsync("PUT", $"/api/anwendungen/{zeile.Pfad}/kuerzel", cookie, zeile.Koerper, false, [.. koepfe]);
        }

        public async Task<string> GestaltAsync()
        {
            var register = string.Join(';', (await _register.RegisterzeilenAsync()).Select(zeile => $"{zeile.Kuerzel}:{zeile.AnwendungId}:{zeile.IstAbgeloest}"));
            var zeilenzahlen = string.Join(';', (await _register.StandAsync()).Select(tabelle => $"{tabelle.Key}={ZeilenzahlAus(tabelle.Value)}"));
            return $"{register}\n{zeilenzahlen}";
        }

        public async Task<string> ExakterZustandAsync() => string.Join(';', (await _register.StandAsync()).Select(tabelle => $"{tabelle.Key}={tabelle.Value}"));

        private static int ZeilenzahlAus(string json)
        {
            using var dokument = System.Text.Json.JsonDocument.Parse(json);
            return dokument.RootElement.GetArrayLength();
        }
    }

    private static readonly ImmutableArray<string> Kuerzel = ["gw", "5", "kd", "kdabcdef"];

    private static async Task<Registerpflege> GegebenVierAnwendungenAsync()
    {
        var register = await GegebenEingerichteteInstanzAsync();
        try
        {
            foreach (var anwendung in new[] { Gitreview, Fuenf, KanbanD, Lang })
            {
                await register.TrageEinAsync(anwendung);
            }

            return register;
        }
        catch
        {
            await register.DisposeAsync();
            throw;
        }
    }

    private static string Bestaetigt(string neu) => KuerzelApi.Bestaetigt(neu);

    private static string Fehlercode(Rohantwort antwort)
    {
        using var dokument = System.Text.Json.JsonDocument.Parse(antwort.Koerper);
        return dokument.RootElement.TryGetProperty("fehler", out var fehler) ? fehler.GetString() ?? "" : "";
    }

    private static string Kurz(string wert) => wert.Length > 40 ? wert[..40] + "…" : wert;

    private static void PruefeGestaltDer412(IReadOnlyList<Rohantwort> antworten)
    {
        Assert.That(antworten, Is.Not.Empty);
        foreach (var antwort in antworten)
        {
            Assert.That(antwort.Status, Is.EqualTo(412));
            Assert.That(Encoding.UTF8.GetString(antwort.Koerper), Is.EqualTo(Ausgetauscht));
            Assert.That(antwort.Kopfzeilen, Has.Some.EqualTo("cache-control: no-store"));
            Assert.That(antwort.Kopfzeilen, Has.Some.EqualTo("x-content-type-options: nosniff"));
            Assert.That(antwort.Kopfzeilen, Has.None.StartWith("etag:").And.None.StartWith("location:").And.None.StartWith("access-control-allow"));
        }

        Assert.That(antworten.Select(antwort => string.Join('\n', antwort.VergleichbareKopfzeilen) + Convert.ToHexString(antwort.Koerper)).Distinct().Count(),
            Is.EqualTo(1), "byte-gleich über alle Ursachen: kein Orakel, ob der Stand fremd, unlesbar oder die Anwendung ausgetauscht war");
    }
}
