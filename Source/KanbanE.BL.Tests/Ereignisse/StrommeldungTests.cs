using System.Text.Json;
using KanbanE.BL.Ereignisse;

namespace KanbanE.BL.Tests.Ereignisse;

// Angriffsmatrix I0070 R1–R3: genau eine Felderliste je Art, nie ein Inhalt, fehlende Werte fallen weg.
[TestFixture]
public sealed class StrommeldungTests
{
    private static readonly DateTimeOffset Zeit = new(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);
    private static readonly Guid Aufgabe = Guid.Parse("0d9a3f10-7b6c-4c53-9a1d-2c2f4d0a1b11");

    private static readonly (string Art, string[] Schluessel)[] FelderJeArt =
    [
        ("aufgabe.bewegt", ["id", "art", "board", "zeit", "aufgabe", "spalte", "vonSpalte"]),
        ("aufgabe.umgeordnet", ["id", "art", "board", "zeit", "aufgabe", "spalte", "vonSpalte"]),
        ("aufgabe.angelegt", ["id", "art", "board", "zeit", "aufgabe", "spalte"]),
        ("aufgabe.geaendert", ["id", "art", "board", "zeit", "aufgabe"]),
        ("aufgaben.geaendert", ["id", "art", "board", "zeit", "zahl"]),
        ("aufgaben.angelegt", ["id", "art", "board", "zeit", "zahl"]),
        ("aufgabe.kommentiert", ["id", "art", "board", "zeit", "aufgabe"]),
        ("aufgabe.fortschritt", ["id", "art", "board", "zeit", "aufgabe"]),
        ("info.geaendert", ["id", "art", "board", "zeit"]),
        ("board.angelegt", ["id", "art", "board", "zeit"]),
        ("board.umbenannt", ["id", "art", "board", "zeit"]),
        ("board.archiviert", ["id", "art", "board", "zeit"]),
        ("board.geloescht", ["id", "art", "board", "zeit"]),
        ("board.platz-entfernt", ["id", "art", "board", "zeit"]),
        ("board.dupliziert", ["id", "art", "board", "zeit"]),
        ("spalte.angelegt", ["id", "art", "board", "zeit", "spalte"]),
        ("spalte.umbenannt", ["id", "art", "board", "zeit", "spalte"]),
        ("spalte.geordnet", ["id", "art", "board", "zeit", "spalte"]),
        ("spalte.entfernt", ["id", "art", "board", "zeit", "spalte"]),
        ("spalte.eingestellt", ["id", "art", "board", "zeit", "spalte"]),
        ("klassen.quelle-gesetzt", ["id", "art", "board", "zeit"]),
        ("klasse.angelegt", ["id", "art", "board", "zeit"]),
        ("klasse.geaendert", ["id", "art", "board", "zeit"]),
        ("klasse.entfernt", ["id", "art", "board", "zeit"]),
        ("board.berichtsbasis-geaendert", ["id", "art", "board", "zeit"]),
        ("board.termin-gesetzt", ["id", "art", "board", "zeit"]),
        ("board.termin-geaendert", ["id", "art", "board", "zeit"]),
        ("board.termin-entfernt", ["id", "art", "board", "zeit"]),
        ("board.fever-geaendert", ["id", "art", "board", "zeit"]),
        ("board.anwendung-gebunden", ["id", "art", "board", "zeit"]),
        ("board.anwendung-geloest", ["id", "art", "board", "zeit"]),
        ("board.transkripte-geaendert", ["id", "art", "board", "zeit"]),
        ("recht.gewaehrt", ["id", "art", "board", "zeit"]),
        ("recht.geaendert", ["id", "art", "board", "zeit"]),
        ("recht.entzogen", ["id", "art", "board", "zeit"])
    ];

