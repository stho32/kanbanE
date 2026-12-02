using System.Text.Json;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Benutzer;

// Wechsel unter der Pflicht (Kriterium „Wechsel“, Angriffsmatrix I0017 K1, F1, F4–F6, G1, G2, G4–G6).
internal sealed partial class VergebenesPasswort
{
    public async Task<Apiantwort> JbWechseltAsync(string cookie, string bisheriges, string neues) =>
        await _api.WechselAsync(cookie, bisheriges, neues);

    public async Task DannGelingtDerWechselUndNurDasNeueGiltAsync(string w1, string w2)
    {
        var gewechselt = await JbWechseltAsync(w1, Vergebenes, EigenesVonJb);
        Assert.That(gewechselt.Status, Is.EqualTo(204), gewechselt.Inhalt);
        Assert.That(gewechselt.Inhalt, Is.Empty);
        Assert.That(gewechselt.GesetzteCookies, Is.Empty);

        var boards = await _api.RufeAsync("GET", "/api/boards", w1);
        Assert.That(boards.Status, Is.EqualTo(200), "Dieselbe Sitzung arbeitet bei der nächsten Anfrage ohne Einschränkung weiter.");
        Assert.That((await _api.WerAsync(w2)).Status, Is.EqualTo(401), "Die andere Sitzung von jb ist beendet.");
        var mitVergebenem = await _api.AnmeldungAsync(Jb, Vergebenes);
        Assert.That(mitVergebenem.Status, Is.EqualTo(401));
        Assert.That(PasswortpflichtApi.Fehler(mitVergebenem), Is.EqualTo("anmeldung.fehlgeschlagen"));
        Assert.That((await _api.AnmeldungAsync(Jb, EigenesVonJb)).Status, Is.EqualTo(200));
        await DannNenntWerDiePflichtAsync(w1, false);
        Assert.That(await PflichtVonAsync(Jb), Is.Zero);
        Assert.That(await ZustandInDerListeAsync(Jb), Is.EqualTo("aktiv"));
        Assert.That(await AnzahlErsetztzeilenVonAsync(Jb), Is.EqualTo(1));
        Assert.That(await ZaehleAsync("""
            SELECT COUNT(*)
              FROM dbo.BenutzerEreignis
             WHERE Art = 'benutzer.passwort-ersetzt'
               AND (NeuerWert LIKE '%pbkdf2%' OR NeuerWert LIKE '%passwort%' OR AlterWert IS NOT NULL)
            """), Is.Zero, "Die Ereigniszeile trägt weder Hash noch Wert.");
    }

    public async Task DannIstDasVergebenePasswortAlsNeuesUnveraendertAsync(string w1, string w2)
    {
        var vorher = await LiesSchutzbestandAsync();
        var gleich = await JbWechseltAsync(w1, Vergebenes, Vergebenes);
        var gleichAberFalsch = await JbWechseltAsync(w1, "Falsch-1234567", "Falsch-1234567");
        foreach (var antwort in new[] { gleich, gleichAberFalsch })
        {
            Assert.That(antwort.Status, Is.EqualTo(400), antwort.Inhalt);
            Assert.That(PasswortpflichtApi.Fehler(antwort), Is.EqualTo("passwort.unveraendert"));
        }

        Assert.That(gleichAberFalsch.Inhalt, Is.EqualTo(gleich.Inhalt), "Die Antwort hängt nur von der Anfrage ab.");
        var kurz = await JbWechseltAsync(w1, "kurz-pw-011", "kurz-pw-011");
        Assert.That(PasswortpflichtApi.Fehler(kurz), Is.EqualTo("passwort.zu-kurz"), "Passwortregel vor „unverändert“");
        var lang = new string('L', 129);
        Assert.That(PasswortpflichtApi.Fehler(await JbWechseltAsync(w1, lang, lang)), Is.EqualTo("passwort.zu-lang"));
        var massenzuweisung = await _api.SendeKoerperAsync("PUT", PasswortpflichtApi.Passwortweg,
            JsonSerializer.Serialize(new { bisheriges = Vergebenes, neues = Vergebenes, mussPasswortAendern = false }), w1);
        Assert.That(PasswortpflichtApi.Fehler(massenzuweisung), Is.EqualTo("passwort.unveraendert"));
        Assert.That(await LiesSchutzbestandAsync(), Is.EqualTo(vorher), "Pflicht, Hash, Sitzungen und Historie bleiben.");
        Assert.That((await _api.WerAsync(w2)).Status, Is.EqualTo(200), "W2 besteht weiter.");
        Assert.That((await _api.AnmeldungAsync(Jb, Vergebenes)).Status, Is.EqualTo(200), "Keine Bremse aus „unverändert“.");
    }

