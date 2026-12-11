using System.Text.Json;
using KanbanE.BL.Aufgaben;
using KanbanE.BL.Boards.Ansicht;
using KanbanE.BL.IntegrationTests.Boards;
using KanbanE.BL.IntegrationTests.Ereignisse;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Aufgaben;

// B0507: Kürzel am Eingang → Person, gespeichert per PersonId (R00044 US-1, Angriffsmatrix I0196 K1, K2, A1–A6, A8, A9).
[TestFixture]
public sealed class ZustaendigeAufloesenTests
{
    [Test]
    public async Task Wenn_mi_Login_reparieren_mit_mi_und_kd_anlegt_dann_zeigen_Zustaendigkeiten_und_Ereignis_dieselben_Person_Ids_und_das_Board_kd_mi()
    {
        await using var welt = await WeltMitAgentenAsync();
        await welt.Boardwelt.MiLegtAnAsync("Entwicklung");

        var aufgabe = Angelegt(await Anlegen(welt).AusfuehrenAsync(welt.Boardwelt.Mi, Anfrage("mi", "kd")));

        Assert.That(new[] { aufgabe.Zustaendige[0], aufgabe.Zustaendige[1] }, Is.EqualTo(new[] { "mi", "kd" }));
        Assert.That(aufgabe.Zustaendige.Kuerzelanzahl, Is.EqualTo(2));
        Assert.That(await PersonIdsDerZeilenAsync(welt, aufgabe.Id), Is.EqualTo(new[] { welt.Boardwelt.Mi.EigenePersonId!.Value, welt.Kd }.Order()));
        Assert.That(await PersonIdsDesEreignissesAsync(welt, aufgabe.Id), Is.EqualTo(new[] { welt.Boardwelt.Mi.EigenePersonId!.Value, welt.Kd }));
        Assert.That(await ZustaendigeAufDemBoardAsync(welt), Is.EqualTo(new[] { "kd,mi" }));
    }

    [Test]
    public async Task Wenn_das_Kuerzel_aus_einer_Ziffer_besteht_dann_ist_die_Person_mit_diesem_Kuerzel_zustaendig_nie_die_Person_mit_dieser_Id()
    {
        await using var welt = await WeltMitAgentenAsync();
        await welt.Boardwelt.MiLegtAnAsync("Entwicklung");
        Assert.That(welt.Sieben, Is.Not.EqualTo(7), "Testwelt: Id und Kürzel fallen auseinander");

        var aufgabe = Angelegt(await Anlegen(welt).AusfuehrenAsync(welt.Boardwelt.Mi, Anfrage("7")));

        Assert.That(await PersonIdsDerZeilenAsync(welt, aufgabe.Id), Is.EqualTo(new[] { welt.Sieben }));
        Assert.That(await PersonIdsDesEreignissesAsync(welt, aufgabe.Id), Is.EqualTo(new[] { welt.Sieben }));
    }

    [Test]
    public async Task Wenn_ein_Kuerzel_doppelt_genannt_wird_dann_entsteht_je_Person_eine_Zeile_und_das_Ereignis_nennt_dieselbe_Menge()
    {
        await using var welt = await WeltMitAgentenAsync();
        await welt.Boardwelt.MiLegtAnAsync("Entwicklung");

        var aufgabe = Angelegt(await Anlegen(welt).AusfuehrenAsync(welt.Boardwelt.Mi, Anfrage("kd", "mi", "kd")));

        var zeilen = await PersonIdsDerZeilenAsync(welt, aufgabe.Id);
        Assert.That(zeilen, Is.EqualTo(new[] { welt.Boardwelt.Mi.EigenePersonId!.Value, welt.Kd }.Order()));
        Assert.That((await PersonIdsDesEreignissesAsync(welt, aufgabe.Id)).Order(), Is.EqualTo(zeilen));
    }

    [TestCase("MI")]
    [TestCase("Mi")]
    [TestCase("mI")]
    [TestCase("KD")]
    [TestCase("mi ")]
    [TestCase("kd  ")]
    [TestCase(" mi")]
    [TestCase("mi\t")]
    [TestCase("mi ")]
    [TestCase("mi​")]
    [TestCase("mi\n")]
    [TestCase("mі")]
    [TestCase("ｍｉ")]
    [TestCase("mı")]
    [TestCase("ⅿi")]
    [TestCase("mi̇")]
    [TestCase("")]
    [TestCase("abcdefghi")]
    public async Task Wenn_ein_Kuerzel_nur_aehnlich_aussieht_dann_ist_es_unbekannt_und_nichts_wird_geschrieben(string fremd)
    {
        await using var welt = await WeltMitAgentenAsync();
        await welt.Boardwelt.MiLegtAnAsync("Entwicklung");
        var verteiler = new AufzeichnenderVerteiler(welt.Boardwelt.Verbindung);
        var anlegen = new AufgabeAnlegen(welt.Boardwelt.Verbindung, welt.Boardwelt.Uhr, verteiler, Guid.NewGuid);

        var ergebnis = await anlegen.AusfuehrenAsync(welt.Boardwelt.Mi, Anfrage(fremd));

        PruefeUnbekannt(ergebnis, fremd);
        Assert.That(await BestandAsync(welt), Is.EqualTo(new long[] { 0, 0, 0, 0 }));
        Assert.That(verteiler.Meldungen, Is.Empty);
    }

