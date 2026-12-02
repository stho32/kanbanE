using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace KanbanE.AcceptanceTests.Treiber;

// Dialoge „Passwort neu setzen“ und „Verlauf“ an den Zeilen der Benutzerliste (R00036).
internal sealed partial class Benutzermaske
{
    private static readonly Regex Passwortweg = new("/api/benutzer/[^/]+/passwort$");
    private static readonly Regex Verlaufsweg = new("/api/benutzer/[^/]+/verlauf");

    public ILocator Neusetzdialog => seite.Locator("#benutzer-neusetzen-dialog");
    public ILocator Neusetztitel => seite.Locator("#benutzer-neusetzen-titel");
    public ILocator Neusetzhinweis => seite.Locator("#benutzer-neusetzen-hinweis");
    public ILocator NeuesPasswortfeld => seite.Locator("#benutzer-neues-passwort");
    public ILocator NeuesPasswortFehler => seite.Locator("#benutzer-neues-passwort-fehler");
    public ILocator Neusetzmeldung => seite.Locator("#benutzer-neusetzen-meldung");
    public ILocator NeusetzenSendenKnopf => seite.Locator("#benutzer-neusetzen-senden");
    public ILocator NeusetzenAbbrechenKnopf => seite.Locator("#benutzer-neusetzen-abbrechen");
    public ILocator NeusetzenVorschlagsstatus => seite.Locator("#benutzer-neusetzen-vorschlag-status");
    public ILocator Verlaufsdialog => seite.Locator("#benutzer-verlauf-dialog");
    public ILocator Verlaufstitel => seite.Locator("#benutzer-verlauf-titel");
    public ILocator Verlaufszeilen => seite.Locator("#benutzer-verlauf-zeilen [role=row]");
    public ILocator VerlaufLaedt => seite.Locator("#benutzer-verlauf-laedt");
    public ILocator VerlaufLadefehler => seite.Locator("#benutzer-verlauf-ladefehler");
    public ILocator VerlaufErneutKnopf => seite.Locator("#benutzer-verlauf-erneut");

    public ILocator ZeileVon(string kuerzel) => seite.Locator($"#benutzer-zeilen [role=row][data-kuerzel='{kuerzel}']");

    public ILocator PasswortSetzenKnopf(string kuerzel) => ZeileVon(kuerzel).Locator("button[data-aktion=passwort]");

    public ILocator VerlaufKnopf(string kuerzel) => ZeileVon(kuerzel).Locator("button[data-aktion=verlauf]");

    public async Task OeffnePasswortSetzenAsync(string kuerzel)
    {
        await PasswortSetzenKnopf(kuerzel).ClickAsync();
        await Expect(Neusetzdialog).ToBeVisibleAsync();
    }

    public async Task OeffneVerlaufAsync(string kuerzel)
    {
        await VerlaufKnopf(kuerzel).ClickAsync();
        await Expect(Verlaufsdialog).ToBeVisibleAsync();
    }

    public Task SetzePasswortAsync() => NeusetzenSendenKnopf.ClickAsync();

    public Task ErzeugeNeusetzVorschlagAsync() =>
        Neusetzdialog.GetByRole(AriaRole.Button, new() { Name = "Vorschlag erzeugen", Exact = true }).ClickAsync();

    public Task KopiereNeusetzVorschlagAsync() =>
        Neusetzdialog.GetByRole(AriaRole.Button, new() { Name = "Kopieren", Exact = true }).ClickAsync();

    public async Task<IReadOnlyList<string>> ErzeugeNeusetzVorschlaegeAsync(int anzahl)
    {
        var vorschlaege = new List<string>();
        for (var nummer = 0; nummer < anzahl; nummer++)
        {
            await ErzeugeNeusetzVorschlagAsync();
            vorschlaege.Add(await NeuesPasswortfeld.InputValueAsync());
        }

        return vorschlaege;
    }

    public async Task<IReadOnlyList<string>> VerlaufszeilentexteAsync()
    {
        var texte = new List<string>();
        foreach (var zeile in await Verlaufszeilen.AllAsync())
        {
            var zellen = await zeile.Locator("[role=cell] > span:not(.benutzer-feldname)").AllInnerTextsAsync();
            texte.Add(string.Join(" | ", zellen));
        }

        return texte;
    }

    public Task BeantwortePasswortSetzenAsync(int status, string inhalt) =>
        seite.RouteAsync(Passwortweg, route =>
            route.FulfillAsync(new RouteFulfillOptions { Status = status, ContentType = "application/json", Body = inhalt }));

    public Task VerzoegerePasswortSetzenAsync(int millisekunden) =>
        seite.RouteAsync(Passwortweg, async route =>
        {
            await Task.Delay(millisekunden);
            await route.ContinueAsync();
        });