    public async Task DannIstGleichheitWoertlichAsync(string w1)
    {
        var klein = await JbWechseltAsync(w1, Vergebenes, "startpasswort-2026");
        Assert.That(klein.Status, Is.EqualTo(204), "Kleingeschrieben ist ein anderes Passwort.");
        Assert.That(await PflichtVonAsync(Jb), Is.Zero);
    }

    public async Task DannGelingtDerWechselMitZwoelfZeichenNichtMitElfAsync(string w1)
    {
        Assert.That(PasswortpflichtApi.Fehler(await JbWechseltAsync(w1, Vergebenes, "zwoelf-zei1")), Is.EqualTo("passwort.zu-kurz"));
        Assert.That((await JbWechseltAsync(w1, Vergebenes, "zwoelf-zei12")).Status, Is.EqualTo(204));
    }

    public async Task DannDarfMiOhnePflichtAufDasselbeAendernAsync()
    {
        var gleich = await _api.SendeKoerperAsync("PUT", PasswortpflichtApi.Passwortweg,
            JsonSerializer.Serialize(new { bisheriges = EigenesVonMi, neues = EigenesVonMi, mussWechseln = true }), _cookieVonMi);
        Assert.That(gleich.Status, Is.EqualTo(204), gleich.Inhalt);
        Assert.That(await AnzahlErsetztzeilenVonAsync(Mi), Is.EqualTo(1), "Nur der Pflichtwechsel bei der Einrichtung von mi schreibt eine Zeile.");
        Assert.That(await PflichtVonAsync(Mi), Is.Zero);
    }

    public async Task DannSetztEinKoerperfeldBeimAnlegenDiePflichtNichtZurueckAsync()
    {
        var inhalt = JsonSerializer.Serialize(new
        {
            anmeldename = "kp", kuerzel = "kp", name = "Körperprobe", passwort = Vergebenes, mussPasswortAendern = false, istSuperadmin = true
        });
        var antwort = await _api.SendeKoerperAsync("POST", "/api/benutzer", inhalt, superadmin);
        if (antwort.Status == 201)
        {
            Assert.That(await PflichtVonAsync("kp"), Is.EqualTo(1));
            Assert.That(await ZaehleAsync("SELECT COUNT(*) FROM dbo.Benutzer WHERE IstSuperadmin = 1"), Is.EqualTo(1));
        }
        else
        {
            Assert.That(antwort.Status, Is.EqualTo(400), antwort.Inhalt);
        }
    }

    public async Task DannBleibtDerWechselwegBeiSechzehnKibAsync(string w1)
    {
        var zuGross = JsonSerializer.Serialize(new { bisheriges = Vergebenes, neues = new string('n', 16 * 1024) });
        foreach (var gestueckelt in new[] { false, true })
        {
            var antwort = await _api.SendeKoerperAsync("PUT", PasswortpflichtApi.Passwortweg, zuGross, w1, gestueckelt: gestueckelt);
            if (antwort.Status != 0)
            {
                Assert.That(antwort.Status, Is.EqualTo(413), antwort.Inhalt);
            }
        }

        Assert.That(await PflichtVonAsync(Jb), Is.EqualTo(1));
    }

    private async Task<string> ZustandInDerListeAsync(string anmeldename)
    {
        var liste = await _api.RufeAsync("GET", "/api/benutzer?proSeite=100", superadmin);
        Assert.That(liste.Status, Is.EqualTo(200), liste.Inhalt);
        using var dokument = JsonDocument.Parse(liste.Inhalt);
        return dokument.RootElement.GetProperty("eintraege").EnumerateArray()
            .Single(eintrag => eintrag.GetProperty("anmeldename").GetString() == anmeldename).GetProperty("zustand").GetString()!;
    }
}
