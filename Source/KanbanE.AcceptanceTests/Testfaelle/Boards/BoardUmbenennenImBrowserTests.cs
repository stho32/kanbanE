using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Boards;

[TestFixture]
[Category("Akzeptanz")]
public sealed class BoardUmbenennenImBrowserTests
{
    [Test]
    public async Task Wenn_Mi_speichert_dann_folgt_nur_die_offene_Sicht_von_Entwicklung()
    {
        await using var welt = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await welt.GegebenAufgabenAsync(Enumerable.Range(1, 12).Select(nummer => $"Aufgabe {nummer}").ToArray());
        await welt.GegebenTkMitBearbeitungsrechtAsync();
        await using var mi = await welt.GegebenMiImBrowserAufEntwicklungAsync();
        await using var tk = await welt.GegebenTkImBrowserAufEntwicklungAsync();
        await using var anderesBoard = await welt.GegebenKaImBrowserAufEigenemBoardAsync();
        var anderesBoardVorher = await anderesBoard.LiesBoardkopfAsync();
        await tk.MerkeFokussierteKarteVorUmbenennungAsync("entwicklung#12");

        await mi.OeffneAllgemeinUeberEinrichtenAsync();
        await mi.SpeichereBoardtitelAsync("Bau");

        await mi.PruefeGespeichertenBoardtitelAsync("Bau");
        await tk.PruefeLiveUmbenennungAsync("Bau");
        Assert.That(await anderesBoard.LiesBoardkopfAsync(), Is.EqualTo(anderesBoardVorher));
        await using var neuGeoeffnet = await welt.GegebenTkImBrowserAufEntwicklungAsync();
        await neuGeoeffnet.Boardsicht.ZeigtTitelAsync("Bau");
    }

    [Test]
    public async Task Wenn_Mi_waehrend_eines_Entwurfs_umbenennt_dann_bleibt_der_Entwurf_des_Superadmins()
    {
        await using var welt = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await using var mi = await welt.GegebenMiImBrowserAufEntwicklungAsync();
        await using var superadmin = await welt.GegebenDerSuperadminImBrowserAufEntwicklungAsync();
        await superadmin.OeffneAllgemeinUeberEinrichtenAsync();
        await mi.OeffneAllgemeinUeberEinrichtenAsync();
        await mi.SpeichereBoardtitelAsync("Bau");
        await superadmin.PruefeAllgemeinMitTitelfeldAsync("Bau");
        await superadmin.PruefeKeinenFremdhinweisAsync();
        await superadmin.MerkeBoardtitelentwurfAsync("Bau neu");

        await mi.SpeichereBoardtitelAsync("Bau neu");
        await superadmin.PruefeBoardtitelentwurfAsync("Bau neu", "Bau neu");
        await mi.SpeichereBoardtitelAsync("Test");

        await superadmin.PruefeBoardtitelentwurfAsync("Bau neu", "Test");
        await superadmin.PruefeTitelWirdNurAlsTextAngezeigtAsync("Test");
        await superadmin.SpeichereBoardtitelAsync("Bau neu");
        await superadmin.PruefeGespeichertenBoardtitelAsync("Bau neu");
        await superadmin.PruefeKeinenFremdhinweisAsync();

        await mi.SpeichereBoardtitelAsync("Bau danach");
        await superadmin.PruefeAllgemeinMitTitelfeldAsync("Bau danach");
        await superadmin.PruefeKeinenFremdhinweisAsync();
    }

    [TestCase("Entwurf von Mira")]
    [TestCase("Bau Nord – Nachfolgeprojekt")]
    public async Task Wenn_Mi_sich_nach_401_erneut_anmeldet_dann_kehrt_ihr_Entwurf_ungespeichert_zurueck(string entwurf)
    {
        await using var welt = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await using var mi = await welt.GegebenMiImBrowserAufEntwicklungAsync();
        await mi.OeffneAllgemeinUeberEinrichtenAsync();
        await mi.EntwirfBoardtitelAsync(entwurf);

        await mi.MeldeImZweitenTabAbAsync();
        await mi.SpeichereBoardtitelOhneSitzungAsync();
        await mi.MeldeAnAsync(AnmeldenUndAbmelden.Mi, AnmeldenUndAbmelden.PasswortVonMi);

        await mi.PruefeAllgemeinMitTitelfeldAsync(entwurf);
        await mi.PruefeTitelWirdNurAlsTextAngezeigtAsync("Entwicklung");
        await PruefeKeinAutomatischesSpeichernAsync(welt, mi);
    }

