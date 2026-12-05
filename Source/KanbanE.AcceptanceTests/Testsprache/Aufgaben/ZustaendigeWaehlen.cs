using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Aufgaben;

internal sealed class ZustaendigeWaehlen(AufgabeAnlegen aufgaben, Anmeldeseite seite) : IAsyncDisposable
{
    private const string Titel = "Login reparieren";
    private const string Spalte = "Zu erledigen";
    private readonly Zustaendigenauswahl _auswahl = seite.Zustaendigenauswahl;
    private readonly TaskCompletionSource _anlegenUnterwegs = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _anlegenFreigabe = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private Aufgabendialog Dialog => seite.Aufgabendialog;

    public static Task<ZustaendigeWaehlen> GegebenMiMit300PersonenAsync() =>
        GegebenMiImDialogAsync(async aufgaben =>
        {
            await LegeKollegenAnAsync(aufgaben);
            var weitere = Personenverzeichnisbestand.Nummeriert("Person", "p", 293, "agent");
            await Personenverzeichnisbestand.LegeAnAsync(aufgaben.Testdatenbank, weitere);
            var bestand = await Personenverzeichnisbestand.AnzahlAsync(aufgaben.Testdatenbank, "Person");
            Assert.That(bestand, Is.EqualTo(300));
        });

    public static Task<ZustaendigeWaehlen> GegebenMiMitKollegenAsync() => GegebenMiImDialogAsync(LegeKollegenAnAsync);

    public static Task<ZustaendigeWaehlen> GegebenMiMitDreiGleichnamigenAsync() =>
        GegebenMiImDialogAsync(aufgaben => Personenverzeichnisbestand.LegeAnAsync(aufgaben.Testdatenbank,
        [
            new("ma", "Alex Beispiel", "human"),
            new("mb", "Alex Beispiel", "human", "alex.beispiel"),
            new("mc", "Alex Beispiel", "agent")
        ]));

    public static Task<ZustaendigeWaehlen> GegebenMiMitStillgelegtemAgentenAsync() =>
        GegebenMiImDialogAsync(aufgaben => aufgaben.GegebenEinStillgelegterAgentAsync("alt", "Alter Agent"));

    public static Task<ZustaendigeWaehlen> GegebenMiMitEinemNamenMitWinkelklammernAsync() =>
        GegebenMiImDialogAsync(aufgaben => Personenverzeichnisbestand.LegeAnAsync(aufgaben.Testdatenbank, [new("mk", "<img src=x>", "agent")]));

    public static Task<ZustaendigeWaehlen> GegebenMiMit25PassendenPersonenAsync(int breite, bool dunkel) =>
        GegebenMiImDialogAsync(aufgaben =>
        {
            var passende = Personenverzeichnisbestand.Nummeriert("Entwurf", "p", 25, "agent");
            return Personenverzeichnisbestand.LegeAnAsync(aufgaben.Testdatenbank, passende);
        }, new Darstellung(false, dunkel), breite);

    private static async Task LegeKollegenAnAsync(AufgabeAnlegen aufgaben)
    {
        Verzeichnisperson[] kollegen =
        [
            new("entw", "Entwickler", "agent"),
            new("ck", "Clara Kentner", "human", "clara.kentner"),
            new("vl", "Vincent Lohr", "human", "vincent.lohr"),
            new("xyk", "Kollege X", "agent")
        ];
        await Personenverzeichnisbestand.LegeAnAsync(aufgaben.Testdatenbank, kollegen);
        await Personenverzeichnisbestand.BenenneAsync(aufgaben.Testdatenbank, "jb", "Jonas Bauer");
    }

    private static async Task<ZustaendigeWaehlen> GegebenMiImDialogAsync(Func<AufgabeAnlegen, Task> personenAnlegen,
        Darstellung? darstellung = null, int? breite = null)
    {
        var aufgaben = await AufgabeAnlegen.GegebenMichaelaMitKuerzelMiAufEntwicklungAsync();
        try
        {
            await personenAnlegen(aufgaben);
            var seite = await aufgaben.GegebenMiImBrowserAufEntwicklungAsync(darstellung);
            var fall = new ZustaendigeWaehlen(aufgaben, seite);
            try
            {
                await fall.OeffneDialogAsync(breite);
                return fall;
            }
            catch
            {
                await seite.DisposeAsync();
                throw;
            }
        }
        catch
        {
            await aufgaben.DisposeAsync();
            throw;
        }
    }

