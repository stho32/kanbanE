using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Benutzer;

// Keys unter der Passwortpflicht (Kriterium „Keys“, Angriffsmatrix I0017 A2, C1–C7, F5).
internal sealed partial class VergebenesPasswort
{
    private string _bearerVonMi = "";

    public async Task MiLegtDenKeyFactoryAnAsync()
    {
        var angelegt = await new ApiKeyApi(instanz).LegeAnAsync("factory", _cookieVonMi);
        Assert.That(angelegt.Status, Is.EqualTo(201), angelegt.Inhalt);
        _bearerVonMi = $"Bearer {Textfeld(angelegt, "schluessel")}";
    }

    public string BearerVonMi => _bearerVonMi;

    public async Task DannIstMitDemKeyNurWerOffenAsync()
    {
        var vorher = await LiesSchutzbestandAsync();
        var zweihundert = new List<string>();
        foreach (var weg in RegistrierteWege().Where(weg => weg.Anonym != "immer"))
        {
            foreach (var methode in MethodenFuer(weg))
            {
                var antwort = await _api.RufeAsync(methode, AbrufpfadVon(weg.Pfad), null, _bearerVonMi);
                var name = $"{methode} {weg.Pfad}";
                if (weg.Name == "GET /api/wer")
                {
                    Assert.That(antwort.Status, Is.EqualTo(200), name);
                    zweihundert.Add(weg.Name);
                    continue;
                }

                var erwartet = weg.Zugangsgrenze == "auch-key" ? PasswortpflichtApi.Fehlercode : "anmeldung.sitzung-erforderlich";
                Assert.That(antwort.Status, Is.EqualTo(403), $"{name}: {antwort.Inhalt}");
                Assert.That(PasswortpflichtApi.Fehler(antwort), Is.EqualTo(erwartet), name);
            }
        }

        Assert.That(zweihundert, Is.EqualTo(new[] { "GET /api/wer" }));
        Assert.That(await LiesSchutzbestandAsync(), Is.EqualTo(vorher));
        var wer = await _api.WerAsync(null, _bearerVonMi);
        Assert.That(PasswortpflichtApi.MussPasswortAendern(wer), Is.True, wer.Inhalt);
        Assert.That(Textfeld(wer, "zugang"), Is.EqualTo("key"));
        Assert.That(Textfeld(wer, "anmeldename"), Is.EqualTo(Mi));
        Assert.That(wer.GesetzteCookies, Is.Empty);
        Assert.That(await AnzahlKeysVonAsync(Mi), Is.EqualTo(1), "Der Key bleibt in der Liste von mi.");
    }

    public async Task DannLegtDieSitzungUnterDerPflichtKeinenKeyAnAsync(string cookie, string anmeldename)
    {
        var vorher = await AnzahlKeysVonAsync(anmeldename);
        PasswortpflichtApi.PruefeGesperrt(await new ApiKeyApi(instanz).LegeAnAsync("neu", cookie), "POST /api/wer/keys");
        PasswortpflichtApi.PruefeGesperrt(await new ApiKeyApi(instanz).ListeAsync(cookie), "GET /api/wer/keys");
        Assert.That(await AnzahlKeysVonAsync(anmeldename), Is.EqualTo(vorher));
    }

    public async Task DannBeendetDerKeyDiePflichtNichtAsync(string cookieVonMi)
    {
        var mitKey = await _api.WechselAsync(null, EigenesVonMi, "mi-drittes-passwort-1234", _bearerVonMi);
        Assert.That(PasswortpflichtApi.Fehler(mitKey), Is.EqualTo("anmeldung.sitzung-erforderlich"));
        var mitBeidem = await _api.WechselAsync(cookieVonMi, EigenesVonMi, "mi-drittes-passwort-1234", _bearerVonMi);
        Assert.That(PasswortpflichtApi.Fehler(mitBeidem), Is.EqualTo("anmeldung.sitzung-erforderlich"));
        Assert.That(await PflichtVonAsync(Mi), Is.EqualTo(1));
    }

    public async Task DannSindKopfUndCookieNieGemischtAsync(string cookieUnterPflicht, string anmeldenameUnterPflicht)
    {
        // Cookie unter der Pflicht, Key ohne Pflicht: der Kopf ist der einzige Ausweis (Regel #28).
        var zweiterKey = await new ApiKeyApi(instanz).LegeAnAsync("zweiter", superadmin);
        Assert.That(zweiterKey.Status, Is.EqualTo(201), zweiterKey.Inhalt);
        var bearerOhnePflicht = $"Bearer {Textfeld(zweiterKey, "schluessel")}";
        var schluessel = await _api.RufeAsync("GET", "/api/wer/keys", cookieUnterPflicht, bearerOhnePflicht);
        Assert.That(PasswortpflichtApi.Fehler(schluessel), Is.EqualTo("anmeldung.sitzung-erforderlich"));
        var boards = await _api.RufeAsync("GET", "/api/boards", cookieUnterPflicht, bearerOhnePflicht);
        Assert.That(boards.Status, Is.EqualTo(200), "I0031: der Key ohne Pflicht liest mit dem Cookie unter der Pflicht daneben");
        var wer = await _api.WerAsync(cookieUnterPflicht, bearerOhnePflicht);
        Assert.That(wer.Status, Is.EqualTo(200));
        Assert.That(Textfeld(wer, "anmeldename"), Is.EqualTo("superadmin"));
        Assert.That(PasswortpflichtApi.MussPasswortAendern(wer), Is.False);
        Assert.That(anmeldenameUnterPflicht, Is.Not.EqualTo("superadmin"));

        // Cookie ohne Pflicht, Key unter der Pflicht: der Key entscheidet.
        var suche = await _api.RufeAsync("GET", "/api/benutzer-suche?q=j", superadmin, _bearerVonMi);
        PasswortpflichtApi.PruefeGesperrt(suche, "Cookie sa + Key mi an der Suche");
        var ohneFreigabe = await _api.RufeAsync("GET", "/api/boards", superadmin, _bearerVonMi);
        PasswortpflichtApi.PruefeGesperrt(ohneFreigabe, "Cookie sa + Key mi an der Boardliste (I0031: Leseweg, nicht frei unter der Pflicht)");
        var sitzungsweg = await _api.RufeAsync("GET", "/api/wer/keys", superadmin, _bearerVonMi);
        Assert.That(PasswortpflichtApi.Fehler(sitzungsweg), Is.EqualTo("anmeldung.sitzung-erforderlich"));

        // Kaputter Kopf neben dem Cookie unter der Pflicht verrät die Pflicht nicht.
        foreach (var kopf in new[] { "", "Basic YTpi", "Bearer ", "Bearer kbe_" + new string('A', 43) })
        {
            var antwort = await _api.RufeAsync("GET", "/api/boards", cookieUnterPflicht, kopf);
            Assert.That(antwort.Status, Is.EqualTo(401), $"Kopf '{kopf}'");
            Assert.That(PasswortpflichtApi.Fehler(antwort), Is.EqualTo("anmeldung.erforderlich"));
        }
    }

    public async Task DannGiltNachDemWechselDerselbeKeyWiederAsync()
    {
        var suche = await _api.RufeAsync("GET", "/api/benutzer-suche?q=j", null, _bearerVonMi);
        Assert.That(suche.Status, Is.EqualTo(200), suche.Inhalt);
        await DannNenntWerDiePflichtAsync(null, false, _bearerVonMi);
    }
}
