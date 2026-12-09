using KanbanE.AcceptanceTests.Testsprache.Boards;
using KanbanE.AcceptanceTests.Testsprache.Boards.Rechte;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Boards;

[TestFixture]
[Category("Akzeptanz")]
[Category("Browser")]
public sealed class BoardDuplizierenImBrowserTests
{
    private const string Vorschlag = "Vorlage Projekt (Kopie)";

    [Test]
    public async Task Wenn_Mira_den_Vorschlag_bestaetigt_dann_oeffnet_sich_die_leere_Kopie_und_die_Adresse_bleibt_eindeutig()
    {
        await using var fall = await BoardDuplizieren.GegebenMirasVorlageAsync(mitInhalt: true);
        await using var seite = await fall.GegebenMiraOeffnetDieVorlageImBrowserAsync();
        await seite.Boardsicht.ZeigtSpaltenAsync(("Eingang", "5"), ("Arbeit", "0"), ("Fertig", "0"));
        await seite.Boardkopie.OeffneImUmschalterAsync();
        await seite.Boardkopie.SchlaegtMarkiertenTitelVorAsync(Vorschlag);
        await seite.Boardkopie.SendeVorschlagAsync();

        await seite.Boardsicht.AdresseEndetAufAsync("#/board/vorlage-projekt-kopie");
        await seite.Boardsicht.ZeigtSpaltenAsync(("Eingang", "0"), ("Arbeit", "0"), ("Fertig", "0"));
        await seite.Boardumschalter.ZeigtAktuellAsync(Vorschlag);
        await seite.Boardsicht.UeberschriftIstFokussiertAsync(Vorschlag);

        await seite.Boardsicht.WechsleZurAdresseAsync("#/board/vorlage-projekt");
        await seite.Boardsicht.ZeigtTitelAsync("Vorlage Projekt");
        await seite.Boardkopie.OeffneImUmschalterAsync();
        await seite.Boardkopie.SendeVorschlagAsync();
        await seite.Boardkopie.MeldetBelegteAdresseAsync("vorlage-projekt-kopie", Vorschlag);
        await seite.Boardkopie.SchliesseMitEscapeAsync(inAllgemein: false);
    }