    // R1: je Art genau diese Schlüssel; Mutant „Titel dazu“ oder „Feld fehlt“ macht den Test rot.
    [Test]
    public void R1_Wenn_ein_Rahmen_gebaut_wird_dann_hat_jede_Art_genau_ihre_Felderliste()
    {
        foreach (var (art, schluessel) in FelderJeArt)
        {
            var rahmen = Strommeldung.Bilde(new GeschriebenesEreignis(7, 1, art, Zeit, Aufgabe, 5, 3, Zahl: 3), "entwicklung");
            Assert.That(rahmen, Is.Not.Null, art);
            var daten = Daten(rahmen);
            Assert.That(daten.EnumerateObject().Select(feld => feld.Name), Is.EqualTo(schluessel), art);
        }
    }

    [Test]
    public void Wenn_das_Ereignis_nachgetragen_ist_dann_meldet_der_Rahmen_die_Schreibzeit_und_nie_den_fachlichen_Zeitpunkt()
    {
        var nachgetragen = new DateTimeOffset(2026, 3, 1, 8, 0, 0, TimeSpan.Zero);
        var ereignis = new GeschriebenesEreignis(7, 1, "aufgabe.bewegt", nachgetragen, Aufgabe, 5, 3, GeschriebenAm: Zeit);
        var heute = new GeschriebenesEreignis(8, 1, "aufgabe.bewegt", Zeit, Aufgabe, 5, 3);

        var rahmen = Strommeldung.Bilde(ereignis, "entwicklung")!;
        var daten = Daten(rahmen);

        Assert.That(daten.GetProperty("zeit").GetDateTimeOffset(), Is.EqualTo(Zeit));
        Assert.That(rahmen, Does.Not.Contain("2026-03-01"));
        Assert.That(rahmen, Does.StartWith("id: 7\n"));
        Assert.That(daten.EnumerateObject().Select(feld => feld.Name), Is.EqualTo(Daten(Strommeldung.Bilde(heute, "entwicklung")!).EnumerateObject().Select(feld => feld.Name)),
            "kein zeitpunkt, kein nachgetragen: dieselbe Felderliste wie ohne Nachtrag");
    }

    [Test]
    public void R1_Wenn_die_Felderliste_abgefragt_wird_dann_stimmt_sie_mit_den_gebauten_Rahmen_ueberein()
    {
        Assert.That(Strommeldung.Arten, Is.EquivalentTo(FelderJeArt.Select(eintrag => eintrag.Art)));
        foreach (var (art, schluessel) in FelderJeArt)
        {
            Assert.That(Strommeldung.Felder(art), Is.EqualTo(schluessel), art);
        }

        Assert.That(Strommeldung.Felder("aufgabe.unbekannt"), Is.Null);
        Assert.That(Strommeldung.Felder("aufgabe.board-entfernt"), Is.Null);
    }

    // B1257 (ADR-0082 Entscheidung 8): der Weckruf einer Klasse nennt Art, Board und Zeit — nie Bezeichnung, Schlüssel oder Farbe.
    [TestCase("klassen.quelle-gesetzt")]
    [TestCase("klasse.angelegt")]
    [TestCase("klasse.geaendert")]
    [TestCase("klasse.entfernt")]
    public void Wenn_eine_Klasse_gemeldet_wird_dann_traegt_der_Rahmen_weder_Bezeichnung_noch_Schluessel_noch_Farbe(string art)
    {
        var ereignis = new GeschriebenesEreignis(7, 1, art, Zeit, Aufgabe, 5, 3);

        var rahmen = Strommeldung.Bilde(ereignis, "entwicklung")!;

        Assert.That(rahmen, Does.Contain($"event: {art}\n").And.Contain("\"board\":\"entwicklung\""), "Positivkontrolle: Art und Board stehen im Rahmen");
        Assert.That(rahmen, Does.Not.Contain("Geheimprojekt").And.Not.Contain("risiko").And.Not.Contain("orange").And.Not.Contain("aufgabe").And.Not.Contain("spalte"));
        Assert.That(Daten(rahmen).EnumerateObject().Select(feld => feld.Name), Is.EqualTo(new[] { "id", "art", "board", "zeit" }));
    }

