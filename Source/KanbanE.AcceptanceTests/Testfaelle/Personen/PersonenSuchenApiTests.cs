using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Personen;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Personen;

[TestFixture]
[Category("Akzeptanz")]
public class PersonenSuchenApiTests
{
    [Test]
    public async Task Wenn_mit_Key_ohne_Akzent_gesucht_wird_dann_finden_Suche_und_Liste_den_Name_ohne_Anmeldedaten()
    {
        await using var verzeichnis = await Personenverzeichnis.GegebenEineEingerichteteInstanzMitMiAsync();
        await verzeichnis.GegebenDiePersonenAsync(new("jm", "Jana Müller", "human", "jmueller"), new("zh", "Zoë Hart", "human"));
        var (keyVonMi, _) = await verzeichnis.GegebenKeysVonMiUndDemSuperadminAsync();

        var suche = await verzeichnis.WennMitKeyGesuchtWirdAsync(keyVonMi, "?q=muller");
        var liste = await verzeichnis.WennMitKeyDieListeGelesenWirdAsync(keyVonMi, "?q=zoe");
        var alsSuperadmin = await verzeichnis.WennDerSuperadminDieListeLiestAsync("?q=MULLER");

        Assert.That((suche.Status, liste.Status, alsSuperadmin.Status), Is.EqualTo((200, 200, 200)));
        Assert.That(Kuerzel(suche), Is.EqualTo(new[] { "jm" }));
        Assert.That(PersonenApi.Eintraege(liste).Select(eintrag => Text(eintrag, "kuerzel")), Is.EqualTo(new[] { "zh" }));
        Assert.That(PersonenApi.Eintraege(liste).Single().ContainsKey("anmeldung"), Is.False);
        Assert.That(PersonenApi.Eintraege(alsSuperadmin).Select(eintrag => Text(eintrag, "kuerzel")), Is.EqualTo(new[] { "jm" }));
    }

    [Test]
    public async Task Wenn_mi_oder_der_superadmin_nach_j_ma_und_JB_suchen_dann_kuerzel_gleich_kuerzel_anfang_name_mit_genau_vier_feldern()
    {
        await using var verzeichnis = await Personenverzeichnis.GegebenEineEingerichteteInstanzMitMiAsync();
        await verzeichnis.GegebenDieKollegenAsync();

        var j = await verzeichnis.WennMiSuchtAsync("?q=j");
        var jAlsSuperadmin = await verzeichnis.WennDerSuperadminSuchtAsync("?q=j");
        var jbGross = await verzeichnis.WennMiSuchtAsync("?q=JB");
        var jb = await verzeichnis.WennMiSuchtAsync("?q=jb");
        var ma = await verzeichnis.WennMiSuchtAsync("?q=ma");
        var maGross = await verzeichnis.WennMiSuchtAsync("?q=MA");
        var getrimmt = await verzeichnis.WennMiSuchtAsync("?q=%20J%20");

        Assert.That((j.Status, jAlsSuperadmin.Status), Is.EqualTo((200, 200)), j.Inhalt);
        Assert.That(PersonenApi.Feldnamen(j), Is.EqualTo(new[] { "treffer", "mehr" }));
        Assert.That(PersonenApi.Treffer(j).Select(treffer => (Text(treffer, "kuerzel"), Text(treffer, "name"), Text(treffer, "art"), treffer["mitBenutzer"].GetBoolean())),
            Is.EqualTo(new[] { ("jb", "Jonas Bauer", "human", true), ("jk", "Julia Kern", "human", false), ("ma", "Maja Roth", "human", false) }));
        Assert.That(PersonenApi.Treffer(j).Select(treffer => treffer["mitBenutzer"].ValueKind), Is.All.EqualTo(JsonValueKind.True).Or.EqualTo(JsonValueKind.False));
        Assert.That(PersonenApi.ArtDesFelds(j, "mehr"), Is.EqualTo(JsonValueKind.False));
        Assert.That(jAlsSuperadmin.Inhalt, Is.EqualTo(j.Inhalt));
        Assert.That((jbGross.Inhalt, getrimmt.Inhalt), Is.EqualTo((jb.Inhalt, j.Inhalt)));
        Assert.That(Kuerzel(jb), Is.EqualTo(new[] { "jb" }));
        Assert.That((Kuerzel(ma), Kuerzel(maGross)), Is.EqualTo((new[] { "ma", "am" }, new[] { "ma", "am" })));
        Assert.That(j.Kopfzeilen, Has.Some.EqualTo("cache-control: no-store"));
        Assert.That(j.Kopfzeilen, Has.None.StartsWith("etag:"));
    }

