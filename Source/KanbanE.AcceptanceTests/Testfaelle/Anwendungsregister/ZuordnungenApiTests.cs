using System.Text.Json;
using KanbanE.AcceptanceTests.Treiber;
using static KanbanE.AcceptanceTests.Testsprache.Anwendungsregister.Remotepflege;

namespace KanbanE.AcceptanceTests.Testfaelle.Anwendungsregister;

// B0664, B0665 (R00057 K1–K7; Angriffsmatrix I0202 A1–A8, B1–B3, L2–L5, W3, N1): Klon-Adresse lesen und Zuordnungen setzen über das echte Programm.
[TestFixture, Category("Akzeptanz")]
public sealed class ZuordnungenApiTests
{
    private static readonly Anwendungszeile Kd = new("kd", "kanbanD", "Marke-XY ssh://host/kanbanD");
    private static readonly Anwendungszeile Gw = new("gw", "gitreviewA", null);
    private static Zuordnungszeile[] BeideZuordnungen => [new("gitnas", "kanbanD.git", true), new("github", "kanbanD.git", false)];

    [Test]
    public async Task K1_K7_Wenn_ein_Agent_die_Anwendungen_liest_dann_nennt_kd_die_Klon_Adresse_und_die_Notiz_bleibt_ihm_verborgen()
    {
        await using var welt = await GegebenEingerichteteInstanzAsync();
        await welt.TrageEinAsync(Gitnas, Github);
        await welt.LegeAnwendungenAnAsync(Kd, Gw);
        await welt.SetzeZuordnungenAsync("kd", BeideZuordnungen);
        var mi = await welt.MeldeMiAnAsync();
        var key = await welt.GegebenEinKeyAsync(mi, "factory");

        var liste = await welt.Zuordnungen.ListeAsync(null, key);
        var einzeln = await welt.Zuordnungen.LiesAsync("kd", null, key);
        var ohneZuordnung = await welt.Zuordnungen.LiesAsync("gw", null, key);

        Assert.That((liste.Status, einzeln.Status, ohneZuordnung.Status), Is.EqualTo((200, 200, 200)), liste.Inhalt);
        using var dokument = JsonDocument.Parse(liste.Inhalt);
        var anwendungen = dokument.RootElement.GetProperty("anwendungen").EnumerateArray().ToArray();
        Assert.That(anwendungen.Select(anwendung => anwendung.GetProperty("kuerzel").GetString()), Is.EqualTo(new[] { "gw", "kd" }));
        var kd = anwendungen.Single(anwendung => anwendung.GetProperty("kuerzel").GetString() == "kd");
        Assert.That(kd.GetProperty("klonAdresse").GetString(), Is.EqualTo("ssh://gitnas/srv/git/kanbanD.git"));
        var zuordnungen = kd.GetProperty("remotes").EnumerateArray().Select(zuordnung =>
            (zuordnung.GetProperty("remote").GetString(), zuordnung.GetProperty("adresse").GetString(), zuordnung.GetProperty("klonenVon").GetBoolean()));
        Assert.That(zuordnungen, Is.EqualTo(new[]
        {
            ("github", "git@github.com:organisation/kanbanD.git", false), ("gitnas", "ssh://gitnas/srv/git/kanbanD.git", true)
        }), "nach Remote-Kürzel");
        var gw = anwendungen.Single(anwendung => anwendung.GetProperty("kuerzel").GetString() == "gw");
        Assert.That(gw.GetProperty("klonAdresse").ValueKind, Is.EqualTo(JsonValueKind.Null));
        Assert.That(gw.GetProperty("remotes").GetArrayLength(), Is.Zero);

        // K7 und L2/L3: Feldliste je Antwort an den Key, ohne repository; die Notiz steht nirgends
        foreach (var antwort in new[] { liste, einzeln, ohneZuordnung })
        {
            Assert.That(antwort.Inhalt, Does.Not.Contain("Marke-XY").And.Not.Contain("repository"), "L3: die Notiz bleibt dem Key verborgen");
            Assert.That(antwort.Kopfzeilen, Has.Some.EqualTo("cache-control: no-cache").IgnoreCase);
        }

        foreach (var anwendung in anwendungen.Append(JsonDocument.Parse(einzeln.Inhalt).RootElement))
        {
            Assert.That(anwendung.EnumerateObject().Select(feld => feld.Name), Is.EquivalentTo(new[] { "kuerzel", "name", "klonAdresse", "remotes" }), "L2");
            foreach (var zuordnung in anwendung.GetProperty("remotes").EnumerateArray())
            {
                Assert.That(zuordnung.EnumerateObject().Select(feld => feld.Name), Is.EquivalentTo(new[] { "remote", "pfad", "adresse", "klonenVon" }), "keine Ids");
            }
        }

        var vomSuperadmin = await welt.Zuordnungen.LiesAsync("kd", welt.Superadmin);
        using var sitzung = JsonDocument.Parse(vomSuperadmin.Inhalt);
        Assert.That(sitzung.RootElement.GetProperty("repository").GetString(), Is.EqualTo(Kd.Repository), "Positivkontrolle: mit Sitzung steht die Notiz da");
        Assert.That(sitzung.RootElement.GetProperty("klonAdresse").GetString(), Is.EqualTo("ssh://gitnas/srv/git/kanbanD.git"));
        var keyDesSuperadmins = await welt.GegebenEinKeyAsync(welt.Superadmin, "matrixprobe");
        Assert.That((await welt.Zuordnungen.LiesAsync("kd", null, keyDesSuperadmins)).Inhalt, Is.EqualTo(einzeln.Inhalt), "L4: für jeden Key dieselbe Sicht");
        await welt.ErwarteAbweisungAsync(await welt.Zuordnungen.LiesAsync("xx", null, key), 404, "anwendung.unbekannt");
        await welt.ErwarteAbweisungAsync(await welt.Zuordnungen.LiesAsync("KD", null, key), 400, "anwendung.kuerzel-ungueltig");
        await welt.ErwarteAbweisungAsync(await welt.Zuordnungen.LiesAsync("kd%20", null, key), 400, "anwendung.kuerzel-ungueltig");
        await welt.ErwarteAbweisungAsync(await welt.Zuordnungen.LiesAsync("xx", welt.Superadmin), 404, "anwendung.unbekannt", "L5: mit Sitzung genauso");
    }