    // B1326 (ADR-0085 Entscheidung 7; Angriffsmatrix I0080 J1): der Weckruf der Berichtsbasis trägt weder Datum noch Spalten-Id noch Namen.
    [Test]
    public void Wenn_die_Berichtsbasis_gemeldet_wird_dann_traegt_der_Rahmen_weder_Datum_noch_Spalte_noch_Namen()
    {
        var ereignis = new GeschriebenesEreignis(7, 1, "board.berichtsbasis-geaendert", Zeit, Aufgabe, 5, 3);

        var rahmen = Strommeldung.Bilde(ereignis, "entwicklung")!;

        Assert.That(rahmen, Does.Contain("event: board.berichtsbasis-geaendert\n").And.Contain("\"board\":\"entwicklung\""), "Positivkontrolle: Art und Board stehen im Rahmen");
        Assert.That(Daten(rahmen).EnumerateObject().Select(feld => feld.Name), Is.EqualTo(new[] { "id", "art", "board", "zeit" }));
        Assert.That(rahmen, Does.Not.Contain("aufgabe").And.Not.Contain("spalte").And.Not.Contain("von").And.Not.Contain("nach").And.Not.Contain("2026-11-01"));
    }

    // B1339 (ADR-0086 Entscheidung 7; Angriffsmatrix I0081 J2): der Weckruf der Fever-Einstellungen trägt keinen Wert und keinen Feldnamen.
    [Test]
    public void Wenn_die_Fever_Einstellung_gemeldet_wird_dann_traegt_der_Rahmen_weder_Wert_noch_Feldnamen()
    {
        var ereignis = new GeschriebenesEreignis(7, 1, "board.fever-geaendert", Zeit, Aufgabe, 5, 3);

        var rahmen = Strommeldung.Bilde(ereignis, "entwicklung")!;

        Assert.That(rahmen, Does.Contain("event: board.fever-geaendert\n").And.Contain("\"board\":\"entwicklung\""), "Positivkontrolle: Art und Board stehen im Rahmen");
        Assert.That(Daten(rahmen).EnumerateObject().Select(feld => feld.Name), Is.EqualTo(new[] { "id", "art", "board", "zeit" }));
        Assert.That(rahmen, Does.Not.Contain("aufgabe").And.Not.Contain("puffer").And.Not.Contain("perzentil").And.Not.Contain("zieltermin").And.Not.Contain("gelb"));
    }

    // B1350 (ADR-0087; Angriffsmatrix I0082 J1): der Weckruf der Transkripteinstellung trägt weder Wert noch Wort.
    [Test]
    public void Wenn_die_Transkripteinstellung_gemeldet_wird_dann_traegt_der_Rahmen_weder_Wert_noch_Wort()
    {
        var ereignis = new GeschriebenesEreignis(7, 1, "board.transkripte-geaendert", Zeit, Aufgabe, 5, 3);

        var rahmen = Strommeldung.Bilde(ereignis, "entwicklung")!;

        Assert.That(rahmen, Does.Contain("event: board.transkripte-geaendert\n").And.Contain("\"board\":\"entwicklung\""), "Positivkontrolle: Art und Board stehen im Rahmen");
        Assert.That(Daten(rahmen).EnumerateObject().Select(feld => feld.Name), Is.EqualTo(new[] { "id", "art", "board", "zeit" }));
        Assert.That(rahmen, Does.Not.Contain("aufgabe").And.Not.Contain("erfassen").And.Not.Contain("vorgabe").And.Not.Contain("aus\""));
    }

    [Test]
    public void R2_Wenn_ein_Zug_gemeldet_wird_dann_sind_Aufgabe_Text_und_Spalten_Zahlen()
    {
        var daten = Daten(Strommeldung.Bilde(new GeschriebenesEreignis(7, 1, "aufgabe.bewegt", Zeit, Aufgabe, 5, 3), "entwicklung"));

        Assert.That(daten.GetProperty("aufgabe").ValueKind, Is.EqualTo(JsonValueKind.String));
        Assert.That(daten.GetProperty("aufgabe").GetString(), Is.EqualTo("0d9a3f10-7b6c-4c53-9a1d-2c2f4d0a1b11"));
        Assert.That(daten.GetProperty("spalte").ValueKind, Is.EqualTo(JsonValueKind.Number));
        Assert.That(daten.GetProperty("spalte").GetInt32(), Is.EqualTo(5));
        Assert.That(daten.GetProperty("vonSpalte").ValueKind, Is.EqualTo(JsonValueKind.Number));
        Assert.That(daten.GetProperty("vonSpalte").GetInt32(), Is.EqualTo(3));
    }