    private async Task OeffneDialogAsync(int? breite)
    {
        if (breite is int pixel)
        {
            await _auswahl.SetzeBreiteAsync(pixel);
        }

        await Dialog.OeffneMitNAsync();
        await Dialog.ZustaendigeSindAsync("mi");
        await Dialog.TippeTitelAsync(Titel);
    }

    public Task WennMiDasSuchstueckAnhaengtAsync(string text) => _auswahl.TippeAsync("mi, " + text);
    public Task WennMiHinterIhrKuerzelTipptAsync(string text) => _auswahl.TippeAmEndeAsync(text);
    public Task WennMiZustaendigeEintraegtAsync(string text) => _auswahl.TippeAsync(text);
    public Task WennMiDenErstenTrefferMitEnterWaehltAsync() => _auswahl.WaehleErstenMitEnterAsync();
    public Task WennMiEscapeDruecktAsync() => _auswahl.EscapeAsync();
    public Task WennMiTabDruecktAsync() => _auswahl.TabAsync();
    public Task WennMiEnterDruecktAsync() => _auswahl.EnterAsync();
    public Task WennMiAnlegtAsync() => Dialog.LegeAnAsync();
    public Task WennMiAnlegtUndOffenLaesstAsync() => Dialog.LegeAnUndLasseOffenAsync();
    public Task WennMiDenTrefferAnklicktAsync(string person) => _auswahl.KlickeAsync(person);
    public Task GegebenDieSucheFaelltAusAsync(int status) => _auswahl.LenkeSucheUmAsync(status);
    public Task GegebenDieSucheLiefertKeinMitBenutzerAsync() =>
        _auswahl.LiefereSucheAsync("""{"treffer":[{"kuerzel":"ma","name":"Alex Beispiel","art":"human"}],"mehr":false}""");
    public Task GegebenDieSucheNachEWirdAufgehaltenAsync() => _auswahl.HalteAntwortZuAnAsync("e");
    public Task GegebenDieSucheNachCkWirdAufgehaltenAsync() => _auswahl.HalteAntwortZuAnAsync("ck");
    public Task WennMiDenErstenTrefferAktiviertUndEnterHaeltAsync(int wiederholungen, string? zwischentaste = null) =>
        _auswahl.AktiviereErstenUndHalteEnterAsync(wiederholungen, zwischentaste);
    public Task WennMiEscapeHaeltAsync(int wiederholungen, string? zwischentaste = null) => _auswahl.HalteEscapeAsync(wiederholungen, zwischentaste);
    public Task GegebenDasAnlegenWartetAufFreigabeAsync() => Dialog.HalteAnlegenAnAsync(Aufgabenausgang.Angelegt, _anlegenUnterwegs, _anlegenFreigabe);
    public Task GegebenAnlegeanfragenWerdenGezaehltAsync() => Dialog.ZaehleAnlegeanfragenAsync();
    public Task DannIstDieSucheNachEUnterwegsAsync() => _auswahl.WarteAufAlteSucheAsync();
    public Task DannIstDieSucheNachCkUnterwegsAsync() => _auswahl.WarteAufAlteSucheAsync();
    public Task WennDieAntwortZuEAnkommtAsync() => _auswahl.GibAlteAntwortFreiAsync();
    public Task WennDieAntwortZuCkAnkommtAsync() => _auswahl.GibAlteAntwortFreiAsync();
    public Task DannBleibtDieAuswahlLeerAsync() => _auswahl.IstLeerAsync();
    public Task DannIstNochKeinTrefferAktivAsync() => _auswahl.KeinAktiverTrefferAsync();
    public Task DannIstDerDialogGeschlossenAsync() => Dialog.IstZuAsync();
    public Task DannIstDieAnmeldeseiteSichtbarAsync() => Dialog.AnmeldeseiteIstSichtbarAsync();
    public Task DannWirdAngesagtAsync(string text) => _auswahl.ZeigtAnsageAsync(text);
    public Task DannSind20TrefferErreichbarAsync() => _auswahl.ZwanzigTrefferSindErreichbarAsync();
    public Task DannIstDieAuswahlGeschlossenAsync(string feldtext, bool fokusImFeld = true) => _auswahl.IstGeschlossenAsync(feldtext, fokusImFeld);
    public Task DannErscheintDerNameAlsTextAsync() => _auswahl.NameIstKeinMarkupAsync("<img src=x> · mk · Agent");
    public void DannWurdeNochNichtGesendet() => Assert.That(Dialog.Anlegeanfragen, Is.Zero);
    public void DannWurdeGenauEinmalGesendet() => Assert.That(Dialog.Anlegeanfragen, Is.EqualTo(1));