    [Test]
    public async Task K1_Wenn_ein_Key_alle_Wege_unter_anwendungen_und_git_remotes_abtastet_dann_liest_er_jedes_Lesen_ausser_den_Folgen_und_jedes_Schreiben_ist_403()
    {
        await using var welt = await GegebenEingerichteteInstanzAsync();
        await welt.TrageEinAsync(Gitnas);
        await welt.LegeAnwendungenAnAsync(Kd);
        var keys = new[] { await welt.GegebenEinKeyAsync(await welt.MeldeMiAnAsync(), "factory"), await welt.GegebenEinKeyAsync(welt.Superadmin, "matrixprobe") };
        var wege = (await welt.LiesWegeUnterAsync("/api/anwendungen")).Concat(await welt.LiesWegeUnterAsync("/api/git-remotes")).ToArray();

        Assert.That(wege, Is.EquivalentTo(new[]
        {
            ("GET", "/api/anwendungen"), ("POST", "/api/anwendungen"), ("GET", "/api/anwendungen/{kuerzel}"), ("PUT", "/api/anwendungen/{kuerzel}"),
            ("DELETE", "/api/anwendungen/{kuerzel}"), ("PUT", "/api/anwendungen/{kuerzel}/remotes"), ("GET", "/api/anwendungen/{kuerzel}/kuerzel-folgen"),
            ("PUT", "/api/anwendungen/{kuerzel}/kuerzel"), ("GET", "/api/git-remotes"), ("POST", "/api/git-remotes"),
            ("PUT", "/api/git-remotes/{kuerzel}"), ("DELETE", "/api/git-remotes/{kuerzel}")
        }), "die Routentabelle kennt genau diese Wege; ein neuer Weg macht den Test rot, bis die Abtastung ihn kennt");
        foreach (var key in keys)
        {
            foreach (var (methode, pfad) in wege)
            {
                var ziel = pfad.Replace("{kuerzel}", pfad.StartsWith("/api/git-remotes", StringComparison.Ordinal) ? "gitnas" : "kd", StringComparison.Ordinal);
                if (pfad.EndsWith("kuerzel-folgen", StringComparison.Ordinal))
                {
                    ziel += "?neu=ky";
                }

                var antwort = await welt.RufeMitKeyAsync(methode, ziel, key);
                var liestOhneZaehlung = methode == "GET" && !pfad.EndsWith("kuerzel-folgen", StringComparison.Ordinal);
                if (liestOhneZaehlung)
                {
                    Assert.That(antwort.Status, Is.EqualTo(200), $"{methode} {pfad}");
                }
                else
                {
                    // E1 der Angriffsmatrix I0201: ein Key darf die Zählung der Folgen nicht lesen; die Ausnahme gilt nur für diesen einen Weg.
                    Assert.That((antwort.Status, antwort.Inhalt), Is.EqualTo((403, KeySperre)), $"{methode} {pfad}");
                }
            }
        }
    }

