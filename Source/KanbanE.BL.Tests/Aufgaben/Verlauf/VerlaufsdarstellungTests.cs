using System.Text.Json;
using KanbanE.BL.Aufgaben.Verlauf;

namespace KanbanE.BL.Tests.Aufgaben.Verlauf;

// B1809 (R00169 K7, K8; Angriffsmatrix I0113 G5, G6, H3, I1–I5, I7): die Positivliste, abgetastet über jede Art mit Markerwerten in jedem Feld des Rohwerts — jeder Eintrag trägt genau die
// Grundfelder und die Felder seiner Zeile (die Menge, nicht eine Teilmenge), nie einen Rohwert.
[TestFixture]
public sealed class VerlaufsdarstellungTests
{
    private static readonly Guid NeueAufgabe = Guid.Parse("3f2a8c10-1b2c-4d5e-8f90-123456789abc");
    private static readonly Guid Teilaufgabe = Guid.Parse("aaaaaaaa-1b2c-4d5e-8f90-123456789abc");
    private static readonly JsonSerializerOptions JsonOptionen = new(JsonSerializerDefaults.Web);

    private static AufgeloesteVerweise Verweise(string? nummerDerNeuenAufgabe = "entwicklung#2")
    {
        var neue = new Dictionary<Guid, string>();
        if (nummerDerNeuenAufgabe is not null)
        {
            neue[NeueAufgabe] = nummerDerNeuenAufgabe;
        }

        return new AufgeloesteVerweise(
            new Dictionary<int, Verlaufsperson> { [1] = new("mi", "Mi Marke-Name-113", false), [2] = new("jb", "Jb", true), [3] = new("entw", "Entwickler-Agent", false) },
            new Dictionary<int, (int, Verlaufsperson)> { [10] = (1, new Verlaufsperson("mi", "Mi Marke-Name-113", false)) },
            new Dictionary<int, (string, string)> { [7] = ("entwicklung", "Entwicklung") },
            new Dictionary<int, string?> { [100] = "Zu erledigen", [101] = "In Arbeit", [102] = null },
            new Dictionary<int, string> { [5] = "bug" },
            new Dictionary<int, (string, string)> { [6] = ("fragen", "Ich habe Fragen") },
            new Dictionary<int, string> { [4] = "kd" },
            new Dictionary<string, Verlaufsperson> { ["alt"] = new("neu", "Neuer Name", false) },
            new Dictionary<Guid, string> { [Teilaufgabe] = "Teil Marke-Teil-113" },
            neue);
    }

    private static Verlaufszeile Feld(string art, string? alt, string? neu, int? boardId = null, bool sichtbar = false, int personId = 1) =>
        new(1, DateTimeOffset.Parse("2026-11-28T10:00:00+00:00", System.Globalization.CultureInfo.InvariantCulture), DateTimeOffset.Parse("2026-12-01T10:00:00+00:00", System.Globalization.CultureInfo.InvariantCulture),
            false, 10, personId, Verlaufsherkunft.Feldereignis, art, boardId, sichtbar, null, null, alt, neu, Verlaufssichtart.Voll);

    private static Verlaufszeile Wechsel(string art, int boardId, bool sichtbar, int? von, int nach) =>
        new(2, DateTimeOffset.Parse("2026-11-28T11:00:00+00:00", System.Globalization.CultureInfo.InvariantCulture), DateTimeOffset.Parse("2026-12-01T10:00:00+00:00", System.Globalization.CultureInfo.InvariantCulture),
            false, 10, 1, Verlaufsherkunft.Spaltenwechsel, art, boardId, sichtbar, von, nach, null, null, Verlaufssichtart.Voll);

    private static readonly string[] Grundfelder = [];

