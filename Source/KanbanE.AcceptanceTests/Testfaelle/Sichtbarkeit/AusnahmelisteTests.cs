using KanbanE.AcceptanceTests.Testsprache.Sichtbarkeit;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Sichtbarkeit;

// I0090 F0103 (R00136, Angriffsmatrix I0090 F4, F13, F14, X12, X15, X16): die Messwerkzeuge des Sichtbarkeitstests werden selbst geprüft. Die Ausnahmen der festen Liste
// gelten nur an ihrem Weg und Feld, der Scan sieht auch Köpfe und Schreibweisen, und die Termin-, Kommentar- und Spalten-Id weichen in der Welt mit „Personal“ wirklich ab.
[TestFixture]
[Category("Akzeptanz")]
public class AusnahmelisteTests
{
    private static readonly IReadOnlyDictionary<Guid, string> KeineNamen = new Dictionary<Guid, string>();

    private static Apiantwort Antwort(string inhalt, params string[] koepfe) => new(200, inhalt, [], koepfe, default);

    [Test]
    public void Wenn_die_Ausnahmeliste_gilt_dann_hat_sie_genau_elf_Zeilen_je_mit_Weg_Feld_und_Grund()
    {
        Assert.That(Ausnahmeliste.Alle, Has.Count.EqualTo(11));
        Assert.That(Ausnahmeliste.Alle.Select(zeile => zeile.Nummer), Is.EqualTo(new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11 }));
        Assert.That(Ausnahmeliste.Alle.Where(zeile => zeile.Weg.Length == 0 || zeile.Feld.Length == 0 || zeile.Grund.Length == 0), Is.Empty);
    }

    // B1369 / A00144 Ausnahme 8: genau `weiter`, genau an der Liste; dieselbe Abweichung in einem anderen Feld oder an einem anderen Weg ist ein Unterschied.
    [Test]
    public void Wenn_nur_weiter_der_Liste_abweicht_dann_gilt_die_Ausnahme_aber_nicht_bei_anderem_Feld_oder_anderem_Weg()
    {
        const string links = """{"aufgaben":[{"titel":"A","boards":[]}],"weiter":"MS4z"}""";
        const string rechts = """{"aufgaben":[{"titel":"A","boards":[]}],"weiter":"MS43"}""";
        const string anderesFeld = """{"aufgaben":[{"titel":"B","boards":[]}],"weiter":"MS43"}""";
        const string imElement = """{"aufgaben":[{"titel":"A","boards":[],"weiter":"MS43"}],"weiter":"MS4z"}""";
        const string fehlt = """{"aufgaben":[{"titel":"A","boards":[]}],"weiter":null}""";

        Assert.That(Antwortvergleich.Unterschiede(Ausnahmeliste.Aufgabenliste, Antwort(links), Antwort(rechts), KeineNamen, KeineNamen), Is.Empty, "Zeile 8: nur weiter");
        Assert.That(Antwortvergleich.Unterschiede(Ausnahmeliste.Aufgabenliste, Antwort(links), Antwort(anderesFeld), KeineNamen, KeineNamen), Is.Not.Empty, "der Titel zählt");
        Assert.That(Antwortvergleich.Unterschiede(Ausnahmeliste.Aufgabenliste, Antwort(links), Antwort(imElement), KeineNamen, KeineNamen), Is.Not.Empty, "weiter im Element ist ein anderes Feld");
        Assert.That(Antwortvergleich.Unterschiede("GET /api/boards/{slug}/info", Antwort(links), Antwort(rechts), KeineNamen, KeineNamen), Is.Not.Empty, "weiter gilt nur am Weg der Liste");
        Assert.That(Antwortvergleich.Unterschiede(Ausnahmeliste.Aufgabenliste, Antwort(links), Antwort(fehlt), KeineNamen, KeineNamen), Is.Empty, "ob weiter null ist oder ein Wert, hängt an der Folge, nicht am Inhalt");
    }

    // Zeile 10 (PO #113 Frage 2): genau `weiter` des Verlaufs; ein anderes Feld oder ein anderer Weg zählt.
    [Test]
    public void Wenn_nur_weiter_des_Verlaufs_abweicht_dann_gilt_die_Ausnahme_aber_nicht_bei_anderem_Feld_oder_Weg()
    {
        const string links = """{"eintraege":[{"art":"aufgabe.titel","zeitpunkt":"2026-12-01T10:00:00+01:00","alt":"a","neu":"b"}],"anzahl":1,"weiter":"639000000000000000.4"}""";
        const string rechts = """{"eintraege":[{"art":"aufgabe.titel","zeitpunkt":"2026-12-01T10:00:00+01:00","alt":"a","neu":"b"}],"anzahl":1,"weiter":"639000000000000000.9"}""";
        const string andererWert = """{"eintraege":[{"art":"aufgabe.titel","zeitpunkt":"2026-12-01T10:00:00+01:00","alt":"a","neu":"c"}],"anzahl":1,"weiter":"639000000000000000.9"}""";
        const string nummerImEintrag = """{"eintraege":[{"art":"aufgabe.titel","zeitpunkt":"2026-12-01T10:00:00+01:00","alt":"a","neu":"b","nr":9}],"anzahl":1,"weiter":"639000000000000000.4"}""";

        Assert.That(Antwortvergleich.Unterschiede(Ausnahmeliste.Verlauf, Antwort(links), Antwort(rechts), KeineNamen, KeineNamen), Is.Empty, "Zeile 10: nur weiter");
        Assert.That(Antwortvergleich.Unterschiede(Ausnahmeliste.Verlauf, Antwort(links), Antwort(andererWert), KeineNamen, KeineNamen), Is.Not.Empty, "ein anderer Wert zählt");
        Assert.That(Antwortvergleich.Unterschiede(Ausnahmeliste.Verlauf, Antwort(links), Antwort(nummerImEintrag), KeineNamen, KeineNamen), Is.Not.Empty, "eine Nummer im Eintrag ist nicht Teil der Ausnahme");
        Assert.That(Antwortvergleich.Unterschiede("GET /api/aufgaben/{guid}/kommentare", Antwort(links), Antwort(rechts), KeineNamen, KeineNamen), Is.Not.Empty, "weiter gilt nur am Weg des Verlaufs");
    }

    // Zeile 11 (PO #113 Frage 1): genau die anonymen Einträge mit den fünf Grundfeldern und `anzahl` um deren Zahl; trägt ein anonymer Eintrag einen Ort, ein anderes Feld oder weicht anzahl anders ab, ist es ein Unterschied.
    [Test]
    public void Wenn_nur_anonyme_Eintraege_ohne_Ort_fehlen_dann_gilt_die_Ausnahme_nie_bei_einem_Ort_einem_anderen_Eintrag_oder_falscher_Anzahl()
    {
        const string ohne = """{"eintraege":[{"art":"aufgabe.angelegt","zeitpunkt":"2026-12-01T10:00:00+01:00","nachgetragen":null,"wer":{"kuerzel":"mi"},"ueber":null,"titel":"T"}],"anzahl":1,"weiter":null}""";
        const string mit = """{"eintraege":[{"art":"aufgabe.bewegt-anonym","zeitpunkt":"2026-12-02T10:00:00+01:00","nachgetragen":null,"wer":{"kuerzel":"mi"},"ueber":null},{"art":"aufgabe.angelegt","zeitpunkt":"2026-12-01T10:00:00+01:00","nachgetragen":null,"wer":{"kuerzel":"mi"},"ueber":null,"titel":"T"}],"anzahl":2,"weiter":null}""";
        const string mitOrt = """{"eintraege":[{"art":"aufgabe.bewegt-anonym","zeitpunkt":"2026-12-02T10:00:00+01:00","nachgetragen":null,"wer":{"kuerzel":"mi"},"ueber":null,"board":{"slug":"x"}},{"art":"aufgabe.angelegt","zeitpunkt":"2026-12-01T10:00:00+01:00","nachgetragen":null,"wer":{"kuerzel":"mi"},"ueber":null,"titel":"T"}],"anzahl":2,"weiter":null}""";
        const string falscheAnzahl = """{"eintraege":[{"art":"aufgabe.bewegt-anonym","zeitpunkt":"2026-12-02T10:00:00+01:00","nachgetragen":null,"wer":{"kuerzel":"mi"},"ueber":null},{"art":"aufgabe.angelegt","zeitpunkt":"2026-12-01T10:00:00+01:00","nachgetragen":null,"wer":{"kuerzel":"mi"},"ueber":null,"titel":"T"}],"anzahl":3,"weiter":null}""";
        const string andererEintrag = """{"eintraege":[{"art":"aufgabe.titel","zeitpunkt":"2026-12-02T10:00:00+01:00","nachgetragen":null,"wer":{"kuerzel":"mi"},"ueber":null,"alt":"a","neu":"b"},{"art":"aufgabe.angelegt","zeitpunkt":"2026-12-01T10:00:00+01:00","nachgetragen":null,"wer":{"kuerzel":"mi"},"ueber":null,"titel":"T"}],"anzahl":2,"weiter":null}""";

        Assert.That(Antwortvergleich.Unterschiede(Ausnahmeliste.Verlauf, Antwort(ohne), Antwort(mit), KeineNamen, KeineNamen), Is.Empty, "Zeile 11: der anonyme Eintrag und seine Zählung");
        Assert.That(Antwortvergleich.Unterschiede(Ausnahmeliste.Verlauf, Antwort(ohne), Antwort(mitOrt), KeineNamen, KeineNamen), Is.Not.Empty, "ein Ort im anonymen Eintrag ist keine Ausnahme");
        Assert.That(Antwortvergleich.Unterschiede(Ausnahmeliste.Verlauf, Antwort(ohne), Antwort(falscheAnzahl), KeineNamen, KeineNamen), Is.Not.Empty, "anzahl nur um die anonymen Einträge");
        Assert.That(Antwortvergleich.Unterschiede(Ausnahmeliste.Verlauf, Antwort(ohne), Antwort(andererEintrag), KeineNamen, KeineNamen), Is.Not.Empty, "ein anderer Eintrag ist kein anonymer");
    }

    // Zeile 9 (PO #43 Entscheidung 1): genau `weiter` oben und `nr` im Wechsel; `nach` (Spalte) und jedes andere Feld zählen, und nur an diesem Weg.
    [Test]
    public void Wenn_nur_nr_und_weiter_der_Spaltenwechsel_abweichen_dann_gilt_die_Ausnahme_aber_nicht_bei_anderem_Feld_Objekt_nach_oder_anderem_Weg()
    {
        const string links = """{"wechsel":[{"nr":4,"aufgabe":{"id":"x"},"von":null,"nach":{"id":1,"name":"A","entfernt":false},"zeitpunkt":"2026-12-01T10:00:00+01:00"}],"weiter":"MS40"}""";
        const string rechts = """{"wechsel":[{"nr":9,"aufgabe":{"id":"x"},"von":null,"nach":{"id":1,"name":"A","entfernt":false},"zeitpunkt":"2026-12-01T10:00:00+01:00"}],"weiter":"MS45"}""";
        const string andereSpalte = """{"wechsel":[{"nr":9,"aufgabe":{"id":"x"},"von":null,"nach":{"id":2,"name":"A","entfernt":false},"zeitpunkt":"2026-12-01T10:00:00+01:00"}],"weiter":"MS45"}""";
        const string andererName = """{"wechsel":[{"nr":9,"aufgabe":{"id":"x"},"von":null,"nach":{"id":1,"name":"B","entfernt":false},"zeitpunkt":"2026-12-01T10:00:00+01:00"}],"weiter":"MS45"}""";
        const string andereZeit = """{"wechsel":[{"nr":9,"aufgabe":{"id":"x"},"von":null,"nach":{"id":1,"name":"A","entfernt":false},"zeitpunkt":"2026-12-01T10:00:00+01:00","nachgetragen":true}],"weiter":"MS45"}""";
        const string nrImNach = """{"wechsel":[{"nr":4,"aufgabe":{"id":"x"},"von":null,"nach":{"id":1,"name":"A","entfernt":false,"nr":7},"zeitpunkt":"2026-12-01T10:00:00+01:00"}],"weiter":"MS40"}""";
        const string andereAnzahl = """{"wechsel":[],"weiter":null}""";

        Assert.That(Antwortvergleich.Unterschiede(Ausnahmeliste.Spaltenwechsel, Antwort(links), Antwort(rechts), KeineNamen, KeineNamen), Is.Empty, "Zeile 9: nur nr und weiter");
        Assert.That(Antwortvergleich.Unterschiede(Ausnahmeliste.Spaltenwechsel, Antwort(links), Antwort(andereSpalte), KeineNamen, KeineNamen), Is.Not.Empty, "die Spalten-Id im Objekt nach zählt");
        Assert.That(Antwortvergleich.Unterschiede(Ausnahmeliste.Spaltenwechsel, Antwort(links), Antwort(andererName), KeineNamen, KeineNamen), Is.Not.Empty, "der Name zählt");
        Assert.That(Antwortvergleich.Unterschiede(Ausnahmeliste.Spaltenwechsel, Antwort(links), Antwort(andereZeit), KeineNamen, KeineNamen), Is.Not.Empty, "jedes andere Feld des Wechsels zählt");
        Assert.That(Antwortvergleich.Unterschiede(Ausnahmeliste.Spaltenwechsel, Antwort(links), Antwort(nrImNach), KeineNamen, KeineNamen), Is.Not.Empty, "ein nr im Objekt nach ist nicht Teil der Ausnahme");
        Assert.That(Antwortvergleich.Unterschiede(Ausnahmeliste.Spaltenwechsel, Antwort(links), Antwort(andereAnzahl), KeineNamen, KeineNamen), Is.Not.Empty, "die Anzahl zählt");
        Assert.That(Antwortvergleich.Unterschiede("GET /api/boards/{slug}/info", Antwort(links), Antwort(rechts), KeineNamen, KeineNamen), Is.Not.Empty, "nr und weiter gelten nur an diesem Weg");
    }

    [Test]
    public void Wenn_nur_die_Termin_Id_abweicht_dann_gilt_die_Ausnahme_aber_nicht_bei_Name_Datum_oder_Anzahl()
    {
        const string links = """{"termine":[{"id":7,"name":"Release","datum":"2026-12-15"}]}""";
        const string rechts = """{"termine":[{"id":9,"name":"Release","datum":"2026-12-15"}]}""";
        const string anderer = """{"termine":[{"id":9,"name":"Anders","datum":"2026-12-15"}]}""";
        const string mehr = """{"termine":[{"id":9,"name":"Release","datum":"2026-12-15"},{"id":10,"name":"x","datum":"2026-12-16"}]}""";

        Assert.That(Antwortvergleich.Unterschiede(Ausnahmeliste.Termine, Antwort(links), Antwort(rechts), KeineNamen, KeineNamen), Is.Empty, "Zeile 6: nur die Id");
        Assert.That(Antwortvergleich.Unterschiede(Ausnahmeliste.Termine, Antwort(links), Antwort(anderer), KeineNamen, KeineNamen), Is.Not.Empty, "F13: der Name zählt");
        Assert.That(Antwortvergleich.Unterschiede(Ausnahmeliste.Termine, Antwort(links), Antwort(mehr), KeineNamen, KeineNamen), Is.Not.Empty, "F13: die Anzahl zählt");
    }

    [Test]
    public void Wenn_nur_die_Kommentar_Id_abweicht_dann_gilt_die_Ausnahme_aber_nicht_bei_Text_Person_oder_Anzahl_und_nicht_an_anderen_Wegen()
    {
        const string links = """{"anzahl":1,"kommentare":[{"id":2,"text":"Läuft","person":{"kuerzel":"mi"}}]}""";
        const string rechts = """{"anzahl":1,"kommentare":[{"id":3,"text":"Läuft","person":{"kuerzel":"mi"}}]}""";
        const string anderer = """{"anzahl":1,"kommentare":[{"id":3,"text":"Anders","person":{"kuerzel":"mi"}}]}""";
        const string mehr = """{"anzahl":2,"kommentare":[{"id":3,"text":"Läuft","person":{"kuerzel":"mi"}},{"id":4,"text":"x","person":{"kuerzel":"mi"}}]}""";

        Assert.That(Antwortvergleich.Unterschiede(Ausnahmeliste.Kommentare, Antwort(links), Antwort(rechts), KeineNamen, KeineNamen), Is.Empty, "Zeile 7: nur die Id");
        Assert.That(Antwortvergleich.Unterschiede(Ausnahmeliste.Kommentare, Antwort(links), Antwort(anderer), KeineNamen, KeineNamen), Is.Not.Empty, "der Text zählt");
        Assert.That(Antwortvergleich.Unterschiede(Ausnahmeliste.Kommentare, Antwort(links), Antwort(mehr), KeineNamen, KeineNamen), Is.Not.Empty, "die Anzahl zählt");
        Assert.That(Antwortvergleich.Unterschiede("GET /api/boards/{slug}/info", Antwort(links), Antwort(rechts), KeineNamen, KeineNamen), Is.Not.Empty, "die Kommentar-Id gilt nur am Weg der Kommentare");
    }

    [Test]
    public void Wenn_nur_die_Spalten_Id_abweicht_dann_gilt_die_Ausnahme_aber_nicht_bei_Name_Anzahl_oder_Aufgaben_und_nicht_an_anderen_Wegen()
    {
        const string links = """{"slug":"entwicklung","spalten":[{"id":4,"name":"Zu prüfen","anzahl":0,"karten":[]}]}""";
        const string rechts = """{"slug":"entwicklung","spalten":[{"id":8,"name":"Zu prüfen","anzahl":0,"karten":[]}]}""";
        const string anderer = """{"slug":"entwicklung","spalten":[{"id":8,"name":"Anders","anzahl":0,"karten":[]}]}""";
        const string karte = """{"slug":"entwicklung","spalten":[{"id":8,"name":"Zu prüfen","anzahl":0,"karten":[{"id":"x"}]}]}""";
        const string basisLinks = """{"rechnenAb":null,"erledigtHeisst":{"spalteId":4,"name":"Zu prüfen","gesetzt":false}}""";
        const string basisRechts = """{"rechnenAb":null,"erledigtHeisst":{"spalteId":8,"name":"Zu prüfen","gesetzt":false}}""";
        const string basisName = """{"rechnenAb":null,"erledigtHeisst":{"spalteId":8,"name":"Anders","gesetzt":false}}""";

        Assert.That(Antwortvergleich.Unterschiede(Ausnahmeliste.Board, Antwort(links), Antwort(rechts), KeineNamen, KeineNamen), Is.Empty, "Zeile 7: nur die Id der Spalte");
        Assert.That(Antwortvergleich.Unterschiede(Ausnahmeliste.Board, Antwort(links), Antwort(anderer), KeineNamen, KeineNamen), Is.Not.Empty, "der Name zählt");
        Assert.That(Antwortvergleich.Unterschiede(Ausnahmeliste.Board, Antwort(links), Antwort(karte), KeineNamen, KeineNamen), Is.Not.Empty, "die Karten zählen");
        Assert.That(Antwortvergleich.Unterschiede(Ausnahmeliste.Berichtsbasis, Antwort(basisLinks), Antwort(basisRechts), KeineNamen, KeineNamen), Is.Empty, "Zeile 7: die Spalte des Erledigt-heißt");
        Assert.That(Antwortvergleich.Unterschiede(Ausnahmeliste.Berichtsbasis, Antwort(basisLinks), Antwort(basisName), KeineNamen, KeineNamen), Is.Not.Empty, "der Name zählt");
        Assert.That(Antwortvergleich.Unterschiede("GET /api/boards/{slug}/info", Antwort(links), Antwort(rechts), KeineNamen, KeineNamen), Is.Not.Empty, "die Spalten-Id gilt nur an ihren Wegen");
        Assert.That(Antwortvergleich.Unterschiede(Ausnahmeliste.Board, Antwort(basisLinks), Antwort(basisRechts), KeineNamen, KeineNamen), Is.Not.Empty, "spalteId gilt nur am Weg der Berichtsbasis");
    }

    [Test]
    public async Task Wenn_Personal_vor_Entwicklung_schreibt_dann_weichen_nur_Kommentar_Id_und_Spalten_Id_ab_und_alles_andere_ist_gleich()
    {
        await using var mit = await Sichtbarkeitswelt.GegebenAsync(mitPersonal: true);
        await using var ohne = await Sichtbarkeitswelt.GegebenAsync(mitPersonal: false);
        var kommentare = $"/api/aufgaben/{mit.Aufgaben[$"{Marker.Entwicklung}#3"]}/kommentare";
        var kommentareOhne = $"/api/aufgaben/{ohne.Aufgaben[$"{Marker.Entwicklung}#3"]}/kommentare";
        var board = $"/api/boards/{Marker.Entwicklung}";
        var basis = $"/api/boards/{Marker.Entwicklung}/berichtsbasis";

        foreach (var (muster, pfadMit, pfadOhne) in new[] { (Ausnahmeliste.Kommentare, kommentare, kommentareOhne), (Ausnahmeliste.Board, board, board), (Ausnahmeliste.Berichtsbasis, basis, basis) })
        {
            var alsJbMit = await mit.LiesAsync(pfadMit, mit.JbSitzung);
            var alsJbOhne = await ohne.LiesAsync(pfadOhne, ohne.JbSitzung);
            Assert.That(alsJbMit.Status, Is.EqualTo(200), alsJbMit.Inhalt);
            Assert.That(alsJbMit.Inhalt, Is.Not.EqualTo(alsJbOhne.Inhalt), $"{muster}: die Id hat eine Lücke, die Ausnahme ist also gebraucht");
            Assert.That(Antwortvergleich.Unterschiede(muster, alsJbMit, alsJbOhne, mit.Guidnamen(), ohne.Guidnamen()), Is.Empty, $"{muster}: alles außer der Id ist gleich");
        }
    }

    [Test]
    public async Task Wenn_Personal_erst_nach_Entwicklung_schreibt_dann_sind_Kommentar_und_Spalte_von_Entwicklung_ohne_Ausnahme_gleich()
    {
        await using var mit = await Sichtbarkeitswelt.GegebenAsync(mitPersonal: true, personalSchreibtZuerst: false);
        await using var ohne = await Sichtbarkeitswelt.GegebenAsync(mitPersonal: false);
        var kommentare = $"/api/aufgaben/{mit.Aufgaben[$"{Marker.Entwicklung}#3"]}/kommentare";
        var kommentareOhne = $"/api/aufgaben/{ohne.Aufgaben[$"{Marker.Entwicklung}#3"]}/kommentare";

        var kommentarMit = await mit.LiesAsync(kommentare, mit.JbSitzung);
        var kommentarOhne = await ohne.LiesAsync(kommentareOhne, ohne.JbSitzung);
        const string keinWeg = "(ohne Ausnahme)";
        Assert.That(Antwortvergleich.Angleichen(keinWeg, kommentarMit.Inhalt, mit.Guidnamen()), Is.EqualTo(Antwortvergleich.Angleichen(keinWeg, kommentarOhne.Inhalt, ohne.Guidnamen())),
            "Positivkontrolle: ohne den Vorsprung von „Personal“ gibt es keine Lücke");
        var boardMit = await mit.LiesAsync($"/api/boards/{Marker.Entwicklung}", mit.JbSitzung);
        var boardOhne = await ohne.LiesAsync($"/api/boards/{Marker.Entwicklung}", ohne.JbSitzung);
        Assert.That(Antwortvergleich.Angleichen(keinWeg, boardMit.Inhalt, mit.Guidnamen()), Is.EqualTo(Antwortvergleich.Angleichen(keinWeg, boardOhne.Inhalt, ohne.Guidnamen())),
            "Positivkontrolle: dieselben Spalten-Ids");
    }

    [Test]
    public void Wenn_eine_Id_an_einem_anderen_Weg_abweicht_dann_gilt_die_Ausnahme_der_Termin_Id_dort_nicht()
    {
        const string links = """{"id":7,"titel":"x"}""";
        const string rechts = """{"id":9,"titel":"x"}""";

        Assert.That(Antwortvergleich.Unterschiede("GET /api/boards/{slug}", Antwort(links), Antwort(rechts), KeineNamen, KeineNamen), Is.Not.Empty, "X15: nicht jedes Feld id");
    }

    [Test]
    public void Wenn_nurHier_abweicht_dann_gilt_die_Ausnahme_nur_an_den_Loeschfolgen()
    {
        const string links = """{"gesamt":3,"nurHier":1}""";
        const string rechts = """{"gesamt":3,"nurHier":2}""";
        const string anderes = """{"gesamt":4,"nurHier":2}""";

        Assert.That(Antwortvergleich.Unterschiede(Ausnahmeliste.Loeschfolgen, Antwort(links), Antwort(rechts), KeineNamen, KeineNamen), Is.Empty, "Zeile 4");
        Assert.That(Antwortvergleich.Unterschiede(Ausnahmeliste.Loeschfolgen, Antwort(links), Antwort(anderes), KeineNamen, KeineNamen), Is.Not.Empty, "F13: gesamt zählt");
        Assert.That(Antwortvergleich.Unterschiede("GET /api/boards/{slug}/info", Antwort(links), Antwort(rechts), KeineNamen, KeineNamen), Is.Not.Empty, "nurHier gilt nur dort");
    }

    [Test]
    public void Wenn_der_Marker_nur_in_einem_Kopf_in_anderer_Schreibweise_oder_kodiert_steht_dann_findet_der_Scan_ihn()
    {
        Assert.That(Markerscan.Funde(Antwort("{}", "X-Titel: zqx7personal"), Marker.Suchwerte), Is.Not.Empty, "X12: Kopf");
        Assert.That(Markerscan.Funde(Antwort("""{"t":"ZQX7Personal"}"""), Marker.Suchwerte), Is.Not.Empty, "Groß/Klein");
        Assert.That(Markerscan.Funde(Antwort("""{"t":"zqx7%70ersonal"}"""), Marker.Suchwerte), Is.Not.Empty, "URL-kodiert");
        Assert.That(Markerscan.Funde(Antwort("""{"datum":"2077-07-07"}"""), Marker.Suchwerte), Is.Not.Empty, "Sentinel der Zahlen und Daten");
        Assert.That(Markerscan.Funde(Antwort("""{"t":"Entwicklung"}""", "Content-Type: application/json"), Marker.Suchwerte), Is.Empty, "ohne Marker kein Fund");
    }

    [Test]
    public async Task Wenn_Personal_zuerst_ihren_Termin_anlegt_dann_weicht_nur_die_Termin_Id_von_Entwicklung_ab_und_alles_andere_ist_byte_gleich()
    {
        await using var mit = await Sichtbarkeitswelt.GegebenAsync(mitPersonal: true);
        await using var ohne = await Sichtbarkeitswelt.GegebenAsync(mitPersonal: false);
        var pfad = $"/api/boards/{Marker.Entwicklung}/termine";
        var alsJbMit = await mit.LiesAsync(pfad, mit.JbSitzung);
        var alsJbOhne = await ohne.LiesAsync(pfad, ohne.JbSitzung);

        Assert.That(alsJbMit.Inhalt, Is.Not.EqualTo(alsJbOhne.Inhalt), "F14: die Id des ersten Termins von „Entwicklung“ hat eine Lücke");
        Assert.That(Antwortvergleich.Unterschiede(Ausnahmeliste.Termine, alsJbMit, alsJbOhne, KeineNamen, KeineNamen), Is.Empty, "alles außer der Id ist gleich");

        var folgen = $"/api/boards/{Marker.Entwicklung}/loeschfolgen";
        var folgenMit = await mit.LiesAsync(folgen, mit.AeSitzung);
        var folgenOhne = await ohne.LiesAsync(folgen, ohne.AeSitzung);
        Assert.That(folgenMit.Inhalt, Is.Not.EqualTo(folgenOhne.Inhalt), "Zeile 4: nurHier unterscheidet die Welten, die Ausnahme ist also gebraucht");
        Assert.That(Antwortvergleich.Unterschiede(Ausnahmeliste.Loeschfolgen, folgenMit, folgenOhne, KeineNamen, KeineNamen), Is.Empty);
    }
}
