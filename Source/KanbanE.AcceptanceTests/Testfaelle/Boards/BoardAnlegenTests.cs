using KanbanE.AcceptanceTests.Testsprache.Boards;

namespace KanbanE.AcceptanceTests.Testfaelle.Boards;

[TestFixture]
[Category("Akzeptanz")]
public sealed class BoardAnlegenTests
{
    [TestCase("Entwicklung", "entwicklung")]
    [TestCase("Käse & Öl!", "kaese-oel")]
    public async Task Wenn_mi_ein_Board_anlegt_dann_hat_es_Adresse_Standardspalten_Nummernkreis_und_Administrator(string titel, string slug)
    {
        await using var fall = await BoardAnlegen.GegebenMiOhneBoardAsync();
        var antwort = await fall.WennMiPerApiAnlegtAsync(titel);

        BoardAnlegen.DannIstDasBoardAngelegt(antwort, titel, slug);
        await fall.DannSindBoardsGespeichertAsync(1);
    }

    [Test]
    public async Task Wenn_der_Superadmin_ein_Board_anlegt_dann_ist_er_Administrator_ohne_Rechtezeile()
    {
        await using var fall = await BoardAnlegen.GegebenMiOhneBoardAsync();

        var antwort = await fall.WennDerSuperadminPerApiAnlegtAsync("Entwicklung");

        BoardAnlegen.DannIstDasBoardAngelegt(antwort, "Entwicklung", "entwicklung");
        await fall.DannSindBoardsGespeichertAsync(1, 0);
    }

    [Test]
    public async Task Wenn_eine_Adresse_vergeben_ist_dann_bleibt_es_bei_einem_Board()
    {
        await using var fall = await BoardAnlegen.GegebenMiOhneBoardAsync();
        var erstes = await fall.WennMiPerApiAnlegtAsync("Entwicklung");
        BoardAnlegen.DannIstDasBoardAngelegt(erstes, "Entwicklung", "entwicklung");

        var doppeltes = await fall.WennMiPerApiAnlegtAsync("entwicklung!");

        BoardAnlegen.DannWurdeAbgewiesen(doppeltes, 409, "board.adresse-vergeben", "entwicklung");
        await fall.DannSindBoardsGespeichertAsync(1);
    }

    [Test]
    public async Task Wenn_20_Clients_gleichzeitig_anlegen_dann_antwortet_die_API_einmal_201_und_19_mal_409()
    {
        await using var fall = await BoardAnlegen.GegebenMiOhneBoardAsync();

        await fall.WennClientsGleichzeitigAnlegenAsync("Entwicklung", 20);

        await fall.DannSindBoardsGespeichertAsync(1);
    }

    [Test]
    public async Task Wenn_ein_Titel_ungueltig_ist_dann_entsteht_nichts_und_100_Codepunkte_sind_erlaubt()
    {
        await using var fall = await BoardAnlegen.GegebenMiOhneBoardAsync();
        (string Titel, string Grund)[] beispiele =
        [
            ("", "leer"), ("   ", "leer"), ("!!!", "ohne-adresse"), ("日本語", "ohne-adresse"),
            (new string('a', 101), "zu-lang")
        ];
        foreach (var (titel, grund) in beispiele)
        {
            var antwort = await fall.WennMiPerApiAnlegtAsync(titel);
            BoardAnlegen.DannWurdeAbgewiesen(antwort, 400, $"board.titel-{grund}");
        }

        await fall.DannSindBoardsGespeichertAsync(0);
        var grenzwert = "A" + string.Concat(Enumerable.Repeat("\U0001F6E0", 99));
        var gueltig = await fall.WennMiPerApiAnlegtAsync(grenzwert);
        BoardAnlegen.DannIstDasBoardAngelegt(gueltig, grenzwert, "a");
        await fall.DannSindBoardsGespeichertAsync(1);
    }

    // R00061 K3, B0691.
    [Test]
    public async Task Wenn_mi_ein_Board_mit_Steuer_Richtungs_oder_Nullbreitenzeichen_anlegt_dann_400_board_titel_ungueltig_und_Entwicklung_2_entsteht()
    {
        await using var fall = await BoardAnlegen.GegebenMiOhneBoardAsync();
        BoardAnlegen.DannIstDasBoardAngelegt(await fall.WennMiPerApiAnlegtAsync("Alt"), "Alt", "alt");
        BoardAnlegen.DannIstDasBoardAngelegt(await fall.WennMiPerApiAnlegtAsync("Neu"), "Neu", "neu");

        foreach (var titel in new[] { "A\nB", "A\u202EB", "A\u200B" })
        {
            var antwort = await fall.WennMiPerApiAnlegtAsync(titel);
            BoardAnlegen.DannWurdeAbgewiesen(antwort, 400, "board.titel-ungueltig");
        }

        await fall.DannSindBoardsGespeichertAsync(2);
        BoardAnlegen.DannIstDasBoardAngelegt(await fall.WennMiPerApiAnlegtAsync("Entwicklung 2"), "Entwicklung 2", "entwicklung-2");
        await fall.DannSindBoardsGespeichertAsync(3);
    }