    private static IEnumerable<TestCaseData> Arten()
    {
        const string angelegt = "{\"titel\":\"Marke-Titel-113\",\"zustaendigeIds\":[1,2],\"boardId\":7,\"spalteId\":100,\"key\":\"Marke-Schluessel-113\"}";
        yield return new TestCaseData(Feld("aufgabe.angelegt", null, angelegt, 7, true), new[] { "titel", "zustaendige", "board", "spalte" }).SetName("angelegt voll");
        yield return new TestCaseData(Feld("aufgabe.angelegt", null, angelegt, 7, false), new[] { "titel", "zustaendige" }).SetName("angelegt ohne Ort");
        yield return new TestCaseData(Feld("aufgabe.angelegt", null, "{\"titel\":\"Marke-Titel-113\",\"zustaendigeIds\":[]}"), new[] { "titel", "zustaendige" }).SetName("angelegt ohne Board");
        yield return new TestCaseData(Feld("aufgabe.titel", "Marke-Titel-113", "Neu"), new[] { "alt", "neu" }).SetName("titel");
        yield return new TestCaseData(Feld("aufgabe.klasse", "{\"klasseId\":5}", null), new[] { "alt", "neu" }).SetName("klasse");
        yield return new TestCaseData(Feld("aufgabe.labels", "[\"Marke-Label-113\"]", "[]"), new[] { "alt", "neu" }).SetName("labels");
        yield return new TestCaseData(Feld("aufgabe.faellig", null, "2026-12-24"), new[] { "alt", "neu" }).SetName("faellig");
        yield return new TestCaseData(Feld("aufgabe.beschreibung", null, "1234"), new[] { "laenge" }).SetName("beschreibung");
        yield return new TestCaseData(Feld("aufgabe.herkunft", null, "{\"anwendungId\":4,\"verweis\":\"I0007\"}"), new[] { "gesetzt", "anwendung", "verweis" }).SetName("herkunft");
        yield return new TestCaseData(Feld("aufgabe.commits", null, "3"), new[] { "anzahl" }).SetName("commits");
        yield return new TestCaseData(Feld("aufgabe.signal", null, "{\"signalId\":6}"), new[] { "gesetzt", "signal" }).SetName("signal");
        yield return new TestCaseData(Feld("aufgabe.zustaendige", "{\"personId\":2}", null), new[] { "gesetzt", "person" }).SetName("zustaendige");
        yield return new TestCaseData(Feld("aufgabe.reserviert", null, "{\"instanz\":\"agent-1\",\"personId\":3}"), new[] { "instanz", "person", "abgeloest" }).SetName("reserviert");
        yield return new TestCaseData(Feld("aufgabe.freigegeben", "{\"instanz\":\"agent-1\",\"personId\":3}", null), new[] { "instanz", "person" }).SetName("freigegeben");
        yield return new TestCaseData(Feld("teilaufgabe.angelegt", null, "{\"teilaufgabeId\":\"aaaaaaaa-1b2c-4d5e-8f90-123456789abc\",\"text\":\"T\"}"), new[] { "text" }).SetName("teilaufgabe angelegt");
        yield return new TestCaseData(Feld("teilaufgabe.text", "{\"teilaufgabeId\":\"aaaaaaaa-1b2c-4d5e-8f90-123456789abc\",\"text\":\"alt\"}", "{\"teilaufgabeId\":\"aaaaaaaa-1b2c-4d5e-8f90-123456789abc\",\"text\":\"neu\"}"), new[] { "alt", "neu" }).SetName("teilaufgabe text");
        yield return new TestCaseData(Feld("teilaufgabe.erledigt", null, "{\"teilaufgabeId\":\"aaaaaaaa-1b2c-4d5e-8f90-123456789abc\"}"), new[] { "text" }).SetName("teilaufgabe erledigt");
        yield return new TestCaseData(Feld("teilaufgabe.geoeffnet", null, "{\"teilaufgabeId\":\"aaaaaaaa-1b2c-4d5e-8f90-123456789abc\"}"), new[] { "text" }).SetName("teilaufgabe geoeffnet");
        yield return new TestCaseData(Feld("teilaufgabe.verschoben", null, "{\"teilaufgabeId\":\"aaaaaaaa-1b2c-4d5e-8f90-123456789abc\",\"nach\":null}"), new[] { "text" }).SetName("teilaufgabe verschoben");
        yield return new TestCaseData(Feld("teilaufgabe.entfernt", "{\"teilaufgabeId\":\"aaaaaaaa-1b2c-4d5e-8f90-123456789abc\",\"text\":\"T\",\"erledigt\":true,\"version\":3,\"nach\":null}", null), new[] { "text" }).SetName("teilaufgabe entfernt");
        yield return new TestCaseData(Feld("teilaufgabe.wiederhergestellt", null, "{\"teilaufgabeId\":\"aaaaaaaa-1b2c-4d5e-8f90-123456789abc\",\"text\":\"T\",\"erledigt\":false,\"version\":4,\"nach\":null}"), new[] { "text" }).SetName("teilaufgabe wiederhergestellt");
        yield return new TestCaseData(Feld("aufgabe.ausgegliedert", null, "{\"quelleAufgabeId\":\"3f2a8c10-1b2c-4d5e-8f90-123456789abc\",\"teilaufgabeId\":\"aaaaaaaa-1b2c-4d5e-8f90-123456789abc\"}"), Array.Empty<string>()).SetName("aufgabe ausgegliedert");
        yield return new TestCaseData(Feld("aufgabe.archiviert", null, null), Array.Empty<string>()).SetName("archiviert");
        yield return new TestCaseData(Feld("aufgabe.zurueckgeholt", null, null), Array.Empty<string>()).SetName("zurueckgeholt");
        yield return new TestCaseData(Wechsel("aufgabe.bewegt", 7, true, 100, 101), new[] { "board", "von", "nach" }).SetName("bewegt");
        yield return new TestCaseData(Wechsel("aufgabe.zugang", 7, true, null, 101), new[] { "board", "nach" }).SetName("zugang");
        yield return new TestCaseData(Feld("aufgabe.board-entfernt", null, "{\"verbleibend\":1}", 7, true), new[] { "board" }).SetName("board-entfernt");
        yield return new TestCaseData(Feld("aufgabe.neu-erfunden", "{\"geheim\":\"x\"}", "{\"geheim\":\"Marke-Beschreibung-113\"}"), Array.Empty<string>()).SetName("unbekannte Art");
    }