    [Test]
    public async Task Wenn_Mira_aus_Allgemein_dupliziert_dann_oeffnet_sich_derselbe_Dialog_und_Fokus_kehrt_zurueck()
    {
        await using var fall = await BoardDuplizieren.GegebenMirasVorlageAsync();
        await using var seite = await fall.GegebenMiraOeffnetDieVorlageImBrowserAsync();
        await seite.Boardkopie.OeffneInAllgemeinAsync();
        await seite.Boardkopie.SchlaegtMarkiertenTitelVorAsync(Vorschlag);
        await seite.Boardkopie.SchliesseInAllgemeinZweimalOhnePostUndBestaetigeDanachAsync();
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task Wenn_die_Antwort_aussteht_dann_senden_Doppelklick_und_Enter_nicht_erneut_und_Schliessen_bricht_nicht_ab(bool ueberSchliessen)
    {
        await using var fall = await BoardDuplizieren.GegebenMirasVorlageAsync();
        await using var seite = await fall.GegebenMiraOeffnetDieVorlageImBrowserAsync();
        await seite.Boardkopie.OeffneImUmschalterAsync();
        await seite.Boardkopie.SendeEinmalUndSchliesseWaehrendDerAnfrageAsync(ueberSchliessen);
        await seite.Boardsicht.UeberschriftIstFokussiertAsync(Vorschlag);
    }

    [TestCase("mi", true)]
    [TestCase("tk", false)]
    [TestCase("jb", false)]
    public async Task Wenn_ein_Board_offen_ist_dann_sieht_nur_seine_Administration_den_Einstieg(string kuerzel, bool darfDuplizieren)
    {
        await using var welt = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        await welt.GegebenHatAsync("tk", "bearbeiten");
        await welt.GegebenHatAsync("jb", "eingeladen");
        await using var seite = await welt.MeldeImBrowserAnAsync(kuerzel);
        await seite.Boardsicht.WechsleZurAdresseAsync("#/board/entwicklung");
        await seite.Boardsicht.ZeigtTitelAsync("Entwicklung");
        await seite.Boardkopie.ZeigeMoeglichkeitImUmschalterAsync(darfDuplizieren);
    }

    [Test]
    public async Task Wenn_der_Kopierweg_abweist_dann_benennt_der_Dialog_jeden_Fehler_in_Worten()
    {
        await using var fall = await BoardDuplizieren.GegebenMirasVorlageAsync();
        var beschrieben = await fall.BeschriebeneFehlercodesAsync();
        var fehler = new (int Status, string Code, string Text, bool AmFeld, bool Sperrt, bool Erneut)[]
        {
            (400, "anfrage.ungueltig", "Die Anfrage zum Duplizieren war ungültig.", false, false, false),
            (400, "board.titel-leer", "Bitte einen Titel eingeben.", true, false, false),
            (400, "board.titel-zu-lang", "Der Titel ist zu lang — höchstens 100 Zeichen.", true, false, false),
            (400, "board.titel-ungueltig", "Gib einen Titel mit 1 bis 100 Zeichen ohne Steuerzeichen ein.", true, false, false),
            (400, "board.titel-ohne-adresse", "Aus diesem Titel entsteht keine Adresse — er braucht mindestens einen der Buchstaben a–z, ä, ö, ü, ß oder eine Ziffer.", true, false, false),
            (403, "recht.fehlt", "Nur Administratoren dieses Boards und der Superadmin dürfen es duplizieren.", false, true, false),
            (403, "anmeldung.sitzung-erforderlich", "Melde dich im Browser an, um das Board zu duplizieren.", false, false, false),
            (403, "herkunft.unzulaessig", "Die Aktion wurde abgewiesen. Öffne kanbanE direkt und versuche es dort erneut.", false, false, false),
            (404, "board.nicht-gefunden", "Die Vorlage ist nicht verfügbar.", false, true, false),
            (409, "board.adresse-vergeben", "Es gibt schon ein Board unter der Adresse belegt. Wähle einen anderen Titel.", true, false, false),
            (408, "anfrage.zu-langsam", "Die Übertragung hat zu lange gedauert. Sende die Anfrage erneut.", false, false, false),
            (409, "einrichtung.offen", "Die Einrichtung von kanbanE ist noch nicht abgeschlossen.", false, false, false),
            (409, "einrichtung.ablage-fehlt", "Die Einrichtung von kanbanE ist noch nicht abgeschlossen.", false, false, false),
            (413, "anfrage.zu-gross", "Die Anfrage zum Duplizieren ist zu groß.", false, false, false),
            (415, "anfrage.kein-json", "Das Format der Anfrage wird nicht unterstützt.", false, false, false),
            (500, "", "Der Server konnte das Duplizieren nicht bestätigen. Die Kopie kann trotzdem angelegt worden sein.", false, false, true),
            (0, "", "Das Duplizieren konnte nicht bestätigt werden. Die Kopie kann trotzdem angelegt worden sein.", false, false, true)
        };
        string[] zentraleMeldungen = ["anmeldung.erforderlich", "passwort.wechsel-erforderlich"];
        Assert.That(beschrieben.Except(zentraleMeldungen), Is.EquivalentTo(fehler.Where(probe => probe.Code.Length > 0).Select(probe => probe.Code)));
        await using var seite = await fall.GegebenMiraOeffnetDieVorlageImBrowserAsync();
        foreach (var (status, code, text, amFeld, sperrt, erneut) in fehler)
        {
            await seite.Boardkopie.PruefeFehlerAsync(status, code, text, amFeld, sperrt, erneut);
        }
    }

    [TestCase(401, "anmeldung.erforderlich", "Deine Sitzung ist abgelaufen.")]
    [TestCase(403, "passwort.wechsel-erforderlich", "Dein Passwort hat der Superadmin vergeben. Ändere es jetzt.")]
    public async Task Wenn_die_Sitzungsgrenze_abweist_dann_uebernimmt_die_bestehende_Browserbehandlung(int status, string code, string meldung)
    {
        await using var fall = await BoardDuplizieren.GegebenMirasVorlageAsync();
        await using var seite = await fall.GegebenMiraOeffnetDieVorlageImBrowserAsync();
        await seite.Boardkopie.ZeigtZentraleAbweisungAsync(status, code, meldung);
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task Wenn_der_Ausgang_unbestaetigt_ist_dann_sendet_nur_die_manuelle_Wiederholung(bool netz)
    {
        await using var fall = await BoardDuplizieren.GegebenMirasVorlageAsync();
        await using var seite = await fall.GegebenMiraOeffnetDieVorlageImBrowserAsync();
        await seite.Boardkopie.VersucheNurVonHandNochEinmalAsync(netz);
        await seite.Boardsicht.UeberschriftIstFokussiertAsync(Vorschlag);
    }

    [TestCase(1120, false)]
    [TestCase(1120, true)]
    [TestCase(360, false)]
    [TestCase(360, true)]
    [TestCase(320, false)]
    [TestCase(320, true)]
    public async Task Wenn_der_Vorlagentitel_100_Codepunkte_hat_dann_bleibt_der_Zusatz_und_der_Dialog_passt_mit_Tastatur(int breite, bool dunkel)
    {
        await using var fall = await BoardDuplizieren.GegebenMirasVorlageAsync();
        var titel = "Plan " + string.Concat(Enumerable.Repeat("🚀", 95));
        var erwartet = "Plan " + string.Concat(Enumerable.Repeat("🚀", 87)) + " (Kopie)";
        await fall.GegebenVorlagentitelAsync(titel);
        await using var seite = await fall.GegebenMiraOeffnetDieVorlageImBrowserAsync(new Darstellung(breite < 600, dunkel));
        await seite.Boardkopie.OeffneMitTastaturAsync(breite);
        await seite.Boardkopie.SchlaegtMarkiertenTitelVorAsync(erwartet);
        await seite.Boardkopie.PruefeTabkreisUndBreiteAsync();
        await seite.Boardkopie.AendereTitelAsync("Kopie per Tastatur");
        await seite.Boardkopie.SendeVorschlagAsync();
        await seite.Boardsicht.UeberschriftIstFokussiertAsync("Kopie per Tastatur");
    }

    [Test]
    public async Task Wenn_die_Vorlage_Markup_im_Titel_hat_dann_zeigen_Dialog_und_Kopie_ihn_als_Text()
    {
        const string vorlage = "<img src=x onerror=\"window.__x=1\">";
        await using var fall = await BoardDuplizieren.GegebenMirasVorlageAsync();
        await fall.GegebenVorlagentitelAsync(vorlage);
        await using var seite = await fall.GegebenMiraOeffnetDieVorlageImBrowserAsync();
        await seite.Boardkopie.OeffneImUmschalterAsync();
        await seite.Boardkopie.ZeigtVorlageNurAlsTextAsync(vorlage);
        await seite.Boardkopie.SchlaegtMarkiertenTitelVorAsync(vorlage + " (Kopie)");
        await seite.Boardkopie.SendeVorschlagAsync();
        await seite.Boardkopie.ZeigtKopieNurAlsTextAsync(vorlage + " (Kopie)");
    }

    [Test]
    public async Task Wenn_im_Umschalter_ein_anderes_Board_markiert_ist_dann_bleibt_das_offene_Board_die_Vorlage()
    {
        await using var fall = await BoardAnsehen.GegebenMiHatEntwicklungAngelegtAsync();
        await fall.GegebenMiHatAngelegtAsync("Andere Vorlage");
        await using var seite = await fall.WennMiImBrowserOeffnetAsync("/#/board/entwicklung");
        await seite.Boardsicht.ZeigtTitelAsync("Entwicklung");
        await seite.Boardwechsel.OeffneAsync();
        await seite.Boardwechsel.SucheAsync("Andere Vorlage");
        await seite.Boardwechsel.ZeigtBoardsAsync("Andere Vorlage");
        await seite.Boardwechsel.TasteAsync("ArrowDown");
        await seite.Boardkopie.OeffneAusOffenemUmschalterAsync();
        await seite.Boardkopie.SchlaegtMarkiertenTitelVorAsync("Entwicklung (Kopie)");
        await seite.Boardkopie.SchliesseMitEscapeAsync(inAllgemein: false);
        await seite.Boardwechsel.ZeigtBoardsAsync("Andere Vorlage");
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Wenn_Mira_das_Administrationsrecht_verliert_dann_fuehrt_Escape_zum_Umschalter(bool inAllgemein)
    {
        await using var welt = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        await welt.GegebenHatAsync("tk", "administrator");
        await using var seite = await welt.MeldeImBrowserAnAsync("mi");
        await seite.Boardkopie.WarteBeimOeffnenAufDenStromAsync(() => seite.Boardsicht.WechsleZurAdresseAsync("#/board/entwicklung"));
        await seite.Boardsicht.ZeigtTitelAsync("Entwicklung");
        if (inAllgemein)
        {
            await seite.Boardkopie.WarteBeimOeffnenAufDenStromAsync(seite.Boardkopie.OeffneInAllgemeinAsync);
        }
        else
        {
            await seite.Boardkopie.OeffneImUmschalterAsync();
        }
        await seite.Boardkopie.SchlaegtMarkiertenTitelVorAsync("Entwicklung (Kopie)");
        var stufenwechsel = await welt.WennGibtAsync("tk", "mi", "bearbeiten");
        Assert.That(stufenwechsel.Status, Is.EqualTo(200), stufenwechsel.Inhalt);
        await seite.Boardkopie.SchliesstNachRechteverlustZumUmschalterAsync(inAllgemein);
    }

    [Test]
    public async Task Wenn_der_Superadmin_nicht_auf_der_Vorlage_eingetragen_ist_dann_sieht_er_beide_Einstiege()
    {
        await using var welt = await BoardAnlegen.GegebenMiOhneBoardAsync();
        await using var seite = await welt.GegebenDerSuperadminImBrowserAsync();
        await seite.Boardkopie.ZeigeMoeglichkeitImUmschalterAsync(darfDuplizieren: false);
        var angelegt = await welt.WennMiPerApiAnlegtAsync("Vorlage Projekt");
        BoardAnlegen.DannIstDasBoardAngelegt(angelegt, "Vorlage Projekt", "vorlage-projekt");
        await seite.OeffneAsync("/#/board/vorlage-projekt");
        await seite.Boardkopie.OeffneImUmschalterAsync();
        await seite.Boardkopie.SchlaegtMarkiertenTitelVorAsync(Vorschlag);
        await seite.Boardkopie.SchliesseMitEscapeAsync(inAllgemein: false);
        await seite.OeffneAsync("/#/board/vorlage-projekt/allgemein");
        await seite.Boardkopie.OeffneVonAllgemeinAusAsync();
        await seite.Boardkopie.SchlaegtMarkiertenTitelVorAsync(Vorschlag);
        await seite.Boardkopie.SendeVorschlagAsync();
        await seite.Boardsicht.UeberschriftIstFokussiertAsync(Vorschlag);
    }

}
