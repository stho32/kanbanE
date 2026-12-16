using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben;

// B1465 und B1467 (R00143, ADR-0097; Angriffsmatrix I0035 A, C, E, G): beide Wege gegen das echte Programm, mit Sitzung und mit Key. Welt aus R00042: mi bearbeitet „Entwicklung“
// (Login reparieren, Rechnung prüfen — auch auf „Personal“), jb ist dort eingeladen, „Personal“ gehört dem Superadmin (Gehalt prüfen).
[TestFixture]
[Category("Akzeptanz")]
public sealed class AufgabenlisteUeberDieApiTests
{
    private const string Marke = "zqx7marke";

    private static readonly IReadOnlyList<string> ElementFelder =
        ["aufgabe", "boards", "faellig", "fortschritt", "herkunft", "klasse", "labels", "nummer", "signale", "titel", "zustaendige"];

    [Test]
    public async Task A1_Wenn_mi_die_Liste_mit_Sitzung_und_mit_Key_liest_dann_ist_sie_gleich_neueste_zuerst_ohne_Verborgenes_und_nicht_zwischenspeicherbar()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var key = await fall.GegebenMiHatEinenKeyAsync();

        var mitSitzung = await fall.WennDieListeGelesenWirdAsync(mi);
        var mitKey = await fall.WennDieListeGelesenWirdAsync(null, autorisierung: key);