    [TestCaseSource(nameof(Arten))]
    public void Jeder_Eintrag_traegt_genau_die_Grundfelder_und_die_Felder_seiner_Art(Verlaufszeile zeile, string[] erwarteteFelder)
    {
        var eintrag = Verlaufsdarstellung.Bilde(zeile, Verweise());

        Assert.That(eintrag.Felder.Keys, Is.EquivalentTo(erwarteteFelder));
        Assert.That(eintrag.Wer, Is.EqualTo(new Verlaufsperson("mi", "Mi Marke-Name-113", false)));
        Assert.That(eintrag.Ueber, Is.Null, "mi handelt selbst");
    }

    [TestCaseSource(nameof(Arten))]
    public void Kein_Rohwert_kein_Schluessel_und_keine_Kennung_gelangt_in_die_Ausgabe(Verlaufszeile zeile, string[] _)
    {
        var json = JsonSerializer.Serialize(Verlaufsdarstellung.Bilde(zeile, Verweise()), JsonOptionen);

        Assert.That(json, Does.Not.Contain("Marke-Schluessel-113").And.Not.Contain("abcdef").And.Not.Contain("quelle").And.Not.Contain("teilaufgabeId").And.Not.Contain("klasseId")
            .And.Not.Contain("Marke-Beschreibung-113").And.Not.Contain("\"key\"").And.Not.Contain("version").And.Not.Contain("spalteId").And.Not.Contain("boardId").And.Not.Contain("geheim"));
    }

    [Test]
    public void Die_Altform_mit_Kuerzel_und_die_Neuform_mit_Ids_ergeben_denselben_Eintrag()
    {
        var neuform = Feld("aufgabe.angelegt", null, "{\"titel\":\"T\",\"zustaendigeIds\":[2],\"boardId\":7,\"spalteId\":100}", 7, true);
        var altform = Feld("aufgabe.angelegt", null, "{\"titel\":\"T\",\"zustaendige\":[\"jb\"],\"boardId\":7,\"spalteId\":100}", 7, true);
        var verweise = Verweise();
        var mitAltemKuerzel = verweise with { Kuerzel = new Dictionary<string, Verlaufsperson> { ["jb"] = new("jb", "Jb", true) } };

        var a = Verlaufsdarstellung.Bilde(neuform, mitAltemKuerzel);
        var b = Verlaufsdarstellung.Bilde(altform, mitAltemKuerzel);

        Assert.That(JsonSerializer.Serialize(a, JsonOptionen), Is.EqualTo(JsonSerializer.Serialize(b, JsonOptionen)));
        Assert.That(((IReadOnlyList<Verlaufsperson>)a.Felder["zustaendige"]!).Single(), Is.EqualTo(new Verlaufsperson("jb", "Jb", true)));
    }