    [Test]
    public async Task Wenn_sich_nach_401_der_Superadmin_statt_Mi_anmeldet_dann_verfaellt_Mis_Entwurf()
    {
        await using var welt = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await using var mi = await welt.GegebenMiImBrowserAufEntwicklungAsync();
        await mi.OeffneAllgemeinUeberEinrichtenAsync();
        await mi.EntwirfBoardtitelAsync("Entwurf von Mira");

        await mi.MeldeImZweitenTabAbAsync();
        await mi.SpeichereBoardtitelOhneSitzungAsync();
        await mi.MeldeAnAsync("superadmin", SuperadminFestlegen.Beispielpasswort);

        await mi.PruefeAllgemeinMitTitelfeldAsync("Entwicklung");
        await PruefeKeinAutomatischesSpeichernAsync(welt, mi);
    }

    [Test]
    public async Task Wenn_Mi_nach_401_nicht_mehr_Administratorin_ist_dann_wird_ihr_Entwurf_nicht_angezeigt()
    {
        await using var welt = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await using var mi = await welt.GegebenMiImBrowserAufEntwicklungAsync();
        await mi.OeffneAllgemeinUeberEinrichtenAsync();
        await mi.EntwirfBoardtitelAsync("Entwurf von Mira");
        await mi.MeldeImZweitenTabAbAsync();
        await mi.SpeichereBoardtitelOhneSitzungAsync();
        await Aufgabenbestand.SetzeStufeAsync(welt.Testdatenbank, AufgabeAnlegen.Board, AnmeldenUndAbmelden.Mi, 2);

        await mi.MeldeAnAsync(AnmeldenUndAbmelden.Mi, AnmeldenUndAbmelden.PasswortVonMi);

        await mi.PruefeAllgemeinOhneEntwurfGesperrtAsync();
        await PruefeKeinAutomatischesSpeichernAsync(welt, mi);
    }

    [Test]
    public async Task Wenn_Mi_schmal_per_Tastatur_speichert_dann_bleiben_Fokus_und_Route()
    {
        await using var welt = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await using var mi = await welt.GegebenMiImBrowserAufEntwicklungAsync();
        await mi.StelleSchmaleBoardansichtEinAsync();

        await mi.OeffneAllgemeinMitTastaturAsync();
        await mi.TippeUndSpeichereBoardtitelAsync("Bau");

        await mi.PruefeGespeichertenBoardtitelAsync("Bau");
        await mi.PruefeKeinenWaagerechtenBildlaufAsync();
        await mi.NeuLadenAsync();
        await mi.PruefeAllgemeinMitTitelfeldAsync("Bau");
        await mi.SpeichereBoardtitelAsync(" Bau ");
        await mi.PruefeUnveraendertenBoardtitelAsync("Bau");
        await mi.WechsleVonAllgemeinNachRechteUndZurueckAsync("Bau");
    }

    [TestCase("jb")]
    [TestCase("tk")]
    public async Task Wenn_eine_Sitzung_kein_Administrationsrecht_hat_dann_ist_die_Seite_auch_direkt_gesperrt(string kuerzel)
    {
        await using var welt = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await welt.GegebenJbHatAufEntwicklungDieStufeAsync(1);
        await welt.GegebenTkMitBearbeitungsrechtAsync();
        await using var benutzer = await OeffneBoardMitNiedrigerStufeAsync(welt, kuerzel);

        await benutzer.PruefeAllgemeinIstGesperrtAsync();
    }

    [TestCase("", "Bitte einen Titel eingeben.")]
    [TestCase("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
        "Der Titel ist zu lang — höchstens 100 Zeichen.")]
    [TestCase("\U0001F680", "Aus diesem Titel entsteht keine Adresse")]
    public async Task Wenn_der_Titel_abgewiesen_wird_dann_bleiben_Eingabe_und_Fokus(string titel, string meldung)
    {
        await using var welt = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await using var mi = await welt.GegebenMiImBrowserAufEntwicklungAsync();
        await mi.OeffneAllgemeinUeberEinrichtenAsync();

        await mi.SpeichereBoardtitelAsync(titel);

        await mi.PruefeTitelabweisungAmFeldAsync(titel, meldung);
    }