    [TestCase("mi", "mi ")]
    [TestCase("kd", "kd ")]
    public async Task Wenn_ein_Kuerzel_einmal_genau_und_einmal_mit_Leerraum_kommt_dann_ist_der_zweite_unbekannt_und_es_gibt_keinen_Schluesselfehler(
        string genau, string mitLeerraum)
    {
        await using var welt = await WeltMitAgentenAsync();
        await welt.Boardwelt.MiLegtAnAsync("Entwicklung");

        var ergebnis = await Anlegen(welt).AusfuehrenAsync(welt.Boardwelt.Mi, Anfrage(genau, mitLeerraum));

        PruefeUnbekannt(ergebnis, mitLeerraum);
        Assert.That(await BestandAsync(welt), Is.EqualTo(new long[] { 0, 0, 0, 0 }));
    }

    [Test]
    public async Task Wenn_die_Id_einer_Person_als_Kuerzel_kommt_dann_ist_sie_unbekannt_und_wird_nie_ueber_die_Id_aufgeloest()
    {
        await using var welt = await WeltMitAgentenAsync();
        await welt.Boardwelt.MiLegtAnAsync("Entwicklung");
        string[] ids = [$"{welt.Boardwelt.Mi.EigenePersonId}", $"{welt.Boardwelt.Superadmin.EigenePersonId}", $"{welt.Sieben}"];

        foreach (var id in ids)
        {
            var ergebnis = await Anlegen(welt).AusfuehrenAsync(welt.Boardwelt.Mi, Anfrage(id));

            PruefeUnbekannt(ergebnis, id);
        }

        Assert.That(await BestandAsync(welt), Is.EqualTo(new long[] { 0, 0, 0, 0 }));
    }

    [Test]
    public async Task Wenn_keine_Zustaendigen_genannt_werden_dann_entsteht_die_Aufgabe_ohne_Zeile_und_das_Ereignis_nennt_eine_leere_Liste()
    {
        await using var welt = await WeltMitAgentenAsync();
        await welt.Boardwelt.MiLegtAnAsync("Entwicklung");

        var aufgabe = Angelegt(await Anlegen(welt).AusfuehrenAsync(welt.Boardwelt.Mi, Anfrage()));

        Assert.That(await PersonIdsDerZeilenAsync(welt, aufgabe.Id), Is.Empty);
        Assert.That(await PersonIdsDesEreignissesAsync(welt, aufgabe.Id), Is.Empty);
    }

    [Test]
    public async Task Wenn_das_Kuerzel_jb_neu_vergeben_werden_soll_dann_ist_es_vergeben_und_jb_bleibt_die_einzige_Person_dahinter()
    {
        await using var welt = await WeltMitAgentenAsync();
        await welt.Boardwelt.MiLegtAnAsync("Entwicklung");
        var personenVorher = await Datenbank.ZaehleAsync(welt.Boardwelt.Verbindung, "SELECT COUNT(*) FROM dbo.Person");

        var doppelt = Assert.ThrowsAsync<Microsoft.Data.SqlClient.SqlException>(() => Datenbank.FuehreAusAsync(welt.Boardwelt.Verbindung,
            "INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm) VALUES (N'jb', N'Jonas Berger', 2, SYSDATETIMEOFFSET());"));
        var aufgabe = Angelegt(await Anlegen(welt).AusfuehrenAsync(welt.Boardwelt.Mi, Anfrage("jb")));

        Assert.That(doppelt!.Number, Is.EqualTo(2627));
        Assert.That(await Datenbank.ZaehleAsync(welt.Boardwelt.Verbindung, "SELECT COUNT(*) FROM dbo.Person"), Is.EqualTo(personenVorher));
        Assert.That(await PersonIdsDerZeilenAsync(welt, aufgabe.Id), Is.EqualTo(new[] { welt.Boardwelt.Jb.EigenePersonId!.Value }));
    }

    private static void PruefeUnbekannt(Aufgabenanlageergebnis ergebnis, string fremd)
    {
        Assert.That(ergebnis, Is.TypeOf<Aufgabenanlageergebnis.UnbekannteZustaendige>(), $"„{fremd}“");
        var unbekannt = ((Aufgabenanlageergebnis.UnbekannteZustaendige)ergebnis).Kuerzel;
        Assert.That(unbekannt.Kuerzelanzahl, Is.EqualTo(1));
        Assert.That(unbekannt[0], Is.EqualTo(fremd));
    }