        var liste = AufgabeLesen.DannIstGelesen(mitSitzung);
        Assert.That(mitKey.Inhalt, Is.EqualTo(mitSitzung.Inhalt), "Sitzung und Key lesen dasselbe");
        AufgabeLesen.DannIstGelesen(mitKey);
        Assert.That(AufgabeLesen.Felder(liste), Is.EqualTo(new[] { "aufgaben", "weiter" }));
        var aufgaben = liste.GetProperty("aufgaben").EnumerateArray().ToList();
        Assert.That(aufgaben.Select(element => element.GetProperty("titel").GetString()), Is.EqualTo(new[] { "Rechnung prüfen", "Login reparieren" }));
        Assert.That(aufgaben.Select(element => AufgabeLesen.Felder(element)), Is.All.EqualTo(ElementFelder), "G1: die Feldliste ist festgeschrieben, kein eingang, keine Beschreibung");
        Assert.That(liste.GetProperty("weiter").ValueKind, Is.EqualTo(JsonValueKind.Null));
        var boardsDerRechnung = aufgaben[0].GetProperty("boards").EnumerateArray().ToList();
        Assert.That(boardsDerRechnung, Has.Count.EqualTo(1), "B3: nur das sichtbare Board");
        Assert.That(AufgabeLesen.Felder(boardsDerRechnung[0]), Is.EqualTo(new[] { "slug", "spalte", "titel" }));
        Assert.That(mitSitzung.Inhalt, Does.Not.Contain("Personal").And.Not.Contain("Gehalt").And.Not.Contain("eingang"));
    }

    [Test]
    public async Task A1_Wenn_der_Superadmin_liest_dann_sieht_er_alle_drei_und_die_Rechnung_nennt_beide_Boards()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();

        var liste = AufgabeLesen.DannIstGelesen(await fall.WennDieListeGelesenWirdAsync(fall.Superadmin));

        var aufgaben = liste.GetProperty("aufgaben").EnumerateArray().ToList();
        Assert.That(aufgaben.Select(element => element.GetProperty("titel").GetString()), Is.EqualTo(new[] { "Gehalt prüfen", "Rechnung prüfen", "Login reparieren" }));
        Assert.That(aufgaben[1].GetProperty("boards").GetArrayLength(), Is.EqualTo(2));
    }

    [Test]
    public async Task F3_Wenn_limit_1_gesetzt_wird_dann_fuehrt_weiter_zur_naechsten_Seite_und_die_letzte_hat_kein_weiter()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();

        var erste = AufgabeLesen.DannIstGelesen(await fall.WennDieListeGelesenWirdAsync(mi, "?limit=1"));
        var weiter = erste.GetProperty("weiter").GetString()!;
        var zweite = AufgabeLesen.DannIstGelesen(await fall.WennDieListeGelesenWirdAsync(mi, "?limit=1&nach=" + Uri.EscapeDataString(weiter)));

        Assert.That(erste.GetProperty("aufgaben")[0].GetProperty("titel").GetString(), Is.EqualTo("Rechnung prüfen"));
        Assert.That(weiter, Does.Match("^[A-Za-z0-9_-]{1,64}$"));
        Assert.That(zweite.GetProperty("aufgaben")[0].GetProperty("titel").GetString(), Is.EqualTo("Login reparieren"));
        Assert.That(zweite.GetProperty("weiter").ValueKind, Is.EqualTo(JsonValueKind.Null));
    }

    [TestCase("?bord=entwicklung", 400, "lesen.filter-ungueltig")]
    [TestCase("?signal=due", 400, "lesen.filter-ungueltig")]
    [TestCase("?BOARD=entwicklung", 400, "lesen.filter-ungueltig")]
    [TestCase("?board[]=entwicklung", 400, "lesen.filter-ungueltig")]
    [TestCase("?board=", 400, "lesen.filter-ungueltig")]
    [TestCase("?board", 400, "lesen.filter-ungueltig")]
    [TestCase("?label=", 400, "lesen.filter-ungueltig")]
    [TestCase("?zustaendige=%20", 400, "lesen.filter-ungueltig")]
    [TestCase("?klasse=%00", 400, "lesen.filter-ungueltig")]
    [TestCase("?=x", 400, "lesen.filter-ungueltig")]
    [TestCase("?board=entwicklung&board=entwicklung", 400, "lesen.filter-ungueltig")]
    [TestCase("?bo%61rd=a&board=b", 400, "lesen.filter-ungueltig")]
    [TestCase("?spalte=1", 400, "lesen.filter-ungueltig")]
    [TestCase("?limit=0", 400, "lesen.limit-ungueltig")]
    [TestCase("?limit=201", 400, "lesen.limit-ungueltig")]
    [TestCase("?limit=01", 400, "lesen.limit-ungueltig")]
    [TestCase("?limit=", 400, "lesen.limit-ungueltig")]
    [TestCase("?limit=1&limit=1", 400, "lesen.filter-ungueltig")]
    [TestCase("?nach=!!!", 400, "lesen.cursor-ungueltig")]
    [TestCase("?nach=", 400, "lesen.cursor-ungueltig")]
    [TestCase("?board=personal&limit=0", 400, "lesen.limit-ungueltig")]
    [TestCase("?board=personal", 404, "board.nicht-gefunden")]
    [TestCase("?board=gibt-es-nicht", 404, "board.nicht-gefunden")]
    [TestCase("?board=entwicklung&spalte=999999", 404, "spalte.nicht-gefunden")]
    [TestCase("?ohneboard=nein", 400, "lesen.filter-ungueltig")]
    [TestCase("?ohneboard=", 400, "lesen.filter-ungueltig")]
    [TestCase("?ohneboard", 400, "lesen.filter-ungueltig")]
    [TestCase("?ohneboard=JA", 400, "lesen.filter-ungueltig")]
    [TestCase("?ohneboard=ja&ohneboard=ja", 400, "lesen.filter-ungueltig")]
    [TestCase("?gesamt=1", 400, "lesen.filter-ungueltig")]
    [TestCase("?gesamt=true", 400, "lesen.filter-ungueltig")]
    [TestCase("?gesamt=ja&gesamt=ja", 400, "lesen.filter-ungueltig")]
    [TestCase("?ohneboard=ja&board=entwicklung", 400, "lesen.filter-ungueltig")]
    [TestCase("?ohneboard=ja&board=gibt-es-nicht", 400, "lesen.filter-ungueltig")]
    [TestCase("?ohneboard=ja&spalte=1", 400, "lesen.filter-ungueltig")]
    [TestCase("?ohneboard=ja&board=entwicklung&spalte=1", 400, "lesen.filter-ungueltig")]
    [TestCase("?gesamt=ja&nach=!!!", 400, "lesen.filter-ungueltig")]
    [TestCase("?gesamt=ja&nach=", 400, "lesen.filter-ungueltig")]
    [TestCase("?klasse=gibt-es-nicht", 400, "lesen.filter-ungueltig")]
    [TestCase("?zustaendige=nie", 400, "lesen.filter-ungueltig")]
    public async Task A6_E_Wenn_die_Abfrage_falsch_ist_dann_antwortet_die_Liste_mit_dem_Code_der_Matrix(string abfrage, int status, string fehler)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();

        var antwort = await fall.WennDieListeGelesenWirdAsync(mi, abfrage);

        Assert.That(antwort.Status, Is.EqualTo(status), antwort.Inhalt);
        Assert.That(antwort.Inhalt, Is.EqualTo($"{{\"fehler\":\"{fehler}\"}}"), "G5: nur der Code, kein eingesandter Wert");
    }

    [TestCase("")]
    [TestCase("?")]
    [TestCase("?&")]
    [TestCase("?%62oard=entwicklung")]
    [TestCase("?board=entwicklung&limit=200")]
    public async Task E2_E3_Wenn_die_Abfrage_leer_oder_ein_kodierter_Name_ist_dann_ist_sie_gueltig(string abfrage)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();

        var antwort = await fall.WennDieListeGelesenWirdAsync(await fall.MiAsync(), abfrage);

        AufgabeLesen.DannIstGelesen(antwort);
        Assert.That(antwort.Inhalt, Does.Contain("Login reparieren"));
    }

    [Test]
    public async Task D1_Wenn_ein_Board_verborgen_oder_unbekannt_ist_dann_sind_die_Antworten_byte_gleich()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var jb = await fall.JbAsync();

        var verborgen = await fall.WennDieListeGelesenWirdAsync(jb, "?board=personal");
        var unbekannt = await fall.WennDieListeGelesenWirdAsync(jb, "?board=gibt-es-nicht");

        Assert.That((verborgen.Status, verborgen.Inhalt), Is.EqualTo((unbekannt.Status, unbekannt.Inhalt)));
        Assert.That(verborgen.Kopfzeilen.Where(zeile => !zeile.StartsWith("date", StringComparison.OrdinalIgnoreCase)), Is.EquivalentTo(unbekannt.Kopfzeilen.Where(zeile => !zeile.StartsWith("date", StringComparison.OrdinalIgnoreCase))));
    }

    [Test]
    public async Task A2_A3_Wenn_der_Ausweis_fehlt_oder_die_Methode_nicht_passt_dann_lehnt_der_Weg_ab()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();

        var ohne = await fall.WennDieListeGelesenWirdAsync(null);
        var falscherKey = await fall.WennDieListeGelesenWirdAsync(null, autorisierung: "Bearer nicht-vorhanden");
        var delete = await fall.WennMitMethodeGerufenWirdAsync(HttpMethod.Delete, await fall.MiAsync(), "");

        Assert.That(ohne.Status, Is.EqualTo(401));
        Assert.That(falscherKey.Status, Is.EqualTo(401));
        Assert.That(delete.Status, Is.Not.EqualTo(200));
    }

    // C1, C6: die Antwort über Kreis und Nummer ist Byte für Byte die der GUID; alle Fälle ohne Sicht sind eine Antwort.
    [Test]
    public async Task C6_Wenn_Kreis_und_Nummer_eine_sichtbare_Aufgabe_nennen_dann_gleicht_die_Antwort_der_ueber_die_Guid_mit_Sitzung_und_Key()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var key = await fall.GegebenMiHatEinenKeyAsync();

        var ueberGuid = await fall.WennGelesenWirdAsync(mi, fall.Login.ToString());
        var ueberNummer = await fall.WennGelesenWirdAsync(mi, "entwicklung/1");
        var ueberKey = await fall.WennGelesenWirdAsync(null, "entwicklung/1", key);
        var ueberKreisadresse = await fall.WennGelesenWirdAsync(mi, "entwicklung%231");

        AufgabeLesen.DannIstGelesen(ueberNummer);
        Assert.That(ueberNummer.Inhalt, Is.EqualTo(ueberGuid.Inhalt));
        Assert.That(ueberKey.Inhalt, Is.EqualTo(ueberGuid.Inhalt));
        Assert.That(ueberKreisadresse.Inhalt, Is.EqualTo(ueberGuid.Inhalt));
    }

    [TestCase("gibt-es-nicht/1")]
    [TestCase("personal/1")]
    [TestCase("entwicklung/999999")]
    [TestCase("entwicklung/9223372036854775807")]
    [TestCase("NUM/7")]
    [TestCase("num/1")]
    public async Task C1_Wenn_die_Aufgabe_unbekannt_oder_nicht_sichtbar_ist_dann_ist_die_Antwort_404_aufgabe_nicht_gefunden_byte_gleich(string adresse)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var referenz = await fall.WennGelesenWirdAsync(mi, Guid.NewGuid().ToString());

        var antwort = await fall.WennGelesenWirdAsync(mi, adresse);

        Assert.That((antwort.Status, antwort.Inhalt), Is.EqualTo((404, AufgabeLesen.NichtGefunden)));
        Assert.That((antwort.Status, antwort.Inhalt), Is.EqualTo((referenz.Status, referenz.Inhalt)));
        Assert.That(antwort.Kopfzeilen.Where(zeile => !zeile.StartsWith("date", StringComparison.OrdinalIgnoreCase)), Is.EquivalentTo(referenz.Kopfzeilen.Where(zeile => !zeile.StartsWith("date", StringComparison.OrdinalIgnoreCase))));
    }

    [TestCase("Entwicklung/1")]
    [TestCase("ENTWICKLUNG/1")]
    [TestCase("entwicklung/0")]
    [TestCase("entwicklung/01")]
    [TestCase("entwicklung/007")]
    [TestCase("entwicklung/+1")]
    [TestCase("entwicklung/-1")]
    [TestCase("entwicklung/1.0")]
    [TestCase("entwicklung/1e3")]
    [TestCase("entwicklung/0x1")]
    [TestCase("entwicklung/%EF%BC%91")]
    [TestCase("entwicklung/%D9%A1")]
    [TestCase("entwicklung/%201")]
    [TestCase("entwicklung/9223372036854775808")]
    [TestCase("a_b/1")]
    [TestCase("%C3%A4/1")]
    public async Task C2_C3_Wenn_Kreis_oder_Nummer_falsch_geformt_sind_dann_ist_die_Antwort_400_aufgabe_ungueltig(string adresse)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();

        var antwort = await fall.WennGelesenWirdAsync(await fall.MiAsync(), adresse);

        Assert.That((antwort.Status, antwort.Inhalt), Is.EqualTo((400, AufgabeLesen.Ungueltig)), adresse);
    }

    [Test]
    public async Task C3_Wenn_die_Nummer_300_oder_5000_Ziffern_hat_dann_ist_die_Antwort_400()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();

        Assert.That((await fall.WennGelesenWirdAsync(mi, "entwicklung/" + new string('7', 300))).Status, Is.EqualTo(400));
        Assert.That((await fall.WennGelesenWirdAsync(mi, "entwicklung/" + new string('7', 5000))).Status, Is.EqualTo(400));
    }

    [Test]
    public async Task C5_Wenn_ein_Unterweg_einer_Aufgabe_gerufen_wird_dann_bleibt_sein_Verhalten_und_der_neue_Weg_verschattet_ihn_nicht()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();

        var kommentare = await fall.WennGelesenWirdAsync(mi, fall.Login + "/kommentare");
        var guidAlsKreis = await fall.WennGelesenWirdAsync(mi, fall.Login + "/5");

        Assert.That(kommentare.Status, Is.EqualTo(200), kommentare.Inhalt);
        Assert.That((guidAlsKreis.Status, guidAlsKreis.Inhalt), Is.EqualTo((404, AufgabeLesen.NichtGefunden)), "ein Guid-Text ist ein gültiger Slug, aber kein Kreis");
    }

    // B1850 (R00172, ADR-0123 Entscheidung 4): `gesamt=ja` nennt die Zahl auf der ersten Seite, sonst fehlt das Feld; Sitzung und Key lesen dasselbe.
    [Test]
    public async Task K1_Wenn_gesamt_ja_gesetzt_wird_dann_nennt_die_erste_Seite_die_Zahl_mit_Sitzung_und_Key_und_sonst_fehlt_das_Feld()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var key = await fall.GegebenMiHatEinenKeyAsync();
        await fall.GegebenHatEineAufgabeOhneBoardAngelegtAsync(mi, "Ohne Board 1");

        var ohne = AufgabeLesen.DannIstGelesen(await fall.WennDieListeGelesenWirdAsync(mi));
        var mitSitzung = await fall.WennDieListeGelesenWirdAsync(mi, "?gesamt=ja");
        var mitKey = await fall.WennDieListeGelesenWirdAsync(null, "?gesamt=ja", autorisierung: key);
        var erste = AufgabeLesen.DannIstGelesen(await fall.WennDieListeGelesenWirdAsync(mi, "?gesamt=ja&limit=1"));
        var zweite = AufgabeLesen.DannIstGelesen(await fall.WennDieListeGelesenWirdAsync(mi, "?limit=1&nach=" + Uri.EscapeDataString(erste.GetProperty("weiter").GetString()!)));

        var liste = AufgabeLesen.DannIstGelesen(mitSitzung);
        Assert.That(AufgabeLesen.Felder(ohne), Is.EqualTo(new[] { "aufgaben", "weiter" }), "ohne gesamt=ja fehlt das Feld ganz");
        Assert.That(AufgabeLesen.Felder(liste), Is.EqualTo(new[] { "aufgaben", "gesamt", "weiter" }));
        Assert.That(liste.GetProperty("gesamt").GetInt32(), Is.EqualTo(3), "Rechnung, Login und die eigene Aufgabe ohne Board");
        Assert.That(mitKey.Inhalt, Is.EqualTo(mitSitzung.Inhalt), "Sitzung und Key lesen dasselbe");
        Assert.That(erste.GetProperty("aufgaben").GetArrayLength(), Is.EqualTo(1));
        Assert.That(erste.GetProperty("gesamt").GetInt32(), Is.EqualTo(3), "die Zahl hängt nicht vom limit ab");
        Assert.That(erste.GetProperty("weiter").ValueKind, Is.EqualTo(JsonValueKind.String));
        Assert.That(AufgabeLesen.Felder(zweite), Is.EqualTo(new[] { "aufgaben", "weiter" }), "die Folgeseite trägt keine Zahl");
    }

    // B1846, B1850 (Angriffsmatrix I0128 B, E, G): die eigene Aufgabe ohne Board steht in der Liste, mit `ohneboard=ja` allein; Dritte sehen sie nicht, auch nicht der Zuständige;
    // der Superadmin sieht jede.
    [Test]
    public async Task E4_Wenn_mi_eine_Aufgabe_ohne_Board_angelegt_hat_dann_sehen_sie_mi_und_der_Superadmin_aber_nicht_jb_auch_nicht_als_Zustaendiger()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var jb = await fall.JbAsync();
        await fall.GegebenHatEineAufgabeOhneBoardAngelegtAsync(mi, "Ohne Board 1", "jb");

        var miAlle = AufgabeLesen.DannIstGelesen(await fall.WennDieListeGelesenWirdAsync(mi));
        var miNur = AufgabeLesen.DannIstGelesen(await fall.WennDieListeGelesenWirdAsync(mi, "?ohneboard=ja&gesamt=ja"));
        var jbNur = AufgabeLesen.DannIstGelesen(await fall.WennDieListeGelesenWirdAsync(jb, "?ohneboard=ja&gesamt=ja"));
        var jbAlle = AufgabeLesen.DannIstGelesen(await fall.WennDieListeGelesenWirdAsync(jb, "?gesamt=ja"));
        var saNur = AufgabeLesen.DannIstGelesen(await fall.WennDieListeGelesenWirdAsync(fall.Superadmin, "?ohneboard=ja&gesamt=ja"));

        Assert.That(miAlle.GetProperty("aufgaben").EnumerateArray().Select(element => element.GetProperty("titel").GetString()),
            Is.EqualTo(new[] { "Ohne Board 1", "Rechnung prüfen", "Login reparieren" }), "neueste zuerst, die Aufgabe ohne Board zuletzt angelegt");
        Assert.That(miAlle.GetProperty("aufgaben")[0].GetProperty("boards").GetArrayLength(), Is.Zero);
        Assert.That(miNur.GetProperty("aufgaben").GetArrayLength(), Is.EqualTo(1));
        Assert.That(miNur.GetProperty("gesamt").GetInt32(), Is.EqualTo(1));
        Assert.That(jbNur.GetProperty("aufgaben").GetArrayLength(), Is.Zero);
        Assert.That(jbNur.GetProperty("gesamt").GetInt32(), Is.Zero);
        Assert.That(jbAlle.GetProperty("aufgaben").EnumerateArray().Select(element => element.GetProperty("titel").GetString()), Does.Not.Contain("Ohne Board 1"));
        Assert.That(saNur.GetProperty("gesamt").GetInt32(), Is.EqualTo(1));
    }

    // B1851 (Differenztest, Matrix G5): die Aufgabe ohne Board von mi ändert für jb weder Seite noch weiter noch Zahl — Byte für Byte, mit Sitzung.
    [Test]
    public async Task D1_Wenn_mi_eine_Aufgabe_ohne_Board_anlegt_dann_ist_die_Antwort_fuer_jb_byte_gleich()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var jb = await fall.JbAsync();
        string[] abfragen = ["", "?gesamt=ja", "?limit=1", "?limit=1&gesamt=ja", "?ohneboard=ja", "?ohneboard=ja&gesamt=ja", "?zustaendige=mi&gesamt=ja"];
        var vorher = new List<string>();
        foreach (var abfrage in abfragen)
        {
            vorher.Add((await fall.WennDieListeGelesenWirdAsync(jb, abfrage)).Inhalt);
        }

        await fall.GegebenHatEineAufgabeOhneBoardAngelegtAsync(mi, "Ohne Board 1", "jb");
        var nachher = new List<string>();
        foreach (var abfrage in abfragen)
        {
            nachher.Add((await fall.WennDieListeGelesenWirdAsync(jb, abfrage)).Inhalt);
        }

        Assert.That(nachher, Is.EqualTo(vorher));
        Assert.That(nachher.All(inhalt => !inhalt.Contains("Ohne Board 1", StringComparison.Ordinal)), Is.True);
    }

    // B1850 (Matrix J4): das Protokoll der Liste nennt von `ohneboard` und `gesamt` nur die Namen, nie einen Wert.
    [Test]
    public async Task J4_Wenn_ohneboard_und_gesamt_gesetzt_sind_dann_nennt_das_Protokoll_nur_die_Namen()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync(logStufe: "Debug");
        var mi = await fall.MiAsync();

        var antwort = await fall.WennDieListeGelesenWirdAsync(mi, "?ohneboard=ja&gesamt=ja&limit=4");

        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        var frist = DateTime.UtcNow.AddSeconds(15);
        var protokoll = fall.GanzesProtokoll();
        while (!protokoll.Any(zeile => zeile.Contains("aufgaben.liste", StringComparison.Ordinal) && zeile.Contains("limit=4", StringComparison.Ordinal)) && DateTime.UtcNow < frist)
        {
            await Task.Delay(200);
            protokoll = fall.GanzesProtokoll();
        }

        var zeilen = protokoll.Where(zeile => zeile.Contains("aufgaben.liste", StringComparison.Ordinal) && zeile.Contains("limit=4", StringComparison.Ordinal)).ToList();
        Assert.That(zeilen, Is.Not.Empty, "Positivkontrolle: die Zeile der Liste ist da");
        Assert.That(zeilen.Any(zeile => zeile.Contains("ohneboard", StringComparison.Ordinal) && zeile.Contains("gesamt", StringComparison.Ordinal)), Is.True, "die Filternamen stehen da");
        Assert.That(zeilen, Is.All.Matches<string>(zeile => !zeile.Contains("ohneboard=", StringComparison.Ordinal) && !zeile.Contains("gesamt=", StringComparison.Ordinal)
            && !zeile.Contains("=ja", StringComparison.Ordinal)), "nur die Namen, kein Wert");
    }

    // G3: kein Wert des Aufrufers im Protokoll — nicht in der Liste, nicht im Kreis oder in der Nummer des Direktwegs.
    [Test]
    public async Task G3_G4_Wenn_Marken_in_Filtern_Cursor_Kreis_und_Nummer_stehen_dann_steht_keine_im_Protokoll_aber_die_Liste_nennt_die_Filternamen()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync(logStufe: "Debug");
        var mi = await fall.MiAsync();

        foreach (var abfrage in new[] { $"?ohneboard={Marke}", $"?gesamt={Marke}", $"?ohneboard=ja&board={Marke}", $"?gesamt=ja&nach={Marke}", $"?board={Marke}", $"?label={Marke}", $"?zustaendige={Marke}", $"?klasse={Marke}", $"?signal={Marke}", $"?nach={Marke}", $"?spalte={Marke}&board=entwicklung", $"?{Marke}=1" })
        {
            await fall.WennDieListeGelesenWirdAsync(mi, abfrage);
        }

        var mitLabel = await fall.WennDieListeGelesenWirdAsync(mi, "?label=ui&limit=3");
        Assert.That(mitLabel.Status, Is.EqualTo(200), mitLabel.Inhalt);
        foreach (var adresse in new[] { $"{Marke}/1", $"entwicklung/{Marke}", $"{Marke}/{Marke}", $"{Marke.ToUpperInvariant()}/1" })
        {
            await fall.WennGelesenWirdAsync(mi, adresse);
        }

        // Die Konsole wird nebenläufig gelesen: erst warten, bis die Zeile der Liste mit limit=3 da ist, dann die ganze Ausgabe prüfen.
        var frist = DateTime.UtcNow.AddSeconds(15);
        var protokoll = fall.GanzesProtokoll();
        while (!protokoll.Any(zeile => zeile.Contains("aufgaben.liste", StringComparison.Ordinal) && zeile.Contains("limit=3", StringComparison.Ordinal)) && DateTime.UtcNow < frist)
        {
            await Task.Delay(200);
            protokoll = fall.GanzesProtokoll();
        }

        Assert.That(protokoll.Where(zeile => zeile.Contains(Marke, StringComparison.OrdinalIgnoreCase)), Is.Empty, "keine Marke im Protokoll");
        Assert.That(protokoll.Any(zeile => zeile.Contains("aufgaben.liste", StringComparison.Ordinal) && zeile.Contains("filter=\\\"label\\\"", StringComparison.Ordinal)
            && zeile.Contains("limit=3", StringComparison.Ordinal)), Is.True, "Positivkontrolle: die Liste schreibt ihre Zeile mit den Filternamen");
    }
}
