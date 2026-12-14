using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Agenten;

namespace KanbanE.AcceptanceTests.Testfaelle.Reservierung;

// R00145 (I0037, F0116, F0117; B1489, B1494), Angriffsmatrix I0037: US-1 bis US-3 über die API mit dem Key „factory“ von mi (Agenten entw, alt, pk) und dem Key
// „admin“ des Superadmins als zweitem Benutzer. Die Uhr des Prozesses ist echt; der Ablauf entsteht, indem der Beginn in der Test-Datenbank zurückgezogen wird.
[TestFixture]
[Category("Akzeptanz")]
public sealed class ReservierenUndFreigebenUeberDieApiTests
{
    [Test]
    public async Task Wenn_entw_reserviert_dann_nennt_die_Antwort_und_die_Aufgabe_die_Reservierung_und_die_Version_bleibt_und_eine_zweite_Instanz_bekommt_409()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var aufgabe = fall.Keys.Entwicklung.Aufgabe;
        var vorher = await fall.LiesAufgabeAsync(aufgabe, fall.Factory);
        Assert.That(vorher.GetProperty("reservierung").ValueKind, Is.EqualTo(JsonValueKind.Null), "das Feld ist immer da");

        var antwort = await fall.ReserviereAsync(aufgabe, fall.Factory, "entw", "lauf-7");

        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        using var bild = JsonDocument.Parse(antwort.Inhalt);
        Assert.That(bild.RootElement.GetProperty("person").GetProperty("kuerzel").GetString(), Is.EqualTo("entw"));
        Assert.That(bild.RootElement.GetProperty("person").GetProperty("name").GetString(), Is.EqualTo("Entwickler"));
        Assert.That(bild.RootElement.GetProperty("instanz").GetString(), Is.EqualTo("lauf-7"));
        var beginn = bild.RootElement.GetProperty("beginn").GetDateTimeOffset();
        Assert.That(bild.RootElement.GetProperty("laeuftAb").GetDateTimeOffset(), Is.EqualTo(beginn.AddHours(24)));
        var gelesen = await fall.LiesAufgabeAsync(aufgabe, fall.Factory);
        Assert.That(gelesen.GetProperty("reservierung").GetRawText(), Is.EqualTo(antwort.Inhalt));
        Assert.That(gelesen.GetProperty("version").GetInt32(), Is.EqualTo(vorher.GetProperty("version").GetInt32()));
        Assert.That(await fall.HistorieAsync(aufgabe, "aufgabe.reserviert"), Is.EqualTo(1));