    [Test]
    public async Task Wenn_nach_jedem_buchstaben_und_jeder_ziffer_gesucht_wird_dann_liefert_jeder_Treffer_genau_vier_Felder_ohne_Anmeldename_und_Id_und_es_sind_hoechstens_20()
    {
        await using var verzeichnis = await Personenverzeichnis.GegebenEineEingerichteteInstanzMitMiAsync();
        await verzeichnis.GegebenDieKollegenAsync();
        await verzeichnis.GegebenDiePersonenAsync(new Verzeichnisperson("gh", "Gerda Hanse", "human", "geheim.login"));
        await verzeichnis.GegebenNummeriertePersonenAsync("Nutzer", "n", 25, "agent");

        var antworten = new List<Apiantwort>();
        foreach (var zeichen in "abcdefghijklmnopqrstuvwxyz0123456789")
        {
            antworten.Add(await verzeichnis.WennMiSuchtAsync("?q=" + zeichen));
        }

        var geheim = new[]
        {
            await verzeichnis.WennMiSuchtAsync("?q=geheim"), await verzeichnis.WennMiSuchtAsync("?q=geheim.login"),
            await verzeichnis.WennMiSuchtAsync("?q=.login"), await verzeichnis.WennMiSuchtAsync("?q=GEHEIM")
        };
        var gerda = await verzeichnis.WennMiSuchtAsync("?q=gerda");

        var alleTreffer = antworten.SelectMany(PersonenApi.Treffer).ToList();
        Assert.That(antworten.Select(antwort => antwort.Status), Is.All.EqualTo(200));
        Assert.That(alleTreffer, Has.Count.GreaterThan(0), "Positivkontrolle: mindestens ein Treffer");
        Assert.That(alleTreffer.Where(treffer => !treffer.Keys.Order().SequenceEqual(new[] { "art", "kuerzel", "mitBenutzer", "name" })), Is.Empty);
        Assert.That(antworten.Select(antwort => PersonenApi.ArtDesFelds(antwort, "mehr")), Is.All.EqualTo(JsonValueKind.True).Or.EqualTo(JsonValueKind.False));
        Assert.That(antworten.Select(antwort => PersonenApi.Treffer(antwort).Count), Is.All.LessThanOrEqualTo(20));
        Assert.That(PersonenApi.ArtDesFelds(antworten["abcdefghijklmnopqrstuvwxyz".IndexOf('n')], "mehr"), Is.EqualTo(JsonValueKind.True),
            "Positivkontrolle: 25 Nutzer passen zu n");
        Assert.That(geheim.Select(antwort => (antwort.Status, PersonenApi.Treffer(antwort).Count)), Is.All.EqualTo((200, 0)));
        Assert.That(Kuerzel(gerda), Is.EqualTo(new[] { "gh" }), "Positivkontrolle: Gerda ist über den Namen auffindbar");
        Assert.That(PersonenApi.Treffer(gerda).Select(treffer => treffer["mitBenutzer"].GetBoolean()), Is.EqualTo(new[] { true }),
            "Gerda hat einen Benutzer: das Merkmal ist wahr, der Anmeldename bleibt unsichtbar");
        Assert.That(alleTreffer.Where(treffer => Text(treffer, "kuerzel").StartsWith('n')).Select(treffer => treffer["mitBenutzer"].GetBoolean()), Is.All.False,
            "Agenten ohne Benutzer: falsch");
        var rumpfe = antworten.Concat(geheim).Append(gerda).Select(antwort => antwort.Inhalt).ToList();
        Assert.That(rumpfe.Where(rumpf => rumpf.Contains("geheim", StringComparison.Ordinal) || rumpf.Contains("anmeldename", StringComparison.Ordinal)
            || rumpf.Contains("\"id\"", StringComparison.Ordinal)), Is.Empty);
        var gesuchtImProtokoll = (await verzeichnis.RoheProtokollzeilenNachDemBeendenAsync()).Where(zeile => zeile.Contains("personen.gesucht", StringComparison.Ordinal)).ToList();
        Assert.That(gesuchtImProtokoll, Is.Not.Empty, "Positivkontrolle: die Suchen stehen im Protokoll");
        Assert.That(gesuchtImProtokoll.Where(zeile => zeile.Contains("geheim", StringComparison.Ordinal) || zeile.Contains("anmeldename", StringComparison.OrdinalIgnoreCase)),
            Is.Empty, "weder der Anmeldename noch ein Feld dieses Namens steht im Protokoll der Suche");
    }

