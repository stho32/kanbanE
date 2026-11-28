using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using static KanbanE.AcceptanceTests.Testsprache.Benutzer.EigenesPasswort;

namespace KanbanE.AcceptanceTests.Testfaelle.Benutzer;

[TestFixture, Category("Akzeptanz")]
public class EigenesPasswortApiTests
{
    [Test]
    public async Task Wenn_mi_aendert_dann_gilt_nur_das_neue_und_nur_seine_andere_sitzung_endet()
    {
        await using var instanz = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync();
        var passwort = new EigenesPasswort(instanz);
        var w1 = await passwort.MiIstAngemeldetAsync();
        var w2 = await passwort.MiIstAngemeldetAsync();
        var w3 = await passwort.JbIstAngemeldetAsync();
        await passwort.SitzungGehoertAsync(w2, "mi");

        var antwort = await passwort.AendereAsync(w1);

        Assert.That(antwort.Status, Is.EqualTo(204));
        Assert.That(antwort.Inhalt, Is.Empty);
        Assert.That(antwort.GesetzteCookies, Is.Empty);
        await passwort.SitzungGehoertAsync(w1, "mi");
        await passwort.SitzungIstBeendetAsync(w2);
        await passwort.SitzungGehoertAsync(w3, "jb");
        await passwort.NurDiesesPasswortGiltAsync(Neu, Alt);
    }

    [TestCase(false), TestCase(true)]
    public async Task Wenn_das_bisherige_falsch_ist_dann_bleiben_passwort_und_sitzungen(bool zuLang)
    {
        await using var instanz = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync();
        var passwort = new EigenesPasswort(instanz);
        var w1 = await passwort.MiIstAngemeldetAsync();
        var w2 = await passwort.MiIstAngemeldetAsync();
        var bisheriges = Vertippt;
        if (zuLang)
        {
            bisheriges = new string('a', 129);
        }

        IstFehler(await passwort.AendereAsync(w1, bisheriges), 400, "passwort.bisheriges-falsch");

        await passwort.SitzungGehoertAsync(w1, "mi");
        await passwort.SitzungGehoertAsync(w2, "mi");
        await passwort.NurDiesesPasswortGiltAsync(Alt, Neu);
    }

    [TestCase(11, "passwort.zu-kurz"), TestCase(129, "passwort.zu-lang")]
    public async Task Wenn_das_neue_die_regel_verletzt_dann_bleibt_das_alte_gueltig(int laenge, string fehler)
    {
        await using var instanz = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync();
        var passwort = new EigenesPasswort(instanz);
        var w1 = await passwort.MiIstAngemeldetAsync();
        var neues = new string('a', laenge);

        IstFehler(await passwort.AendereAsync(w1, neues: neues), 400, fehler);

        await passwort.NurDiesesPasswortGiltAsync(Alt, neues);
    }

    [TestCase("zwoelf-zei12"), TestCase(Alt)]
    public async Task Wenn_das_neue_zulaessig_ist_dann_endet_die_andere_sitzung(string neues)
    {
        await using var instanz = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync();
        var passwort = new EigenesPasswort(instanz);
        var w1 = await passwort.MiIstAngemeldetAsync();
        var w2 = await passwort.MiIstAngemeldetAsync();

        Assert.That((await passwort.AendereAsync(w1, neues: neues)).Status, Is.EqualTo(204));

        await passwort.SitzungIstBeendetAsync(w2);
        await passwort.NurDiesesPasswortGiltAsync(neues, Vertippt);
    }