    [Test]
    public async Task K2_Wenn_die_Basis_von_gitnas_umzieht_dann_liefert_der_naechste_Abruf_die_neue_Adresse_und_ein_neues_Kuerzel_aendert_nur_den_Namen()
    {
        await using var welt = await GegebenEingerichteteInstanzAsync();
        await welt.TrageEinAsync(Gitnas, Github);
        await welt.LegeAnwendungenAnAsync(Kd, Gw);
        await welt.SetzeZuordnungenAsync("kd", BeideZuordnungen);
        var key = await welt.GegebenEinKeyAsync(welt.Superadmin, "factory");
        var zuordnungenVorher = await welt.StandAsync();

        var umgezogen = await welt.Api.AendereAsync(welt.Superadmin, "gitnas", Gitnas with { Basis = "ssh://gitnas2/git/" });
        Assert.That(umgezogen.Status, Is.EqualTo(200), umgezogen.Inhalt);

        Assert.That(KlonAdresse(await welt.Zuordnungen.LiesAsync("kd", null, key)), Is.EqualTo("ssh://gitnas2/git/kanbanD.git"));
        var nachDemUmzug = await welt.StandAsync();
        Assert.That(nachDemUmzug.Split("\"Pfad\"").Length, Is.EqualTo(zuordnungenVorher.Split("\"Pfad\"").Length), "keine Zuordnung dazugekommen oder weggefallen");
        var umbenannt = await welt.Api.AendereAsync(welt.Superadmin, "gitnas", Gitnas with { Kuerzel = "nas", Basis = "ssh://gitnas2/git/" });
        Assert.That(umbenannt.Status, Is.EqualTo(200), umbenannt.Inhalt);
        var kd = JsonDocument.Parse((await welt.Zuordnungen.LiesAsync("kd", null, key)).Inhalt).RootElement;
        Assert.That(kd.GetProperty("remotes").EnumerateArray().Select(zuordnung => (zuordnung.GetProperty("remote").GetString(), zuordnung.GetProperty("adresse").GetString())),
            Is.EqualTo(new[] { ("github", "git@github.com:organisation/kanbanD.git"), ("nas", "ssh://gitnas2/git/kanbanD.git") }));
        var remotes = JsonDocument.Parse((await welt.Api.ListeAsync(null, key)).Inhalt).RootElement.GetProperty("remotes").EnumerateArray()
            .Select(remote => (remote.GetProperty("kuerzel").GetString(), remote.GetProperty("anwendungen").GetInt32()));
        Assert.That(remotes, Is.EqualTo(new[] { ("github", 1), ("nas", 1) }), "die Zahl der Anwendungen je Remote");
    }

    [Test]
    public async Task M2_Wenn_der_gesehene_Remote_inzwischen_ein_anderer_ist_dann_kommt_409_remote_geaendert_und_der_Bestand_bleibt()
    {
        await using var welt = await GegebenEingerichteteInstanzAsync();
        await welt.TrageEinAsync(Github);
        await welt.LegeAnwendungenAnAsync(Kd, Gw);
        await welt.SetzeZuordnungenAsync("gw", new Zuordnungszeile("github", "gw.git", true));
        var fremd = new Remotezeile("github", "Fremdes GitHub", "ssh://fremd/git/");
        Assert.That((await welt.Api.AendereAsync(welt.Superadmin, "github", Github with { Kuerzel = "github2" })).Status, Is.EqualTo(200));
        Assert.That((await welt.Api.LegeAnAsync(welt.Superadmin, fremd)).Status, Is.EqualTo(201));
        var vorher = await welt.StandAsync();

        var alterStand = await welt.Zuordnungen.SetzeAsync(welt.Superadmin, "kd", [new("github", "kd.git", true, Github)]);
        var nurName = await welt.Zuordnungen.SendeAsync(welt.Superadmin, "kd", """{"remotes":[{"remote":"github","pfad":"kd.git","klonenVon":true,"name":"Fremdes GitHub"}]}""");

        await welt.ErwarteAbweisungAsync(alterStand, 409, "anwendung.remote-geaendert");
        await welt.ErwarteAbweisungAsync(nurName, 400, "anfrage.ungueltig", "Name ohne Basis ist eine Formverletzung");
        Assert.That(await welt.StandAsync(), Is.EqualTo(vorher), "nichts gespeichert");
        var bewusst = await welt.Zuordnungen.SetzeAsync(welt.Superadmin, "kd", [new("github", "kd.git", true, fremd)]);
        Assert.That(bewusst.Status, Is.EqualTo(200), bewusst.Inhalt);
        Assert.That(KlonAdresse(bewusst), Is.EqualTo("ssh://fremd/git/kd.git"), "Positivkontrolle: mit dem Stand, den der Aufrufer jetzt sieht");
        var ohneAngabe = await welt.Zuordnungen.SetzeAsync(welt.Superadmin, "gw", [new("github", "gw.git", true)]);
        Assert.That(ohneAngabe.Status, Is.EqualTo(200), "ohne Name und Basis gilt das Kürzel wie bisher (Agenten, Skripte)");
    }