    [Test]
    public void Ein_unbekanntes_Altkuerzel_steht_als_gespeicherter_Text()
    {
        var zeile = Feld("aufgabe.angelegt", null, "{\"titel\":\"T\",\"zustaendige\":[\"zz\"]}");

        var eintrag = Verlaufsdarstellung.Bilde(zeile, Verweise());

        Assert.That(((IReadOnlyList<Verlaufsperson>)eintrag.Felder["zustaendige"]!).Single(), Is.EqualTo(new Verlaufsperson("zz", "zz", false)));
    }

    [Test]
    public void Das_Ausgliedern_nennt_Text_Kennung_und_Nummer_der_neuen_Aufgabe_wenn_sie_sichtbar_ist()
    {
        var zeile = Feld("teilaufgabe.entfernt", $"{{\"teilaufgabeId\":\"{Teilaufgabe}\",\"text\":\"B\",\"erledigt\":false,\"version\":1,\"nach\":null,\"neueAufgabeId\":\"{NeueAufgabe}\"}}", null);

        var eintrag = Verlaufsdarstellung.Bilde(zeile, Verweise());

        Assert.That(eintrag.Art, Is.EqualTo("teilaufgabe.ausgegliedert"));
        Assert.That(eintrag.Felder["text"], Is.EqualTo("B"));
        Assert.That(eintrag.Felder["neueAufgabeId"], Is.EqualTo(NeueAufgabe.ToString("D")));
        Assert.That(eintrag.Felder["neueAufgabeNummer"], Is.EqualTo("entwicklung#2"));
    }

    [Test]
    public void Das_Ausgliedern_nennt_ohne_Sicht_beide_null_und_ist_gleich_dem_Eintrag_einer_geloeschten_Aufgabe()
    {
        var zeile = Feld("teilaufgabe.entfernt", $"{{\"teilaufgabeId\":\"{Teilaufgabe}\",\"text\":\"B\",\"neueAufgabeId\":\"{NeueAufgabe}\"}}", null);

        var ohneSicht = Verlaufsdarstellung.Bilde(zeile, Verweise(null));

        Assert.That(ohneSicht.Art, Is.EqualTo("teilaufgabe.ausgegliedert"));
        Assert.That(ohneSicht.Felder.Keys, Is.EquivalentTo(new[] { "text", "neueAufgabeId", "neueAufgabeNummer" }));
        Assert.That(ohneSicht.Felder["neueAufgabeId"], Is.Null);
        Assert.That(ohneSicht.Felder["neueAufgabeNummer"], Is.Null);
        Assert.That(ohneSicht.Felder["text"], Is.EqualTo("B"));
    }

    [Test]
    public void Ein_Entfernen_ohne_neue_Aufgabe_bleibt_ein_Entfernen_nur_mit_Text()
    {
        var zeile = Feld("teilaufgabe.entfernt", $"{{\"teilaufgabeId\":\"{Teilaufgabe}\",\"text\":\"B\",\"erledigt\":false,\"version\":1,\"nach\":null}}", null);

        var eintrag = Verlaufsdarstellung.Bilde(zeile, Verweise());

        Assert.That(eintrag.Art, Is.EqualTo("teilaufgabe.entfernt"));
        Assert.That(eintrag.Felder.Keys, Is.EquivalentTo(new[] { "text" }));
    }

    [Test]
    public void Der_anonyme_Eintrag_traegt_genau_die_Grundfelder_fuer_Bewegen_und_Zugang_gleich()
    {
        var bewegen = Verlaufsdarstellung.Bilde(Wechsel("aufgabe.bewegt", 8, false, 100, 101), Verweise());
        var zugang = Verlaufsdarstellung.Bilde(Wechsel("aufgabe.zugang", 8, false, null, 101), Verweise());

        Assert.That(bewegen.Art, Is.EqualTo("aufgabe.bewegt-anonym"));
        Assert.That(bewegen.Felder, Is.Empty);
        Assert.That(JsonSerializer.Serialize(bewegen, JsonOptionen), Is.EqualTo(JsonSerializer.Serialize(zugang, JsonOptionen)), "byte-gleich");
        Assert.That(JsonSerializer.Serialize(bewegen, JsonOptionen), Does.Not.Contain("entwicklung").And.Not.Contain("Zu erledigen").And.Not.Contain("100").And.Not.Contain("101").And.Not.Contain("\"8\""));
    }

