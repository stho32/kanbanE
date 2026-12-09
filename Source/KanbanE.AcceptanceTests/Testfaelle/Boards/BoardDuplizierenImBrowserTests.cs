using KanbanE.AcceptanceTests.Testsprache.Boards;
using KanbanE.AcceptanceTests.Testsprache.Boards.Rechte;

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
        await seite.Boardkopie.SchliesseMitEscapeAsync(inAllgemein: true);
    }

    [Test]
    public async Task Wenn_die_Antwort_aussteht_dann_senden_Doppelklick_und_Enter_nicht_erneut_und_Schliessen_bricht_nicht_ab()
    {
        await using var fall = await BoardDuplizieren.GegebenMirasVorlageAsync();
        await using var seite = await fall.GegebenMiraOeffnetDieVorlageImBrowserAsync();
        await seite.Boardkopie.OeffneImUmschalterAsync();
        await seite.Boardkopie.SendeEinmalUndSchliesseWaehrendDerAnfrageAsync();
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
            (409, "einrichtung.offen", "Die Anfrage zum Duplizieren war ungültig.", false, false, false),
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

}