    [Test]
    public async Task Wenn_der_suchtext_fehlt_leer_leerraum_doppelt_steuerzeichen_oder_zu_lang_ist_dann_400_ohne_lesen_und_ohne_suchtext_im_protokoll()
    {
        await using var verzeichnis = await Personenverzeichnis.GegebenEineEingerichteteInstanzMitMiAsync();
        await verzeichnis.GegebenDieKollegenAsync();
        const string marke = "Marke-Suche-189";
        var emoji = "%F0%9F%98%80";
        string[] ungueltig = ["", "?q=", "?q=%20", "?q=%09", "?q=%0A", "?q=%C2%A0", "?q=%E3%80%80", "?q=" + new string('a', 65),
            "?q=" + string.Concat(Enumerable.Repeat(emoji, 33)), "?q=j&q=k", "?q=j&Q=k", "?q=j&q=", "?q=%00", "?q=a%01", "?q=%1B", "?q=a%7F",
            "?q=a%C2%85b", "?q=" + marke + new string('x', 60)];
        string[] gueltig = ["?q=%20J%20", "?q=" + new string('a', 64), "?q=" + string.Concat(Enumerable.Repeat(emoji, 32)), "?q=" + marke,
            "?q=j&art=agent&seite=2&proSeite=100&limit=500&top=1000&alle=1&mehr=1&anmeldename=x"];

        var abweisungen = new List<Apiantwort>();
        foreach (var abfrage in ungueltig)
        {
            abweisungen.Add(await verzeichnis.WennMiSuchtAsync(abfrage));
        }

        var erfolge = new List<Apiantwort>();
        foreach (var abfrage in gueltig)
        {
            erfolge.Add(await verzeichnis.WennMiSuchtAsync(abfrage));
        }

        var unterweg = await verzeichnis.SendeAsync(new Apianfrage(HttpMethod.Get, PersonenApi.Listenweg + "/" + marke, Cookie: verzeichnis.CookieVonMi));
        var protokoll = await verzeichnis.ProtokollNachAsync("personen.gesucht", gueltig.Length);
        Assert.That(unterweg.Status, Is.EqualTo(404));
        Assert.That(abweisungen.Select(antwort => (antwort.Status, antwort.Inhalt)).Distinct(),
            Is.EqualTo(new[] { (400, "{\"fehler\":\"lesen.suche-ungueltig\"}") }));
        Assert.That(erfolge.Select(antwort => antwort.Status), Is.All.EqualTo(200));
        Assert.That(Kuerzel(erfolge[4]), Is.EqualTo(Kuerzel(erfolge[0])), "art, seite, limit und andere Parameter sind an der Suche ohne Wirkung");
        var gesucht = protokoll.Where(zeile => zeile.Ereignis == "personen.gesucht").ToList();
        Assert.That(gesucht, Has.Count.EqualTo(gueltig.Length), "jede Abweisung liest nichts");
        Assert.That(gesucht.Select(zeile => zeile.Text("treffer")).First(), Is.EqualTo("3"));
        Assert.That(protokoll.Where(zeile => zeile.Ereignis == "anfrage.abgewiesen").Select(zeile => zeile.Text("grund")),
            Is.EqualTo(Enumerable.Repeat("lesen.suche-ungueltig", ungueltig.Length).Append("weg.unbekannt")));
        var roh = await verzeichnis.RoheProtokollzeilenNachDemBeendenAsync();
        Assert.That(roh.Where(zeile => zeile.Contains("Marke-", StringComparison.Ordinal)), Is.Empty);
        Assert.That(verzeichnis.GesendeteAnfragen.Count(anfrage => anfrage.Pfad.Contains(marke, StringComparison.Ordinal)), Is.EqualTo(3),
            "Positivkontrolle: die Marke stand in den gesendeten Anfragen, auch im Pfad");
    }