    public async Task DannErscheinenDieDreiTrefferAsync()
    {
        await _auswahl.ZeigtTrefferAsync("Entwickler · entw · Agent", "Clara Kentner · ck · Mensch", "Vincent Lohr · vl · Mensch");
        await _auswahl.ZeigtAnsageAsync("3 Treffer.");
    }

    public async Task DannErscheinenDieZweiTrefferZuCkAsync()
    {
        await _auswahl.ZeigtTrefferAsync("Clara Kentner · ck · Mensch", "Entwickler · entw · Agent");
        await _auswahl.ZeigtAnsageAsync("2 Treffer.");
    }

    public async Task DannIstDasKuerzelUnbekanntAsync(string feldtext)
    {
        await Dialog.ZeigtZustaendigenfehlerAsync("Mindestens ein Kürzel ist unbekannt.", feldtext);
        await Dialog.TitelIstAsync(Titel);
    }

    public Task DannIstDerAgentStillgelegtAsync() => Dialog.ZeigtStillgelegteAsync(["alt"],
        "alt ist stillgelegt und kann nicht zuständig werden. Entferne das Kürzel oder wähle eine andere Person.", Titel, "mi, alt");

    public async Task DannIstNochKeineAufgabeAngelegtAsync()
    {
        var karten = await aufgaben.KartenAsync(Spalte);
        Assert.That(karten, Is.Empty);
    }

    public async Task DannNennenAnzeigeUndOptionsnameDieArtenAsync()
    {
        await _auswahl.ZeigtTrefferAsync("Alex Beispiel · ma · abgebildet", "Alex Beispiel · mb · Mensch", "Alex Beispiel · mc · Agent");
        await _auswahl.ZeigtOptionenMitNamenAsync("Alex Beispiel, ma, abgebildet", "Alex Beispiel, mb, Mensch", "Alex Beispiel, mc, Agent");
    }

    public async Task DannNenntDieAuswahlEinenMenschenAsync()
    {
        await _auswahl.ZeigtTrefferAsync("Alex Beispiel · ma · Mensch");
        await _auswahl.ZeigtOptionenMitNamenAsync("Alex Beispiel, ma, Mensch");
    }

    public async Task DannIstDieAuswahlBeimSendenSchonGeschlossenAsync()
    {
        await _anlegenUnterwegs.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await _auswahl.IstLeerAsync();
        await _auswahl.ZustaendigeSindNurLesbarAsync();
        await Dialog.ZeigtSendenAsync(Titel);
    }

    public async Task WennDasAnlegenWeiterlaeuftAsync()
    {
        _anlegenFreigabe.TrySetResult();
        await Dialog.TitelIstAsync("");
    }

    public async Task DannTraegtDieKarteAsync(string kuerzel)
    {
        await seite.Boardsicht.ZeigtAufgabenAsync(0, ("#1", Titel, kuerzel));
        var karten = await aufgaben.KartenAsync(Spalte);
        Assert.That(karten.Select(karte => (karte.Titel, karte.Zustaendige)), Is.EqualTo(new[] { (Titel, kuerzel) }));
    }

    public async Task WennMiDenWartezustandVerlaesstAsync(bool anlegen)
    {
        if (anlegen)
        {
            await _auswahl.TippeAsync("mi");
            await Dialog.LegeAnUndLasseOffenAsync();
            await Dialog.TitelIstAsync("");
            return;
        }

        await _auswahl.EscapeAsync();
        await Dialog.IstZuAsync();
    }

    public async Task DannBleibtDieAuswahlZurueckgesetztAsync(bool anlegen)
    {
        if (!anlegen)
        {
            await Dialog.OeffneMitNAsync();
        }

        await _auswahl.IstLeerAsync();
    }

    public async ValueTask DisposeAsync()
    {
        _anlegenFreigabe.TrySetResult();
        try
        {
            await seite.DisposeAsync();
        }
        finally
        {
            await aufgaben.DisposeAsync();
        }
    }
}