    [Test]
    public async Task K3_Wenn_der_Superadmin_die_Liste_ersetzt_dann_nennt_kd_nur_noch_diese_und_ein_Name_aendert_daran_nichts()
    {
        await using var welt = await GegebenEingerichteteInstanzAsync();
        await welt.TrageEinAsync(Gitnas, Github);
        await welt.LegeAnwendungenAnAsync(Kd);
        await welt.SetzeZuordnungenAsync("kd", BeideZuordnungen);
        var mi = await welt.MeldeMiAnAsync();
        var key = await welt.GegebenEinKeyAsync(welt.Superadmin, "factory");

        var gesetzt = await welt.Zuordnungen.SetzeAsync(welt.Superadmin, "kd", [new("github", "kanbanD.git", true)]);

        Assert.That(gesetzt.Status, Is.EqualTo(200), gesetzt.Inhalt);
        Assert.That(KlonAdresse(gesetzt), Is.EqualTo("git@github.com:organisation/kanbanD.git"));
        Assert.That(JsonDocument.Parse(gesetzt.Inhalt).RootElement.GetProperty("remotes").GetArrayLength(), Is.EqualTo(1), "nur diese Zuordnung");
        var umbenannt = await welt.Anwendungen.AendereAsync(welt.Superadmin, Kd with { Name = "kanbanD Server" });
        Assert.That(umbenannt.Status, Is.EqualTo(200), umbenannt.Inhalt);
        Assert.That(KlonAdresse(await welt.Zuordnungen.LiesAsync("kd", null, key)), Is.EqualTo("git@github.com:organisation/kanbanD.git"), "die Zuordnungen bleiben");
        var leer = await welt.Zuordnungen.SetzeAsync(welt.Superadmin, "kd", []);
        Assert.That(leer.Status, Is.EqualTo(200), leer.Inhalt);
        Assert.That(KlonAdresse(leer), Is.Null, "ohne Zuordnung keine Klon-Adresse");

        var vorher = await welt.StandAsync();
        await welt.ErwarteAbweisungAsync(await welt.Zuordnungen.SetzeAsync(mi, "kd", [new("github", "kanbanD.git", true)]), 403, "recht.fehlt");
        await welt.ErwarteAbweisungAsync(await welt.Zuordnungen.SetzeAsync(null, "kd", [], key), 403, "anmeldung.sitzung-erforderlich");
        await welt.ErwarteAbweisungAsync(await welt.Zuordnungen.SetzeAsync(null, "kd", []), 401, "anmeldung.erforderlich");
        Assert.That(await welt.StandAsync(), Is.EqualTo(vorher), "nichts geändert");
        var protokolliert = await welt.Welt.ProtokollEnthaeltBinnenSekundenAsync(
            zeile => zeile.Ereignis == "anwendung.remotes-gesetzt" && zeile.Text("kuerzel") == "kd", 10);
        Assert.That(protokolliert, Is.True);
        Assert.That(welt.Welt.Konsolenausgabe(), Has.None.Contains("kanbanD.git"), "H1: kein Pfad im Protokoll");
    }