    [TestCase("falscher Typ", 415, "anfrage.kein-json")]
    [TestCase("fehlendes Feld", 400, "anfrage.ungueltig")]
    [TestCase("Zahl statt Text", 400, "anfrage.ungueltig")]
    [TestCase("zu groß", 413, "anfrage.zu-gross")]
    [TestCase("gestückelt zu groß", 413, "anfrage.zu-gross")]
    public async Task Wenn_der_koerper_ungueltig_ist_dann_bleibt_das_alte_passwort(string variante, int status, string fehler)
    {
        await using var instanz = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync();
        var passwort = new EigenesPasswort(instanz);
        var w1 = await passwort.MiIstAngemeldetAsync();
        const string korrekt = "{\"bisheriges\":\"" + Alt + "\",\"neues\":\"" + Neu + "\"}";
        var inhalt = variante switch
        {
            "fehlendes Feld" => "{\"neues\":\"" + Neu + "\"}",
            "Zahl statt Text" => "{\"bisheriges\":42,\"neues\":\"" + Neu + "\"}",
            "zu groß" or "gestückelt zu groß" => korrekt.PadRight(16 * 1024 + 1),
            "falscher Typ" => korrekt,
            _ => throw new ArgumentOutOfRangeException(nameof(variante))
        };
        var typ = "application/json";
        if (variante == "falscher Typ")
        {
            typ = "text/plain";
        }

        IstFehler(await passwort.SendeKoerperAsync(w1, inhalt, typ, variante == "gestückelt zu groß"), status, fehler);

        await passwort.NurDiesesPasswortGiltAsync(Alt, Neu);
    }

    [Test]
    public async Task Wenn_sitzung_fehlend_oder_herkunft_fremd_ist_dann_aendert_nur_die_eigene_herkunft()
    {
        await using var instanz = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync();
        var passwort = new EigenesPasswort(instanz);
        var w1 = await passwort.MiIstAngemeldetAsync();

        IstFehler(await passwort.AendereAsync(null), 401, "anmeldung.erforderlich");
        IstFehler(await passwort.AendereAsync(w1, herkunft: AnmeldenUndAbmelden.FremdeHerkunft), 403, "herkunft.unzulaessig");
        IstFehler(await passwort.AendereAsync(w1, abrufStelle: "cross-site"), 403, "herkunft.unzulaessig");
        await passwort.NurDiesesPasswortGiltAsync(Alt, Neu);
        Assert.That((await passwort.AendereAsync(w1, herkunft: instanz.EigeneHerkunft)).Status, Is.EqualTo(204));
        await passwort.NurDiesesPasswortGiltAsync(Neu, Alt);
    }

    [Test]
    public async Task Wenn_mi_scheitert_und_dann_aendert_dann_protokolliert_die_instanz_nur_den_ausgang()
    {
        const string falsch = "Kanbane-Marke-5517";
        const string neu = "Kanbane-Marke-6628-neu";
        await using var instanz = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync();
        var passwort = new EigenesPasswort(instanz);
        var w1 = await passwort.MiIstAngemeldetAsync();
        var w2 = await passwort.MiIstAngemeldetAsync();

        IstFehler(await passwort.AendereAsync(w1, falsch, neu), 400, "passwort.bisheriges-falsch");
        Assert.That((await passwort.AendereAsync(w1, Alt, neu)).Status, Is.EqualTo(204));
        await passwort.SitzungIstBeendetAsync(w2);

        Assert.That(await instanz.ProtokollEnthaeltBinnenSekundenAsync("passwort.geaendert benutzer=mi beendeteSitzungen=1", 10), Is.True);
        var ausgabe = instanz.Konsolenausgabe();
        Assert.That(ausgabe.Count(zeile => zeile.Contains("passwort.geaendert", StringComparison.Ordinal)), Is.EqualTo(1));
        Assert.That(ausgabe.Count(zeile => zeile.Contains("passwort.aenderung-abgewiesen grund=passwort.bisheriges-falsch", StringComparison.Ordinal)), Is.EqualTo(1));
        foreach (var geheimnis in new[] { falsch, neu, Alt })
        {
            Assert.That(instanz.AlleGesendetenInhalte, Has.Some.Contains(geheimnis));
            Assert.That(ausgabe, Has.None.Contains(geheimnis));
            Assert.That(instanz.AlleAntworten.Select(antwort => antwort.Inhalt + string.Join(";", antwort.Kopfzeilen)), Has.None.Contains(geheimnis));
        }
    }
}
