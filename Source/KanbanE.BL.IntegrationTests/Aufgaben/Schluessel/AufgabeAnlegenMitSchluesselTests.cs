using System.Text.Json;
using KanbanE.BL.Aufgaben;
using KanbanE.BL.IntegrationTests.Boards;
using KanbanE.BL.IntegrationTests.Testhilfen;
using static KanbanE.BL.IntegrationTests.Aufgaben.Schluessel.SchluesselWelt;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Schluessel;

// R00146 B1497 bis B1500 (I0039), Angriffsmatrix I0039 A, B, C, E, G: ein Treffer ist ein Lesen, der Schlüssel gehört dem Board, die Prüfreihenfolge steht.
[TestFixture]
public sealed class AufgabeAnlegenMitSchluesselTests
{
    [Test]
    public async Task Wenn_ein_neuer_Schluessel_angelegt_wird_dann_entsteht_die_Karte_mit_Schluessel_und_das_Ereignis_traegt_ihn_in_Speicherform()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        await welt.MiLegtAnAsync("Entwicklung");

        var ergebnis = await Anlegen(welt).AusfuehrenAsync(welt.Mi, Anfrage("Login reparieren", " k4 "));

        var aufgabe = Angelegt(ergebnis);
        Assert.That(aufgabe.Schluessel, Is.EqualTo("k4"));
        Assert.That(await ZeileAsync(welt, "SELECT CONCAT(Schluessel, '|', AufgabeId) FROM dbo.AufgabeSchluessel;"), Is.EqualTo($"k4|{aufgabe.Id.ToString().ToUpperInvariant()}"));
        using var wert = JsonDocument.Parse((await ZeileAsync(welt, "SELECT NeuerWert FROM dbo.AufgabeEreignis;"))!);
        Assert.That(wert.RootElement.GetProperty("key").GetString(), Is.EqualTo("k4"));
        Assert.That(await BestandAsync(welt), Is.EqualTo(new long[] { 1, 1, 1, 1, 1, 1, 1 }));
    }

    [Test]
    public async Task Wenn_ohne_Schluessel_angelegt_wird_dann_traegt_weder_die_Antwort_noch_das_Ereignis_einen_key()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        await welt.MiLegtAnAsync("Entwicklung");

        var aufgabe = Angelegt(await Anlegen(welt).AusfuehrenAsync(welt.Mi, Anfrage("Login reparieren", null)));

        Assert.That(aufgabe.Schluessel, Is.Null);
        using var wert = JsonDocument.Parse((await ZeileAsync(welt, "SELECT NeuerWert FROM dbo.AufgabeEreignis;"))!);
        Assert.That(wert.RootElement.TryGetProperty("key", out _), Is.False);
        Assert.That((await BestandAsync(welt))[6], Is.Zero);
    }

    [Test]
    public async Task Wenn_der_Schluessel_schon_eine_Karte_traegt_dann_ist_es_ein_Treffer_und_nichts_wird_geschrieben_auch_bei_abweichenden_Feldern()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var board = await welt.MiLegtAnAsync("Entwicklung");
        var anlegen = Anlegen(welt);
        var erste = Angelegt(await anlegen.AusfuehrenAsync(welt.Mi, Anfrage("Login reparieren", "k4", zustaendige: ["mi", "jb"])));
        var vorher = await BestandAsync(welt);
        var summeVorher = await PruefsummeAsync(welt);
        var inArbeit = Boardwelt.Spalte(board, "In Arbeit").Id;

        var gleich = await anlegen.AusfuehrenAsync(welt.Mi, Anfrage("Login reparieren", "k4", zustaendige: ["mi", "jb"]));
        var anders = await anlegen.AusfuehrenAsync(welt.Mi, Anfrage("Etwas ganz anderes", " k4 ", zustaendige: ["jb"], spalte: inArbeit));

        Assert.That(Getroffen(gleich).Aufgabe, Is.EqualTo(erste with { Zustaendige = Getroffen(gleich).Aufgabe.Zustaendige }), "dieselbe Karte, dieselben Felder");
        Assert.That(Getroffen(anders).Aufgabe.Id, Is.EqualTo(erste.Id), "der gespeicherte Stand gilt, nicht der Inhalt der Wiederholung");
        Assert.That(Getroffen(anders).Aufgabe.Titel, Is.EqualTo("Login reparieren"));
        Assert.That(Getroffen(anders).Aufgabe.Spaltenname, Is.EqualTo("Zu erledigen"));
        Assert.That(Getroffen(anders).Aufgabe.Zustaendige.AlsListe(), Is.EqualTo(new[] { "jb", "mi" }), "Zuständige des gespeicherten Stands, nach Kürzel geordnet");
        Assert.That(Getroffen(anders).NachWettlauf, Is.False);
        Assert.That(await PruefsummeAsync(welt), Is.EqualTo(summeVorher), "keine Zeile von Aufgabe, Platz und Zuständigen hat sich geändert");
        Assert.That(summeVorher, Is.Not.Null.And.Not.EqualTo("||"), "Positivkontrolle: die Prüfsumme sieht Zeilen");
        Assert.That(await BestandAsync(welt), Is.EqualTo(vorher), "Aufgabe, Zuständige, Platz, Ereignis, Wechsel, Nummernzähler und Schlüssel unverändert");
        Assert.That(vorher, Is.EqualTo(new long[] { 1, 2, 1, 1, 1, 1, 1 }), "Positivkontrolle: das Erstanlegen hat alle Zähler bewegt");
    }

    [Test]
    public async Task Wenn_die_Karte_in_der_Abschlussspalte_steht_dann_ist_ein_Treffer_trotzdem_ein_Lesen_mit_dem_gespeicherten_Stand()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var board = await welt.MiLegtAnAsync("Entwicklung");
        var anlegen = Anlegen(welt);
        var erste = Angelegt(await anlegen.AusfuehrenAsync(welt.Mi, Anfrage("Login reparieren", "k4")));
        await Datenbank.FuehreAusAsync(welt.Verbindung, $"UPDATE dbo.Platz SET SpalteId = {Boardwelt.Spalte(board, "Erledigt").Id} WHERE AufgabeId = '{erste.Id}';");
        var vorher = await BestandAsync(welt);

        var treffer = Getroffen(await anlegen.AusfuehrenAsync(welt.Mi, Anfrage("Login reparieren", "k4")));

        Assert.That(treffer.Aufgabe.Spaltenname, Is.EqualTo("Erledigt"), "kein Wiederöffnen, keine Bewegung");
        Assert.That(await BestandAsync(welt), Is.EqualTo(vorher));
        Assert.That(await ZeileAsync(welt, "SELECT CAST(COUNT(*) AS NVARCHAR(10)) FROM dbo.Spaltenwechsel;"), Is.EqualTo("1"));
    }

    [Test]
    public async Task Wenn_der_Schluessel_nur_in_der_Schreibung_abweicht_dann_ist_es_eine_andere_Karte_binaer_verglichen()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        await welt.MiLegtAnAsync("Entwicklung");
        var anlegen = Anlegen(welt);
        var klein = Angelegt(await anlegen.AusfuehrenAsync(welt.Mi, Anfrage("Eins", "k4")));

        var gross = Angelegt(await anlegen.AusfuehrenAsync(welt.Mi, Anfrage("Zwei", "K4")));
        var umlaut = Angelegt(await anlegen.AusfuehrenAsync(welt.Mi, Anfrage("Drei", "kä")));
        var ohneUmlaut = Angelegt(await anlegen.AusfuehrenAsync(welt.Mi, Anfrage("Vier", "ka")));

        Assert.That(new[] { klein.Id, gross.Id, umlaut.Id, ohneUmlaut.Id }.Distinct().Count(), Is.EqualTo(4));
        Assert.That((await BestandAsync(welt))[6], Is.EqualTo(4));
    }

    [Test]
    public async Task Wenn_zwei_Boards_denselben_Schluessel_verwenden_dann_haben_beide_ihre_eigene_Karte()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        await welt.MiLegtAnAsync("Entwicklung");
        await welt.MiLegtAnAsync("Planung");
        var anlegen = Anlegen(welt);
        var inEntwicklung = Angelegt(await anlegen.AusfuehrenAsync(welt.Mi, Anfrage("Eins", "k4")));

        var inPlanung = Angelegt(await anlegen.AusfuehrenAsync(welt.Mi, Anfrage("Zwei", "k4", "planung")));
        var wiederInPlanung = Getroffen(await anlegen.AusfuehrenAsync(welt.Mi, Anfrage("Drei", "k4", "planung")));

        Assert.That(inPlanung.Id, Is.Not.EqualTo(inEntwicklung.Id));
        Assert.That(wiederInPlanung.Aufgabe.Id, Is.EqualTo(inPlanung.Id));
        Assert.That(wiederInPlanung.Aufgabe.Board, Is.EqualTo("planung"));
    }

    [Test]
    public async Task Wenn_der_Schluessel_ungueltig_ist_dann_wird_er_abgelehnt_und_nichts_geschrieben_aber_nach_Titel_Zustaendige_und_Board()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        await welt.MiLegtAnAsync("Entwicklung");
        var anlegen = Anlegen(welt);

        var ungueltigerSchluessel = await anlegen.AusfuehrenAsync(welt.Mi, Anfrage("T", "\u3164"));
        var zuLang = await anlegen.AusfuehrenAsync(welt.Mi, Anfrage("T", new string('x', 129)));
        var titelZuerst = await anlegen.AusfuehrenAsync(welt.Mi, Anfrage("", "\u3164"));
        var zustaendigeZuerst = await anlegen.AusfuehrenAsync(welt.Mi, new Aufgabenanfrage("T", "entwicklung", Enumerable.Range(0, 21).Select(nummer => $"x{nummer}").ToArray(), null, Schluessel: "\u3164"));
        var ohneBoard = await anlegen.AusfuehrenAsync(welt.Mi, new Aufgabenanfrage("T", null, ["mi"], null, Schluessel: "\u3164"));

        Assert.That(ungueltigerSchluessel, Is.TypeOf<Aufgabenanlageergebnis.SchluesselAbgelehnt>());
        Assert.That(zuLang, Is.TypeOf<Aufgabenanlageergebnis.SchluesselAbgelehnt>());
        Assert.That(titelZuerst, Is.TypeOf<Aufgabenanlageergebnis.TitelAbgelehnt>());
        Assert.That(zustaendigeZuerst, Is.TypeOf<Aufgabenanlageergebnis.ZustaendigeAbgelehnt>());
        Assert.That(ohneBoard, Is.TypeOf<Aufgabenanlageergebnis.OhneBoard>());
        Assert.That(await BestandAsync(welt), Is.EqualTo(new long[] { 0, 0, 0, 0, 0, 0, 0 }));
    }

    [Test]
    public async Task Wenn_Recht_fehlt_dann_entscheidet_das_Recht_vor_dem_Schluessel_und_ein_Treffer_bleibt_ohne_Recht_verborgen()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var board = await welt.MiLegtAnAsync("Entwicklung");
        var anlegen = Anlegen(welt);
        Angelegt(await anlegen.AusfuehrenAsync(welt.Mi, Anfrage("Login reparieren", "k4")));
        await welt.GewaehreAsync(board, welt.Jb, 1);

        var unsichtbarMitTreffer = await anlegen.AusfuehrenAsync(welt.Superadmin, Anfrage("x", "k4", "gibtsnicht"));
        var nurLesend = await anlegen.AusfuehrenAsync(welt.Jb, Anfrage("Login reparieren", "k4", zustaendige: ["jb"]));
        var nurLesendUngueltig = await anlegen.AusfuehrenAsync(welt.Jb, Anfrage("Login reparieren", "\u3164", zustaendige: ["jb"]));

        Assert.That(unsichtbarMitTreffer, Is.TypeOf<Aufgabenanlageergebnis.OhneSichtbaresBoard>());
        Assert.That(nurLesend, Is.TypeOf<Aufgabenanlageergebnis.OhneBearbeitungsrecht>(), "403 auch bei einem Schlüssel, der trifft");
        Assert.That(nurLesendUngueltig, Is.TypeOf<Aufgabenanlageergebnis.OhneBearbeitungsrecht>(), "key.ungueltig erst nach der Rechteprüfung");
    }

    [Test]
    public async Task Wenn_ein_Treffer_vorliegt_und_die_Spalte_des_Wunsches_fremd_ist_dann_gilt_der_Treffer_vor_der_Spaltenpruefung()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        await welt.MiLegtAnAsync("Entwicklung");
        var planung = await welt.MiLegtAnAsync("Planung");
        var anlegen = Anlegen(welt);
        var erste = Angelegt(await anlegen.AusfuehrenAsync(welt.Mi, Anfrage("Login reparieren", "k4")));

        var treffer = await anlegen.AusfuehrenAsync(welt.Mi, Anfrage("Login reparieren", "k4", spalte: Boardwelt.Spalte(planung, "In Arbeit").Id));
        var ohneTreffer = await anlegen.AusfuehrenAsync(welt.Mi, Anfrage("Login reparieren", "neu", spalte: Boardwelt.Spalte(planung, "In Arbeit").Id));

        Assert.That(Getroffen(treffer).Aufgabe.Id, Is.EqualTo(erste.Id));
        Assert.That(ohneTreffer, Is.TypeOf<Aufgabenanlageergebnis.UnzulaessigeSpalte>(), "Positivkontrolle: ohne Treffer greift die Spaltenprüfung weiter");
    }
}