    [Test]
    public async Task K4_Wenn_die_Liste_die_Regeln_verletzt_dann_kommt_400_oder_404_und_kd_behaelt_beide_Zuordnungen()
    {
        await using var welt = await GegebenEingerichteteInstanzAsync();
        await welt.TrageEinAsync(Gitnas, Github);
        await welt.LegeAnwendungenAnAsync(Kd);
        await welt.SetzeZuordnungenAsync("kd", BeideZuordnungen);
        var vorher = await welt.StandAsync();

        (Zuordnungszeile[] Liste, string Code)[] faelle =
        [
            ([new("gitnas", "a.git", true), new("github", "a.git", true)], "anwendung.klonquelle-ungueltig"),
            ([new("gitnas", "a.git", false)], "anwendung.klonquelle-ungueltig"),
            ([new("gitnas", "../x", true)], "anwendung.pfad-ungueltig"),
            ([new("gitnas", "/x", true)], "anwendung.pfad-ungueltig"),
            ([new("gitnas", "-oProxyCommand=x", true)], "anwendung.pfad-ungueltig"),
            ([new("gitnas", "kanbanD.git\n", true)], "anwendung.pfad-ungueltig"),
            ([new("gitnas", "känban.git", true)], "anwendung.pfad-ungueltig"),
            ([new("gitnas", "a.git", true), new("gitnas", "b.git", false)], "anwendung.remote-doppelt"),
            ([new("xx", "a.git", true)], "anwendung.remote-unbekannt"),
            ([new("GITNAS", "a.git", true)], "anwendung.remote-unbekannt"),
            ([new("gitnas ", "a.git", true)], "anwendung.remote-unbekannt"),
            ([.. Enumerable.Range(0, 21).Select(nummer => new Zuordnungszeile($"r{nummer}", "a.git", nummer == 0))], "anwendung.zuordnungen-zu-viele")
        ];
        foreach (var (liste, code) in faelle)
        {
            await welt.ErwarteAbweisungAsync(await welt.Zuordnungen.SetzeAsync(welt.Superadmin, "kd", liste), 400, code, code);
        }

        await welt.ErwarteAbweisungAsync(await welt.Zuordnungen.SetzeAsync(welt.Superadmin, "zz", [new("gitnas", "a.git", true)]), 404, "anwendung.unbekannt");
        await welt.ErwarteAbweisungAsync(await welt.Zuordnungen.SetzeAsync(welt.Superadmin, "KD", [new("gitnas", "a.git", true)]), 400, "anwendung.kuerzel-ungueltig");
        Assert.That(await welt.StandAsync(), Is.EqualTo(vorher), "kd behält beide Zuordnungen");

        var pfad200 = new string('a', 99) + "/" + new string('b', 100);
        Assert.That((await welt.Zuordnungen.SetzeAsync(welt.Superadmin, "kd", [new("gitnas", pfad200, true)])).Status, Is.EqualTo(200), "genau 200 Zeichen");
        await welt.ErwarteAbweisungAsync(await welt.Zuordnungen.SetzeAsync(welt.Superadmin, "kd", [new("gitnas", pfad200 + "c", true)]), 400, "anwendung.pfad-ungueltig", "201");
    }