    [Test]
    public async Task Wenn_Sitzung_oder_eigene_Herkunft_fehlt_dann_wird_kein_Board_angelegt()
    {
        await using var fall = await BoardAnlegen.GegebenMiOhneBoardAsync();
        var anonym = await fall.WennEinAnonymerClientAnlegtAsync();
        var fremd = await fall.WennMiPerApiAnlegtAsync("Entwicklung", "https://fremd.example");

        BoardAnlegen.DannWurdeAbgewiesen(anonym, 401, "anmeldung.erforderlich");
        BoardAnlegen.DannWurdeAbgewiesen(fremd, 403, "herkunft.unzulaessig");
        await fall.DannSindBoardsGespeichertAsync(0);
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Wenn_der_Anfragerumpf_die_Grenze_ueberschreitet_dann_entsteht_kein_Board(bool gestueckelt)
    {
        await using var fall = await BoardAnlegen.GegebenMiOhneBoardAsync();
        const string json = "{\"titel\":\"Entwicklung\"}";
        var grenze = json.PadRight(16 * 1024);
        var zuGross = await fall.WennMiEinenRumpfSendetAsync(grenze + " ", "application/json", gestueckelt);

        BoardAnlegen.DannWurdeAbgewiesen(zuGross, 413, "anfrage.zu-gross");
        await fall.DannStehtImProtokollAsync("board.abgewiesen", "Warning", "inhalt-zu-gross");
        await fall.DannSindBoardsGespeichertAsync(0);
        var passend = await fall.WennMiEinenRumpfSendetAsync(grenze, "application/json", gestueckelt);
        BoardAnlegen.DannIstDasBoardAngelegt(passend, "Entwicklung", "entwicklung");
        await fall.DannSindBoardsGespeichertAsync(1);
    }

    [TestCase("{}", "text/plain", 415, "anfrage.kein-json")]
    [TestCase("{}", "application/json", 400, "anfrage.ungueltig")]
    [TestCase("{\"titel\":3}", "application/json", 400, "anfrage.ungueltig")]
    [TestCase("{\"titel\":\"\\ud83d\"}", "application/json", 400, "anfrage.ungueltig")]
    public async Task Wenn_der_Rumpf_nicht_lesbar_ist_dann_wird_kein_Board_angelegt(string rumpf, string typ, int status, string fehler)
    {
        await using var fall = await BoardAnlegen.GegebenMiOhneBoardAsync();
        var antwort = await fall.WennMiEinenRumpfSendetAsync(rumpf, typ);

        BoardAnlegen.DannWurdeAbgewiesen(antwort, status, fehler);
        if (status == 415)
        {
            await fall.DannStehtImProtokollAsync("board.abgewiesen", "Information", "kein-json");
        }

        await fall.DannSindBoardsGespeichertAsync(0);
    }

    [Test]
    public async Task Wenn_der_Boardendpunkt_jede_Art_abweist_dann_nennt_die_Zeile_den_Grund_der_Antwort()
    {
        await using var fall = await BoardAnlegen.GegebenMiOhneBoardAsync();
        var anonym = await fall.WennEinAnonymerClientAnlegtAsync();
        var kleinerRumpf = "{}";
        var zuGross = new string(' ', 16 * 1024 + 1);

        await fall.WennMiEinenRumpfSendetAsync(kleinerRumpf, "text/plain");
        await fall.WennMiEinenRumpfSendetAsync(zuGross, "application/json");
        await fall.WennMiEinenRumpfSendetAsync(kleinerRumpf, "application/json");
        await fall.WennMiPerApiAnlegtAsync("");
        await fall.WennMiPerApiAnlegtAsync("!!!");
        await fall.WennMiPerApiAnlegtAsync(new string('a', 101));
        await fall.WennMiPerApiAnlegtAsync("Entwicklung");
        await fall.WennMiPerApiAnlegtAsync("entwicklung!");
        await fall.WennMiPerApiAnlegtAsync("Entwicklung", "https://fremd.example");
        var abweisungen = await fall.AbweisungenImProtokollAsync(9);

        Assert.That(anonym.Status, Is.EqualTo(401));
        Assert.That(abweisungen, Is.EqualTo(new[]
        {
            (401, "anmeldung.erforderlich"), (415, "anfrage.kein-json"), (413, "anfrage.zu-gross"), (400, "anfrage.ungueltig"),
            (400, "board.titel-leer"), (400, "board.titel-ohne-adresse"), (400, "board.titel-zu-lang"), (409, "board.adresse-vergeben"),
            (403, "herkunft.unzulaessig")
        }), "je Abweisung eine Zeile mit dem Grund der Antwort, nie ohne-grund");
    }
}