    [TestCase(500, "Der Server konnte das Speichern nicht bestätigen.")]
    [TestCase(0, "Das Speichern konnte nicht bestätigt werden. Der Titel kann trotzdem geändert worden sein.")]
    public async Task Wenn_Speichern_nicht_bestaetigt_wird_dann_sendet_nur_der_manuelle_Versuch_erneut(int status, string meldung)
    {
        await using var welt = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await using var mi = await welt.GegebenMiImBrowserAufEntwicklungAsync();
        await mi.OeffneAllgemeinUeberEinrichtenAsync();

        await mi.PruefeManuellesWiederholenAsync(status, meldung);
    }

    [TestCase(400, "anfrage.ungueltig", "Die Änderung wurde abgewiesen. Der Titel wurde nicht geändert.", false)]
    [TestCase(403, "recht.fehlt", "Du darfst den Titel dieses Boards nicht ändern.", true)]
    [TestCase(404, "board.nicht-gefunden", "Unter dieser Adresse gibt es kein Board, das du sehen kannst.", true)]
    [TestCase(413, "anfrage.zu-gross", "Die Speicherdaten sind zu groß. Der Titel wurde nicht geändert.", false)]
    [TestCase(415, "anfrage.kein-json", "Diese Speicherdaten werden nicht unterstützt. Der Titel wurde nicht geändert.", false)]
    public async Task Wenn_der_Server_die_Schreibung_ablehnt_dann_bleibt_der_Entwurf_verfuegbar(
        int status, string grund, string meldung, bool sperrtDasFormular)
    {
        await using var welt = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await using var mi = await welt.GegebenMiImBrowserAufEntwicklungAsync();
        await mi.OeffneAllgemeinUeberEinrichtenAsync();

        await mi.PruefeAbgewieseneSchreibungAsync(status, grund, meldung, sperrtDasFormular);
    }

    [Test]
    public async Task Wenn_der_Titel_wie_Markup_aussieht_dann_bleibt_er_im_Feld_und_im_Kopf_Klartext()
    {
        await using var welt = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await welt.GegebenAufgabenAsync("Aufgabe 1");
        await welt.GegebenTkMitBearbeitungsrechtAsync();
        await using var mi = await welt.GegebenMiImBrowserAufEntwicklungAsync();
        await using var tk = await welt.GegebenTkImBrowserAufEntwicklungAsync();
        await tk.MerkeFokussierteKarteVorUmbenennungAsync("entwicklung#1");
        await mi.OeffneAllgemeinUeberEinrichtenAsync();
        const string titel = "<img alt=\"Bau\">";

        await mi.SpeichereBoardtitelAsync(titel);

        await mi.PruefeGespeichertenBoardtitelAsync(titel);
        await mi.PruefeTitelWirdNurAlsTextAngezeigtAsync(titel);
        await tk.PruefeLiveUmbenennungAsync(titel);
    }

    [Test]
    public async Task Wenn_das_Nachlesen_fehlschlaegt_dann_bleibt_der_Kopf_bis_zum_naechsten_Weckruf()
    {
        await using var welt = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await welt.GegebenTkMitBearbeitungsrechtAsync();
        await using var tk = await welt.GegebenTkImBrowserAufEntwicklungAsync();
        await tk.Boardinfo.BlendeEinAsync();
        await tk.Boardinfo.ZeigtDenLeerenBereichAsync(darfBearbeiten: true);

        await tk.PruefeTitelNachLesefehlerAsync(() => welt.WennMiDenBoardtitelUeberDieApiSpeichertAsync("Bau"), "Entwicklung");
        await welt.WennMiDenBoardtitelUeberDieApiSpeichertAsync("Bau neu");

        await tk.Boardsicht.ZeigtTitelAsync("Bau neu");
    }

    private static async Task PruefeKeinAutomatischesSpeichernAsync(AufgabeAnlegen welt, Anmeldeseite seite)
    {
        var api = new BoardApi(welt.Instanz);
        await api.PruefeTitelAsync(AufgabeAnlegen.Board, welt.Superadmin, "Entwicklung");
        seite.PruefeNurDenAbgewiesenenSpeicherversuch();
    }

    private static Task<Anmeldeseite> OeffneBoardMitNiedrigerStufeAsync(AufgabeAnlegen welt, string kuerzel) => kuerzel switch
    {
        "jb" => welt.GegebenJbImBrowserAufEntwicklungAsync(),
        "tk" => welt.GegebenTkImBrowserAufEntwicklungAsync(),
        _ => throw new ArgumentOutOfRangeException(nameof(kuerzel))
    };
}