    [Test]
    public async Task B1_B3_Wenn_der_Koerper_der_Liste_unzulaessig_ist_dann_antwortet_der_Weg_vor_dem_Puffern_und_aendert_nichts()
    {
        await using var welt = await GegebenEingerichteteInstanzAsync();
        await welt.TrageEinAsync(Gitnas);
        await welt.LegeAnwendungenAnAsync(Kd);
        await welt.SetzeZuordnungenAsync("kd", [new("gitnas", "kanbanD.git", true)]);
        var mi = await welt.MeldeMiAnAsync();
        var vorher = await welt.StandAsync();

        await welt.ErwarteAbweisungAsync(await welt.Zuordnungen.SendeAsync(welt.Superadmin, "kd", new string('x', 31001)), 413, "anfrage.zu-gross", "31001");
        await welt.ErwarteAbweisungAsync(await welt.Zuordnungen.SendeAsync(welt.Superadmin, "kd", new string('x', 1024 * 1024), gestueckelt: true), 413, "anfrage.zu-gross", "chunked");
        await welt.ErwarteAbweisungAsync(await welt.Zuordnungen.SendeAsync(welt.Superadmin, "kd", """{"remotes":[]}""", "text/plain"), 415, "anfrage.kein-json");
        await welt.ErwarteAbweisungAsync(await welt.Zuordnungen.SendeAsync(mi, "kd", new string('x', 1024 * 1024), gestueckelt: true), 403, "recht.fehlt", "Recht vor Körper");
        var kopf = await welt.Instanz.SendeNurKopfAsync("/api/anwendungen/kd/remotes", welt.Superadmin, 31001, "PUT");
        Assert.That(kopf, Does.Contain("413"), "Content-Length 31001: der Server antwortet, ohne den Körper abzuwarten");

        string[] formfehler =
        [
            "{}", """{"remotes":null}""", """{"remotes":{}}""", """{"remotes":3}""", """{"remotes":[null]}""", """{"remotes":["gitnas"]}""", "[]",
            """{"remotes":[],"zusatz":1}""", """{"remotes":[],"remotes":[]}""",
            """{"remotes":[{"remote":"gitnas","pfad":"a.git","klonenVon":"true"}]}""", """{"remotes":[{"remote":"gitnas","pfad":"a.git","klonenVon":1}]}""",
            """{"remotes":[{"remote":"gitnas","pfad":"a.git","klonenVon":null}]}""", """{"remotes":[{"remote":1,"pfad":"a.git","klonenVon":true}]}""",
            """{"remotes":[{"remote":"gitnas","pfad":["a.git"],"klonenVon":true}]}""", """{"remotes":[{"remote":"gitnas","pfad":"a.git"}]}""",
            """{"remotes":[{"remote":"gitnas","remote":"github","pfad":"a.git","klonenVon":true}]}""",
            """{"remotes":[{"remote":"gitnas","pfad":"a.git","klonenVon":true,"klonenVon":false}]}""",
            """{"remotes":[{"remote":"gitnas","pfad":"a.git","klonenVon":true,"zusatz":1}]}""",
            """{"remotes":[{"remote":"gitnas","pfad":"a.git","klonenVon":true,"remoteId":7}]}""",
            """{"remotes":[{"remote":"\ud83d","pfad":"a.git","klonenVon":true}]}"""
        ];
        foreach (var koerper in formfehler)
        {
            await welt.ErwarteAbweisungAsync(await welt.Zuordnungen.SendeAsync(welt.Superadmin, "kd", koerper), 400, "anfrage.ungueltig", koerper);
        }

        Assert.That(await welt.StandAsync(), Is.EqualTo(vorher));
    }

    // M3 der Nacharbeit 2: der Dialog sendet je Zeile name und basis mit; 20 Zuordnungen mit größtem Name (60 Codepunkte, mehrbytig), größter Basis
    // (500) und größtem Pfad (200) sind rund 19 KB und müssen durch, der Konfliktschutz (409) bleibt dabei wirksam.
    [Test]
    public async Task M3_Wenn_zwanzig_gueltige_Zuordnungen_mit_gesehenem_Stand_gesendet_werden_dann_gibt_es_200_und_der_Konfliktschutz_bleibt()
    {
        await using var welt = await GegebenEingerichteteInstanzAsync();
        await welt.LegeAnwendungenAnAsync(Kd);
        var remotes = Enumerable.Range(1, 20).Select(n => new Remotezeile($"r{n:00}", new string('ä', 59) + (char)('a' + n % 26),
            BasisMit500Zeichen(n))).ToArray();
        await welt.TrageEinAsync(remotes);
        var pfad = new string('p', 99) + "/" + new string('q', 100);
        var zeilen = remotes.Select((remote, index) => new Zuordnungszeile(remote.Kuerzel, pfad, index == 0, remote)).ToArray();
        Assert.That(Zuordnungszeilen_Groesse(zeilen), Is.GreaterThan(16 * 1024), "Probe nur sinnvoll über der alten Grenze");

        var antwort = await welt.Zuordnungen.SetzeAsync(welt.Superadmin, "kd", zeilen);

        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        var gelesen = JsonDocument.Parse((await welt.Zuordnungen.LiesAsync("kd", welt.Superadmin)).Inhalt).RootElement.GetProperty("remotes");
        Assert.That(gelesen.GetArrayLength(), Is.EqualTo(20));
        var veraltet = zeilen.Select(z => z.Remote == "r05" ? z with { Gesehen = new Remotezeile("r05", "anderer Name", remotes[4].Basis) } : z);
        var konflikt = await welt.Zuordnungen.SetzeAsync(welt.Superadmin, "kd", veraltet.ToArray());
        await welt.ErwarteAbweisungAsync(konflikt, 409, "anwendung.remote-geaendert");
    }