    [Test]
    public void Eine_Feldaenderung_wird_bei_jeder_Sicht_mit_ihren_Feldern_gebildet()
    {
        var zeile = Feld("aufgabe.titel", "alt", "neu");

        var eintrag = Verlaufsdarstellung.Bilde(zeile, Verweise());

        Assert.That(eintrag.Art, Is.EqualTo("aufgabe.titel"));
        Assert.That(eintrag.Felder["alt"], Is.EqualTo("alt"));
        Assert.That(eintrag.Felder["neu"], Is.EqualTo("neu"));
    }

    [Test]
    public void Wer_und_ueber_folgen_der_Person_der_Handlung_und_dem_Benutzer_des_Keys()
    {
        var ueberKey = Feld("aufgabe.titel", "a", "b", personId: 3);
        var altzeile = ueberKey with { PersonId = null };

        var agent = Verlaufsdarstellung.Bilde(ueberKey, Verweise());
        var alt = Verlaufsdarstellung.Bilde(altzeile, Verweise());

        Assert.That(agent.Wer, Is.EqualTo(new Verlaufsperson("entw", "Entwickler-Agent", false)));
        Assert.That(agent.Ueber, Is.EqualTo(new Verlaufsperson("mi", "Mi Marke-Name-113", false)));
        Assert.That(alt.Wer.Kuerzel, Is.EqualTo("mi"), "Altzeile ohne PersonId: die Person des Benutzers");
        Assert.That(alt.Ueber, Is.Null);
    }

    [Test]
    public void Ein_Nachtrag_traegt_die_Schreibzeit_ein_anderer_Eintrag_nicht()
    {
        var nachtrag = Feld("aufgabe.titel", "a", "b") with { Nachgetragen = true };

        Assert.That(Verlaufsdarstellung.Bilde(nachtrag, Verweise()).GeschriebenAm, Is.EqualTo(nachtrag.GeschriebenAm));
        Assert.That(Verlaufsdarstellung.Bilde(Feld("aufgabe.titel", "a", "b"), Verweise()).GeschriebenAm, Is.Null);
    }

    [Test]
    public void Eine_geloeschte_Spalte_steht_mit_Name_null()
    {
        var eintrag = Verlaufsdarstellung.Bilde(Wechsel("aufgabe.bewegt", 7, true, 102, 101), Verweise());

        Assert.That(eintrag.Felder["von"], Is.EqualTo(new Verlaufsspalte(102, null)));
        Assert.That(eintrag.Felder["nach"], Is.EqualTo(new Verlaufsspalte(101, "In Arbeit")));
    }

    [Test]
    public void Der_Bedarf_nennt_nur_was_der_Betrachter_sehen_darf()
    {
        var verborgen = Wechsel("aufgabe.bewegt", 8, false, 100, 101);
        var sichtbar = Wechsel("aufgabe.bewegt", 7, true, 100, 101);

        var bedarf = Verlaufsdarstellung.SammleBedarf([verborgen]);
        var bedarfSichtbar = Verlaufsdarstellung.SammleBedarf([sichtbar]);

        Assert.That(bedarf.Boards, Is.Empty, "ein verborgenes Board wird nie aufgelöst");
        Assert.That(bedarf.Spalten, Is.Empty);
        Assert.That(bedarfSichtbar.Boards, Is.EquivalentTo(new[] { 7 }));
        Assert.That(bedarfSichtbar.Spalten, Is.EquivalentTo(new[] { 100, 101 }));
    }

    [Test]
    public void Wenn_die_Beschreibung_geaendert_wurde_dann_steht_nur_die_Laenge_als_Zahl_im_Eintrag()
    {
        var eintrag = Verlaufsdarstellung.Bilde(Feld("aufgabe.beschreibung", null, "1234"), Verweise());

        Assert.That(eintrag.Felder["laenge"], Is.EqualTo(1234).And.TypeOf<int>());
    }
}