    private static async Task<Agentenwelt> WeltMitAgentenAsync()
    {
        var boardwelt = await Boardwelt.MitMiJbUndSuperadminAsync();
        await Datenbank.FuehreAusAsync(boardwelt.Verbindung, """
            INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm)
                 VALUES (N'kd', N'kanbanD-Agent', 2, SYSDATETIMEOFFSET()),
                        (N'7', N'Agent Sieben', 2, SYSDATETIMEOFFSET());
            """);
        var kd = (int)(await Datenbank.LiesWertAsync(boardwelt.Verbindung, "SELECT Id FROM dbo.Person WHERE Kuerzel = N'kd';"))!;
        var sieben = (int)(await Datenbank.LiesWertAsync(boardwelt.Verbindung, "SELECT Id FROM dbo.Person WHERE Kuerzel = N'7';"))!;
        return new Agentenwelt(boardwelt, kd, sieben);
    }

    private static AufgabeAnlegen Anlegen(Agentenwelt welt) =>
        new(welt.Boardwelt.Verbindung, welt.Boardwelt.Uhr, new AufzeichnenderVerteiler(welt.Boardwelt.Verbindung), Guid.NewGuid);

    private static Aufgabenanfrage Anfrage(params string[] zustaendige) => new("Login reparieren", "entwicklung", zustaendige, null);

    private static AngelegteAufgabe Angelegt(Aufgabenanlageergebnis ergebnis)
    {
        Assert.That(ergebnis, Is.TypeOf<Aufgabenanlageergebnis.AufgabeAngelegt>());
        return ((Aufgabenanlageergebnis.AufgabeAngelegt)ergebnis).Aufgabe;
    }

    private static async Task<int[]> PersonIdsDerZeilenAsync(Agentenwelt welt, Guid aufgabe)
    {
        var liste = await Datenbank.LiesWertAsync(welt.Boardwelt.Verbindung,
            $"SELECT STRING_AGG(PersonId, ',') WITHIN GROUP (ORDER BY PersonId) FROM dbo.AufgabeZustaendige WHERE AufgabeId = '{aufgabe}';");
        if (liste is not string ids)
        {
            return [];
        }

        return ids.Split(',').Select(int.Parse).ToArray();
    }

    private static async Task<int[]> PersonIdsDesEreignissesAsync(Agentenwelt welt, Guid aufgabe)
    {
        var wert = (string)(await Datenbank.LiesWertAsync(welt.Boardwelt.Verbindung,
            $"SELECT NeuerWert FROM dbo.AufgabeEreignis WHERE AufgabeId = '{aufgabe}' AND Art = 'aufgabe.angelegt';"))!;
        using var json = JsonDocument.Parse(wert);
        var ids = new List<int>();
        foreach (var eintrag in json.RootElement.GetProperty("zustaendigeIds").EnumerateArray())
        {
            Assert.That(eintrag.ValueKind, Is.EqualTo(JsonValueKind.Number));
            ids.Add(eintrag.GetInt32());
        }

        return ids.ToArray();
    }

    private static async Task<string[]> ZustaendigeAufDemBoardAsync(Agentenwelt welt)
    {
        var ergebnis = await new BoardAnsehen(welt.Boardwelt.Verbindung).AusfuehrenAsync(welt.Boardwelt.Mi, "entwicklung", new(null, false));
        Assert.That(ergebnis, Is.TypeOf<Boardleseergebnis.Gefunden>());
        var sicht = ((Boardleseergebnis.Gefunden)ergebnis).Sicht;
        var zustaendige = new List<string>();
        foreach (var karte in sicht.Spalten[0].Seite.Karten)
        {
            var kuerzel = new List<string>();
            foreach (var eintrag in karte.Zustaendige)
            {
                kuerzel.Add(eintrag);
            }

            zustaendige.Add(string.Join(",", kuerzel));
        }

        return zustaendige.ToArray();
    }

    // Aufgabe, Zuständige, Aufgabenereignis, Summe der Kreise.
    private static async Task<long[]> BestandAsync(Agentenwelt welt)
    {
        string[] abfragen =
        [
            "SELECT COUNT_BIG(*) FROM dbo.Aufgabe", "SELECT COUNT_BIG(*) FROM dbo.AufgabeZustaendige",
            "SELECT COUNT_BIG(*) FROM dbo.AufgabeEreignis", "SELECT CAST(ISNULL(SUM(Letzte), 0) AS BIGINT) FROM dbo.Nummernkreis"
        ];
        var bestand = new long[abfragen.Length];
        for (var index = 0; index < abfragen.Length; index++)
        {
            bestand[index] = (long)(await Datenbank.LiesWertAsync(welt.Boardwelt.Verbindung, abfragen[index]))!;
        }

        return bestand;
    }

    private sealed record Agentenwelt(Boardwelt Boardwelt, int Kd, int Sieben) : IAsyncDisposable
    {
        public ValueTask DisposeAsync() => Boardwelt.DisposeAsync();
    }
}