    public Task BrichPasswortSetzenAbAsync() => seite.RouteAsync(Passwortweg, route => route.AbortAsync("connectionreset"));

    public Task VerzoegereVerlaufAsync(int millisekunden) =>
        seite.RouteAsync(Verlaufsweg, async route =>
        {
            await Task.Delay(millisekunden);
            await route.ContinueAsync();
        });

    public Task VerzoegereVerlaufVonAsync(string kuerzel, int millisekunden) =>
        seite.RouteAsync(new Regex($"/api/benutzer/{kuerzel}/verlauf"), async route =>
        {
            await Task.Delay(millisekunden);
            await route.ContinueAsync();
        });

    // Ein zweites Absenden am Formular vorbei an Knopf und Feld (requestSubmit): prüft die Sendesperre selbst, nicht nur den gesperrten Knopf.
    public Task SendeFormularErneutAsync() =>
        seite.EvaluateAsync("() => document.querySelector('#benutzer-neusetzen-dialog form').requestSubmit()");

    // Namen der Spaltenüberschriften im Zugänglichkeitsbaum der Verlaufstabelle (nicht die sichtbaren Texte).
    public async Task<IReadOnlyList<string>> VerlaufsueberschriftenImBaumAsync()
    {
        var ueberschriften = Verlaufstabelle.GetByRole(AriaRole.Columnheader);
        var anzahl = await ueberschriften.CountAsync();
        var namen = new List<string>();
        for (var nummer = 0; nummer < anzahl; nummer++)
        {
            namen.Add(await ueberschriften.Nth(nummer).EvaluateAsync<string>("element => element.textContent.trim()"));
        }

        return namen;
    }

    public ILocator Verlaufstabelle => seite.Locator("#benutzer-verlauf-tabelle");

    public Task BeantworteVerlaufAsync(int status, string inhalt) =>
        seite.RouteAsync(Verlaufsweg, route =>
            route.FulfillAsync(new RouteFulfillOptions { Status = status, ContentType = "application/json", Body = inhalt }));

    public async Task<List<string>> SammleGesendetePasswortkoerperAsync(Func<Task> handlung)
    {
        var koerper = new List<string>();
        void Merke(object? _, IRequest anfrage)
        {
            if (anfrage.Method == "PUT" && Passwortweg.IsMatch(anfrage.Url))
            {
                var inhalt = "";
                if (anfrage.PostData is not null)
                {
                    inhalt = anfrage.PostData;
                }

                lock (koerper)
                {
                    koerper.Add(inhalt);
                }
            }
        }

        seite.Request += Merke;
        try
        {
            await handlung();
        }
        finally
        {
            seite.Request -= Merke;
        }

        return koerper;
    }

    public Task<string> WertDesNeuenPasswortfeldsImDomAsync() => seite.EvaluateAsync<string>(
        "() => document.getElementById('benutzer-neues-passwort').getAttribute('value') || ''");

    // Hält fest, wie die Seite beim Wiederherstellen aus dem Rückwärts-Cache aussieht, bevor etwas nachlädt (vgl. Keymaske).
    public Task BeobachteWiederherstellungAusDemCacheAsync() => seite.AddInitScriptAsync("""
        addEventListener('pageshow', ereignis => {
          sessionStorage.setItem('__pageshow', String(ereignis.persisted));
          if (!ereignis.persisted) { return; }
          setTimeout(() => {
            const felder = ['benutzer-passwort', 'benutzer-neues-passwort'].map(id => document.getElementById(id));
            sessionStorage.setItem('__wiederhergestellt', JSON.stringify({
              werte: felder.map(feld => feld ? feld.value : ''),
              offen: ['benutzer-anlegen-dialog', 'benutzer-neusetzen-dialog'].filter(id => document.getElementById(id).open)
            }));
          }, 0);
        });
        """);

    public async Task<string> WarteAufWiederherstellungAusDemCacheAsync()
    {
        var ende = DateTime.UtcNow.AddSeconds(10);
        while (DateTime.UtcNow < ende)
        {
            try
            {
                var roh = await seite.EvaluateAsync<string?>("() => sessionStorage.getItem('__wiederhergestellt')");
                if (roh is not null)
                {
                    return roh;
                }
            }
            catch (PlaywrightException)
            {
                // Das Dokument wird gerade ersetzt; gleich noch einmal lesen.
            }

            await Task.Delay(50);
        }

        throw new TimeoutException("Die Seite kam nicht aus dem Rückwärts-Cache zurück.");
    }

    public Task WarteAsync(int millisekunden) => seite.WaitForTimeoutAsync(millisekunden);

    public Task VerlasseZuFremdemDokumentAsync() => seite.GotoAsync("about:blank");
}