    // R3: Altzeilen ohne Werte — kein „null“, keine 0, keine leere Kennung, keine Ausnahme.
    [Test]
    public void R3_Wenn_Werte_fehlen_dann_fallen_die_Felder_weg_und_der_Rahmen_bleibt_gueltig()
    {
        var ohneWerte = new (Guid? Aufgabe, int? Spalte, int? Von, string[] Erwartet)[]
        {
            (null, null, null, ["id", "art", "board", "zeit"]),
            (Aufgabe, null, null, ["id", "art", "board", "zeit", "aufgabe"]),
            (null, 5, 3, ["id", "art", "board", "zeit", "spalte", "vonSpalte"]),
            (Aufgabe, 5, null, ["id", "art", "board", "zeit", "aufgabe", "spalte"]),
            (Guid.Empty, 0, -1, ["id", "art", "board", "zeit"])
        };

        foreach (var art in new[] { "aufgabe.bewegt", "aufgabe.umgeordnet", "aufgabe.angelegt" })
        {
            foreach (var (aufgabe, spalte, von, erwartet) in ohneWerte)
            {
                var rahmen = Strommeldung.Bilde(new GeschriebenesEreignis(7, 1, art, Zeit, aufgabe, spalte, von), "entwicklung");
                var schluessel = Daten(rahmen).EnumerateObject().Select(feld => feld.Name).ToArray();
                var erlaubt = Strommeldung.Felder(art)!;
                Assert.That(schluessel, Is.EqualTo(erwartet.Where(erlaubt.Contains).ToArray()), $"{art} {aufgabe} {spalte} {von}");
                Assert.That(rahmen, Does.Not.Contain("null").And.Not.Contain("00000000-0000"));
            }
        }
    }

    [Test]
    public void Wenn_eine_Art_nicht_im_Strom_vorkommt_dann_gibt_es_keinen_Rahmen()
    {
        Assert.That(Strommeldung.Bilde(new GeschriebenesEreignis(7, 1, "aufgabe.unbekannt", Zeit, Aufgabe, 5, 3), "entwicklung"), Is.Null);
    }

    [Test]
    public void Der_Rahmen_ist_ein_Block_aus_id_event_und_einer_data_Zeile()
    {
        var rahmen = Strommeldung.Bilde(new GeschriebenesEreignis(7, 1, "aufgabe.angelegt", Zeit, Aufgabe, 5), "entwicklung")!;

        var zeilen = rahmen.Split('\n');
        Assert.That(zeilen[0], Is.EqualTo("id: 7"));
        Assert.That(zeilen[1], Is.EqualTo("event: aufgabe.angelegt"));
        Assert.That(zeilen[2], Does.StartWith("data: {"));
        Assert.That(zeilen[3..], Is.EqualTo(new[] { "", "" }));
    }

    [Test]
    public void Die_Beschreibung_nennt_jede_Art_mit_genau_ihrer_Felderliste()
    {
        var beschreibung = Strommeldung.Beschreibung();

        foreach (var (art, schluessel) in FelderJeArt.Where(eintrag => eintrag.Schluessel.Length > 4))
        {
            Assert.That(beschreibung, Does.Contain($"{art}: {string.Join(", ", schluessel[4..])}"), art);
        }

        Assert.That(beschreibung, Does.Contain("nie Titel"));
        Assert.That(beschreibung, Does.Contain("board.umbenannt"));
    }

    private static JsonElement Daten(string? rahmen)
    {
        var zeile = rahmen!.Split('\n').Single(eintrag => eintrag.StartsWith("data: ", StringComparison.Ordinal));
        return JsonDocument.Parse(zeile["data: ".Length..]).RootElement;
    }
}