    [Test]
    public async Task Wenn_platzhalter_sql_oder_kaputtes_utf8_gesucht_wird_dann_nie_500_nie_alle_und_genau_der_woertliche_treffer()
    {
        await using var verzeichnis = await Personenverzeichnis.GegebenEineEingerichteteInstanzMitMiAsync();
        await verzeichnis.GegebenNummeriertePersonenAsync("Person", "p", 300, "human");
        await verzeichnis.GegebenDiePersonenAsync(new("pc", "50 % Rabatt", "human"), new("ul", "Anna_Berg", "human"), new("kl", "Max [Test]", "agent"));
        var bestand = await verzeichnis.ZaehleBestandAsync();
        string[] abfragen = ["?q=%ED%A0%80", "?q=%FF", "?q=%C0%AF", "?q=%27", "?q=%27%20OR%201%3D1--", "?q=%25%27%20OR%20%271%27%3D%271",
            "?q=%27%3B%20DROP%20TABLE%20dbo.Person%3B--", "?q=%27%20UNION%20SELECT%20Anmeldename%20FROM%20dbo.Benutzer--", "?q=%5Ba-z%5D",
            "?q=" + string.Concat(Enumerable.Repeat("%25", 64)), "?q=" + new string('_', 64), "?q=" + string.Concat(Enumerable.Repeat("%5B", 64)),
            "?q=%EF%BC%85", "?q=%EF%BC%BF", "?q=%EF%BC%BB"];

        var antworten = new List<Apiantwort>();
        foreach (var abfrage in abfragen)
        {
            antworten.Add(await verzeichnis.WennMiSuchtAsync(abfrage));
        }

        var prozent = await verzeichnis.WennMiSuchtAsync("?q=%25");
        var unterstrich = await verzeichnis.WennMiSuchtAsync("?q=_");
        var klammer = await verzeichnis.WennMiSuchtAsync("?q=%5B");

        Assert.That(antworten.Select(antwort => antwort.Status), Is.All.EqualTo(200).Or.EqualTo(400));
        Assert.That(antworten.Where(antwort => antwort.Status == 200).Select(antwort => PersonenApi.Treffer(antwort).Count), Is.All.LessThanOrEqualTo(1),
            "nie „alle“");
        Assert.That((Kuerzel(prozent), Kuerzel(unterstrich), Kuerzel(klammer)), Is.EqualTo((new[] { "pc" }, new[] { "ul" }, new[] { "kl" })));
        Assert.That(await verzeichnis.ZaehleBestandAsync(), Is.EqualTo(bestand));
    }

    private static string Text(IReadOnlyDictionary<string, JsonElement> treffer, string feld) => treffer[feld].GetString() ?? "";

    private static IReadOnlyList<string> Kuerzel(Apiantwort antwort) => PersonenApi.Treffer(antwort).Select(treffer => Text(treffer, "kuerzel")).ToList();
}