    // ssh://h<n>/ plus Segmente zu je 99 Zeichen und Schrägstrich, aufgefüllt durch ein letztes Segment auf genau 500 Zeichen
    private static string BasisMit500Zeichen(int n)
    {
        var kopf = $"ssh://h{n}/";
        var segmente = string.Concat(Enumerable.Repeat(new string('b', 99) + "/", 4));
        var rest = 500 - kopf.Length - segmente.Length - 1;
        return kopf + segmente + new string('c', rest) + "/";
    }

    private static int Zuordnungszeilen_Groesse(IEnumerable<Zuordnungszeile> zeilen) => System.Text.Encoding.UTF8.GetByteCount(ZuordnungenApi.Koerper(zeilen));

    [Test]
    public async Task K5_Wenn_gitnas_zugeordnet_ist_dann_kommt_409_mit_der_Zahl_und_gitnas_bleibt()
    {
        await using var welt = await GegebenEingerichteteInstanzAsync();
        await welt.TrageEinAsync(Gitnas, Github);
        await welt.LegeAnwendungenAnAsync(Kd, Gw);
        await welt.SetzeZuordnungenAsync("kd", [new("gitnas", "kanbanD.git", true)]);
        var key = await welt.GegebenEinKeyAsync(welt.Superadmin, "factory");

        var verwendet = await welt.Api.EntferneAsync(welt.Superadmin, "gitnas");

        await welt.ErwarteAbweisungAsync(verwendet, 409, "remote.verwendet");
        Assert.That(JsonDocument.Parse(verwendet.Inhalt).RootElement.GetProperty("anwendungen").GetInt32(), Is.EqualTo(1));
        var remotes = JsonDocument.Parse((await welt.Api.ListeAsync(null, key)).Inhalt).RootElement.GetProperty("remotes").EnumerateArray()
            .Select(remote => (remote.GetProperty("kuerzel").GetString(), remote.GetProperty("anwendungen").GetInt32()));
        Assert.That(remotes, Is.EqualTo(new[] { ("github", 0), ("gitnas", 1) }));
        Assert.That((await welt.Api.EntferneAsync(welt.Superadmin, "github")).Status, Is.EqualTo(204), "ungenutzt");
    }

    [Test]
    public async Task K6_Wenn_gw_entfernt_wird_dann_geht_die_Zuordnung_mit_und_kanbanE_verbindet_sich_nie_zu_einer_zugeordneten_Basis()
    {
        await using var welt = await GegebenEingerichteteInstanzAsync();
        using var socket = new Repositorysocket();
        var lokal = new Remotezeile("lokal", "Lokal", $"ssh://127.0.0.1:{socket.Port}/git/");
        await welt.TrageEinAsync(Github, lokal);
        await welt.LegeAnwendungenAnAsync(Gw);
        var key = await welt.GegebenEinKeyAsync(welt.Superadmin, "factory");

        await welt.SetzeZuordnungenAsync("gw", [new("github", "gitreviewA.git", true), new("lokal", "gitreviewA.git", false)]);
        Assert.That(KlonAdresse(await welt.Zuordnungen.LiesAsync("gw", null, key)), Is.EqualTo("git@github.com:organisation/gitreviewA.git"));
        var entfernt = await welt.Anwendungen.EntferneAsync(welt.Superadmin, "gw");

        Assert.That(entfernt.Status, Is.EqualTo(204), entfernt.Inhalt);
        await welt.ErwarteAbweisungAsync(await welt.Zuordnungen.LiesAsync("gw", null, key), 404, "anwendung.unbekannt");
        var remotes = JsonDocument.Parse((await welt.Api.ListeAsync(null, key)).Inhalt).RootElement.GetProperty("remotes").EnumerateArray()
            .Select(remote => (remote.GetProperty("kuerzel").GetString(), remote.GetProperty("anwendungen").GetInt32()));
        Assert.That(remotes, Is.EqualTo(new[] { ("github", 0), ("lokal", 0) }), "die Remotes bleiben, github zählt 0");
        await socket.PruefeNurDieKontrollverbindungAsync();
    }

    private static string? KlonAdresse(Apiantwort antwort)
    {
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        var feld = dokument.RootElement.GetProperty("klonAdresse");
        if (feld.ValueKind == JsonValueKind.Null)
        {
            return null;
        }

        return feld.GetString();
    }
}