        var zweite = await fall.ReserviereAsync(aufgabe, fall.Keys.Admin, "pk", "lauf-8");
        AlsAgent.PruefeAbgewiesen(zweite, 409, "reservierung.vergeben", "andere Instanz eines anderen Benutzers");
        var gleicheKennung = await fall.ReserviereAsync(aufgabe, fall.Keys.Admin, "pk", "lauf-7");
        AlsAgent.PruefeAbgewiesen(gleicheKennung, 409, "reservierung.vergeben", "gleiche Kennung, anderer Benutzer");
        var andereRolle = await fall.ReserviereAsync(aufgabe, fall.Factory, "alt", "lauf-7");
        Assert.That(andereRolle.Status, Is.EqualTo(200), "dieselbe Instanz verlängert auch unter anderer Rolle");
        Assert.That(await fall.HistorieAsync(aufgabe, "aufgabe.reserviert"), Is.EqualTo(1), "Verlängern schreibt keine Historie");
        Assert.That(JsonDocument.Parse(andereRolle.Inhalt).RootElement.GetProperty("person").GetProperty("kuerzel").GetString(), Is.EqualTo("alt"));
    }

    [Test]
    public async Task Wenn_die_Reservierung_abgelaufen_ist_dann_liest_die_Aufgabe_sie_nicht_und_ein_anderer_uebernimmt_mit_Historie()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var aufgabe = fall.Keys.Entwicklung.Aufgabe;
        var nieReserviert = (await fall.LiesAufgabeAsync(aufgabe, fall.Factory)).GetRawText();
        await fall.ReserviereAsync(aufgabe, fall.Factory, "entw", "lauf-7");
        await fall.SetzeBeginnVorStundenAsync(aufgabe, 23);
        AlsAgent.PruefeAbgewiesen(await fall.ReserviereAsync(aufgabe, fall.Keys.Admin, "pk", "lauf-8"), 409, "reservierung.vergeben", "nach 23 Stunden");
        await fall.SetzeBeginnVorStundenAsync(aufgabe, 25);

        var gelesen = (await fall.LiesAufgabeAsync(aufgabe, fall.Factory)).GetRawText();
        var uebernahme = await fall.ReserviereAsync(aufgabe, fall.Keys.Admin, "pk", "lauf-8");

        Assert.That(gelesen, Is.EqualTo(nieReserviert), "abgelaufen liest sich byte-gleich wie nie reserviert");
        Assert.That(uebernahme.Status, Is.EqualTo(200), uebernahme.Inhalt);
        Assert.That(await fall.HistorieAsync(aufgabe, "aufgabe.reserviert"), Is.EqualTo(2));
        var alterWert = await fall.LiesTextAsync($"SELECT AlterWert FROM dbo.AufgabeEreignis WHERE AufgabeId = '{aufgabe}' AND Art = N'aufgabe.reserviert' AND AlterWert IS NOT NULL");
        Assert.That(alterWert, Does.Contain("\"instanz\":\"lauf-7\""));
        Assert.That(await fall.ZeilenAsync(aufgabe), Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_die_Kennung_fehlt_oder_die_Form_verletzt_ist_dann_gibt_es_400_und_keine_Zeile_und_die_Kennung_steht_in_keinem_Protokoll()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var aufgabe = fall.Keys.Entwicklung.Aufgabe;

        AlsAgent.PruefeAbgewiesen(await fall.ReserviereAsync(aufgabe, fall.Factory, "entw"), 400, "instanz.fehlt", "ohne Kopf");
        var formfehler = new[] { new[] { "" }, new[] { "lauf 7" }, new[] { "lauf/7" }, new[] { new string('a', 65) }, new[] { "lauf-7,lauf-8" },
            new[] { "zzmarke-1", "zzmarke-2" }, new[] { "zz marke" } };
        foreach (var werte in formfehler)
        {
            var antwort = await fall.ReserviereAsync(aufgabe, fall.Factory, "entw", werte);
            AlsAgent.PruefeAbgewiesen(antwort, 400, "instanz.ungueltig", string.Join("|", werte).Length > 20 ? "lang" : string.Join("|", werte));
        }

        foreach (var roh in new[] { "X-KanbanE-Instanz: l\u00e4uft-zzmarke", "X-KanbanE-Instanz: zzmarke\u0661" })
        {
            var rohantwort = await fall.Keys.Instanz.SendeRohMitMethodeAsync("POST", fall.ReservierungsPfad(aufgabe),
                [roh, "X-KanbanE-Wer: entw", $"Authorization: {fall.Factory}"], null, kopfAlsUtf8: true);
            Assert.That(rohantwort.Status, Is.EqualTo(400), roh);
            Assert.That(System.Text.Encoding.UTF8.GetString(rohantwort.Koerper), Is.EqualTo("{\"fehler\":\"instanz.ungueltig\"}"), roh);
        }

        var geloescht = await fall.GibFreiAsync(aufgabe, fall.Factory, "entw", "zzmarke-9", "zzmarke-8");
        AlsAgent.PruefeAbgewiesen(geloescht, 400, "instanz.ungueltig", "Freigeben mit doppeltem Kopf");
        Assert.That(await fall.ZeilenAsync(aufgabe), Is.Zero);
        var gueltig64 = await fall.ReserviereAsync(aufgabe, fall.Factory, "entw", new string('A', 64));
        Assert.That(gueltig64.Status, Is.EqualTo(200), "64 Zeichen, Großbuchstaben, sind gültig");
        var konsole = fall.Keys.Instanz.Konsolenausgabe();
        var datei = fall.Keys.Instanz.Dateiprotokoll();
        Assert.That(konsole, Has.None.Contains("zzmarke").IgnoreCase);
        Assert.That(datei.Select(zeile => zeile.Roh), Has.None.Contains("zzmarke").IgnoreCase);
        Assert.That(datei.Select(zeile => zeile.Roh), Has.None.Contains(new string('A', 64)));
        var zeilen = fall.Keys.Instanz.Konsolenprotokoll().Where(zeile => zeile.Ereignis == "aufgabe.reserviert").ToList();
        Assert.That(zeilen, Has.Count.EqualTo(1));
        Assert.That(zeilen[0].Zahl("instanzlaenge"), Is.EqualTo(64));
    }

    [Test]
    public async Task Wenn_Sicht_oder_Recht_fehlen_dann_gilt_404_vor_403_vor_400_und_ein_Koerper_wird_abgewiesen()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var aufgabe = fall.Keys.Entwicklung.Aufgabe;
        var fremd = fall.Keys.FremdesBoard.Aufgabe;
        var unbekannt = Guid.NewGuid();

        var unsichtbar = await fall.ReserviereAsync(fremd, fall.Factory, "entw", "lauf-7");
        var unsichtbarOhneKopf = await fall.ReserviereAsync(fremd, fall.Factory, "entw");
        var nichtDa = await fall.ReserviereAsync(unbekannt, fall.Factory, "entw", "lauf-7");
        AlsAgent.PruefeAbgewiesen(unsichtbar, 404, "aufgabe.nicht-gefunden", "unsichtbar");
        Assert.That(unsichtbarOhneKopf.Inhalt, Is.EqualTo(unsichtbar.Inhalt));
        Assert.That(nichtDa.Inhalt, Is.EqualTo(unsichtbar.Inhalt), "unsichtbar sieht aus wie unbekannt");
        AlsAgent.PruefeAbgewiesen(await fall.ReserviereAsync(aufgabe, "Bearer kbe_" + new string('x', 43), "entw", "lauf-7"), 401, "anmeldung.erforderlich", "falscher Key");
        AlsAgent.PruefeAbgewiesen(await fall.ReserviereAsync(aufgabe, null, null, "lauf-7"), 401, "anmeldung.erforderlich", "ohne Ausweis");
        var mitKoerper = await fall.Keys.RufeAsync("POST", fall.ReservierungsPfad(aufgabe), fall.Factory, inhalt: "{}", zusatzkoepfe: AlsAgent.Koepfe("entw", "lauf-7"));
        AlsAgent.PruefeAbgewiesen(mitKoerper, 400, "anfrage.ungueltig", "Körper");
        var zuGross = await fall.Keys.RufeAsync("POST", fall.ReservierungsPfad(aufgabe), fall.Factory, inhalt: new string('x', 17 * 1024), zusatzkoepfe: AlsAgent.Koepfe("entw", "lauf-7"));
        Assert.That(zuGross.Status, Is.EqualTo(413));
        Assert.That(await fall.ZeilenAsync(fremd), Is.Zero);
    }

    [Test]
    public async Task Wenn_freigegeben_wird_dann_loesen_der_Halter_und_jeder_Mensch_aber_kein_fremder_Agent_und_ohne_Schloss_ist_es_204()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var aufgabe = fall.Keys.Entwicklung.Aufgabe;
        var mi = await fall.SitzungVonMiAsync();
        var vorher = (await fall.LiesAufgabeAsync(aufgabe, fall.Factory)).GetProperty("version").GetInt32();
        Assert.That((await fall.GibFreiAsync(aufgabe, fall.Factory, "entw", "lauf-7")).Status, Is.EqualTo(204), "ohne Schloss");
        Assert.That(await fall.HistorieAsync(aufgabe, "aufgabe.freigegeben"), Is.Zero);
        await fall.ReserviereAsync(aufgabe, fall.Factory, "entw", "lauf-7");

        AlsAgent.PruefeAbgewiesen(await fall.GibFreiAsync(aufgabe, fall.Keys.Admin, "pk", "lauf-7"), 409, "reservierung.vergeben", "fremder Benutzer, gleiche Kennung");
        AlsAgent.PruefeAbgewiesen(await fall.GibFreiAsync(aufgabe, fall.Factory, "alt", "lauf-8"), 409, "reservierung.vergeben", "andere Kennung");
        AlsAgent.PruefeAbgewiesen(await fall.GibFreiAsync(aufgabe, fall.Factory, "alt"), 409, "reservierung.vergeben", "Agent ohne Kennung");
        Assert.That(await fall.ZeilenAsync(aufgabe), Is.EqualTo(1));

        var frei = await fall.GibFreiAsync(aufgabe, fall.Factory, "entw", "lauf-7");
        Assert.That(frei.Status, Is.EqualTo(204));
        Assert.That(frei.Inhalt, Is.Empty);
        await fall.ReserviereAsync(aufgabe, fall.Factory, "entw", "lauf-7");
        var mensch = await fall.GibFreiAlsMenschAsync(aufgabe, mi);
        Assert.That(mensch.Status, Is.EqualTo(204), "ein Mensch löst fremde Reservierungen auch ohne Kennung");
        await fall.ReserviereAsync(aufgabe, fall.Factory, "entw", "lauf-7");
        Assert.That((await fall.GibFreiAsync(aufgabe, fall.Keys.Admin, null)).Status, Is.EqualTo(204), "der Superadmin als Mensch, ohne Wer-Kopf");
        Assert.That(await fall.ZeilenAsync(aufgabe), Is.Zero);
        Assert.That(await fall.HistorieAsync(aufgabe, "aufgabe.freigegeben"), Is.EqualTo(3), "Halter, Mensch und Superadmin lösen je eine lebende Reservierung");
        Assert.That((await fall.LiesAufgabeAsync(aufgabe, fall.Factory)).GetProperty("version").GetInt32(), Is.EqualTo(vorher));
    }

    [Test]
    public async Task Wenn_zwanzig_Instanzen_gleichzeitig_reservieren_dann_gewinnt_genau_eine_kein_Aufruf_ist_ein_500_und_die_Historie_hat_eine_Zeile()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var aufgabe = fall.Keys.Entwicklung.Aufgabe;

        var aufrufe = Enumerable.Range(0, 20).Select(index =>
        {
            var bearer = fall.Factory;
            var wer = "entw";
            if (index % 2 == 1)
            {
                bearer = fall.Keys.Admin;
                wer = "pk";
            }

            return fall.ReserviereAsync(aufgabe, bearer, wer, $"lauf-{index}");
        }).ToArray();
        var antworten = await Task.WhenAll(aufrufe);

        Assert.That(antworten.Select(antwort => antwort.Status), Has.None.GreaterThanOrEqualTo(500));
        Assert.That(antworten.Count(antwort => antwort.Status == 200), Is.EqualTo(1));
        Assert.That(antworten.Count(antwort => antwort.Status == 409), Is.EqualTo(19));
        Assert.That(await fall.ZeilenAsync(aufgabe), Is.EqualTo(1));
        Assert.That(await fall.HistorieAsync(aufgabe, "aufgabe.reserviert"), Is.EqualTo(1));
    }
}
