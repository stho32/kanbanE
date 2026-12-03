using System.Text.Json;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Anlegen;
using KanbanE.BL.IntegrationTests.Benutzer.Anlegen;
using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Personen;
using KanbanE.BL.Personen.Kuerzelwechsel;

namespace KanbanE.BL.IntegrationTests.Personen.Kuerzelwechsel;

// B0617 (R00052 K1, K4, Angriffsmatrix I0199 F1, F2, H1, H4, I2): Wechsel unter Sperre, Register und Ereignis per Id.
[TestFixture]
public sealed class KuerzelWechselnTests
{
    private static readonly IReadOnlyList<string> UnberuehrteTabellen = ["AufgabeZustaendige", "Aufgabe", "AufgabeEreignis", "BoardRecht", "Benutzer", "Sitzung", "ApiKey"];

    [Test]
    public async Task Wenn_der_Agent_pk_in_pko_wechselt_dann_aendern_sich_nur_seine_Zeile_und_das_Register_und_die_Karten_folgen()
    {
        await using var welt = await Kuerzelwelt.MitPkUndEntwAsync();
        await welt.GegebenDasRechenbeispielAsync();
        var vorher = await StaendeAsync(welt);
        var benutzerEreignisseVorher = await welt.StandAsync("BenutzerEreignis");

        var wechsel = await WechsleAsync(welt, "pk", "pko");

        Assert.That(await StaendeAsync(welt), Is.EqualTo(vorher), "keine Zeile außerhalb von Person und Register");
        Assert.That(await welt.StandAsync("BenutzerEreignis"), Is.EqualTo(benutzerEreignisseVorher), "ein Agent hat keinen Verlauf");
        Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung, $"""
            SELECT STRING_AGG(CONCAT(r.Id, '|', r.Kuerzel, '|', FORMAT(r.AbgeloestAm, 'O'), '|', r.AbgeloestVonBenutzerId), ',') WITHIN GROUP (ORDER BY r.Id)
              FROM dbo.Kuerzelregister r
             WHERE r.PersonId = {await welt.PersonIdAsync("pko")}
            """), Is.EqualTo($"{wechsel.AbgeloestesKuerzelId}|pk|{welt.Uhr.Jetzt:O}|{welt.Superadmin.Id},{wechsel.NeuesKuerzelId}|pko||"));
        Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung, """
            SELECT STRING_AGG(p.Kuerzel, ',')
              FROM dbo.AufgabeZustaendige z
              JOIN dbo.Person             p ON p.Id = z.PersonId
            """), Is.EqualTo("pko,pko"));
    }

    [Test]
    public async Task Wenn_jb_in_jbx_wechselt_dann_entsteht_ein_Ereignis_mit_den_Registerzeilen_und_ohne_Kuerzel_als_Wert()
    {
        await using var welt = await Kuerzelwelt.MitPkUndEntwAsync();

        var wechsel = await WechsleAsync(welt, "jb", "jbx");

        var ereignis = (string?)await Datenbank.LiesWertAsync(welt.Verbindung, """
            SELECT CONCAT(e.Art, '|', bp.Kuerzel, '|', hp.Kuerzel, '|', e.NeuerWert, '|', ISNULL(e.AlterWert, N'-'))
              FROM dbo.BenutzerEreignis e
              JOIN dbo.Benutzer         b  ON b.Id = e.BetroffenerBenutzerId
              JOIN dbo.Person           bp ON bp.Id = b.PersonId
              JOIN dbo.Benutzer         h  ON h.Id = e.BenutzerId
              JOIN dbo.Person           hp ON hp.Id = h.PersonId
             WHERE e.Art = 'benutzer.kuerzel-geaendert'
            """);
        var wert = JsonSerializer.Serialize(new { altkuerzelId = wechsel.AbgeloestesKuerzelId, neukuerzelId = wechsel.NeuesKuerzelId });
        Assert.That(ereignis, Is.EqualTo($"benutzer.kuerzel-geaendert|jbx|sa|{wert}|-"));
        Assert.That(TexteIn(wert), Is.Empty, "kein Kürzel, unter keinem Schlüssel");
    }

    [Test]
    public async Task Wenn_ein_Kuerzel_aktuell_abgeloest_oder_frueher_das_eigene_war_dann_ist_es_vergeben_und_ein_freies_nicht()
    {
        await using var welt = await Kuerzelwelt.MitPkUndEntwAsync();
        await WechsleAsync(welt, "pk", "pko");

        var repository = new PersonenRepository();
        var vergeben = new Dictionary<string, bool>();
        foreach (var kuerzel in new[] { "mi", "pk", "pko", "frei", "pk " })
        {
            vergeben[kuerzel] = await welt.InTransaktionAsync(tx => repository.IstKuerzelVergebenUnterSperreAsync(tx, kuerzel, default));
        }

        Assert.That(vergeben, Is.EqualTo(new Dictionary<string, bool> { ["mi"] = true, ["pk"] = true, ["pko"] = true, ["frei"] = false, ["pk "] = false }));
    }

    [Test]
    public async Task Wenn_nach_dem_Wechsel_pk_als_Person_oder_Benutzer_angelegt_werden_soll_dann_ist_es_vergeben_ohne_Ausnahme()
    {
        await using var welt = await Kuerzelwelt.MitPkUndEntwAsync();
        await WechsleAsync(welt, "pk", "pko");

        var person = await new PersonAnlegen(welt.Verbindung, welt.Uhr).AnlegenAsync(welt.Mi.Id, new Personenrohangaben("pk", "Neue Person", "agent"), default);
        var benutzer = await new BenutzerAnlegen(new BenutzerRepository(welt.Verbindung), new GestelltesPasswortverfahren(), welt.Uhr)
            .AnlegenAsync(welt.Superadmin, new Benutzerrohangaben("neupk", "pk", "Neuer Benutzer", "Marke-7f3a-Passwort"));
        var frei = await new PersonAnlegen(welt.Verbindung, welt.Uhr).AnlegenAsync(welt.Mi.Id, new Personenrohangaben("pq", "Freie Person", "agent"), default);

        Assert.That(person, Is.EqualTo(new Personenanlage.KuerzelVergeben()));
        Assert.That(benutzer.Ausgang, Is.EqualTo(Anlegeausgang.KuerzelVergeben));
        Assert.That(frei, Is.TypeOf<Personenanlage.PersonAngelegt>(), "Positivkontrolle");
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.Person WHERE Kuerzel IN (N'pk', N'pq')"), Is.EqualTo(1));
    }

    internal static Task<Kuerzelregisterwechsel> WechsleAsync(Kuerzelwelt welt, string alt, string neu) =>
        welt.InTransaktionAsync(async tx =>
        {
            var repository = new KuerzelwechselRepository();
            var ziel = await repository.SperreZielAsync(tx, alt, default);
            return await repository.WechsleAsync(tx, ziel!, neu, welt.Superadmin.Id, welt.Uhr.Jetzt, default);
        });

    private static async Task<string> StaendeAsync(Kuerzelwelt welt)
    {
        var staende = new List<string>();
        foreach (var tabelle in UnberuehrteTabellen)
        {
            staende.Add($"{tabelle}={await welt.StandAsync(tabelle)}");
        }

        return string.Join(" ", staende);
    }

    private static List<string> TexteIn(string json)
    {
        using var dokument = JsonDocument.Parse(json);
        var texte = new List<string>();
        SammleTexte(dokument.RootElement, texte);
        return texte;
    }

    private static void SammleTexte(JsonElement element, List<string> texte)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.String:
                texte.Add(element.GetString()!);
                break;
            case JsonValueKind.Object:
                foreach (var feld in element.EnumerateObject())
                {
                    SammleTexte(feld.Value, texte);
                }

                break;
            case JsonValueKind.Array:
                foreach (var eintrag in element.EnumerateArray())
                {
                    SammleTexte(eintrag, texte);
                }

                break;
            default:
                break;
        }
    }
}
