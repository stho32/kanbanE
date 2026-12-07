using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben;

// R00096 K1–K3 über den API-Treiber mit rohem Request-Target gegen das echte Programm (B0943); Zeilen der Angriffsmatrix I0106 im Namen.
[TestFixture]
[Category("Akzeptanz")]
public sealed class ZustaendigeUeberDieApiTests
{
    private const string Mira = "mi|Mira Imhof|false";
    private const string Entwickler = "entw|Entwickler|false";
    private const string Clara = "ck|Clara Kentner|false";

    [Test]
    public async Task K1_S1_H1_H2_H3_B6_Wenn_mi_setzt_wiederholt_ein_zweites_setzt_entfernt_und_wiederholt_dann_drei_Zeilen_und_je_Board_drei_Meldungen()
    {
        await using var fall = await AufgabeLesen.GegebenDieZustaendigenweltAsync();
        var mi = await fall.MiAsync();
        var antworten = new List<Rohantwort>();
        var beiEntwicklung = new List<Stromrahmen?>();
        var beiPersonal = new List<Stromrahmen?>();

        await fall.LiesStromAsync(mi, "entwicklung", async liesEntwicklung =>
        {
            await fall.LiesStromAsync(fall.Superadmin, "personal", async liesPersonal =>
            {
                antworten.Add(await fall.WennZustaendigeGesetztWirdAsync(mi, fall.Login, "entw"));
                antworten.Add(await fall.WennZustaendigeGesetztWirdAsync(mi, fall.Login, "entw"));
                antworten.Add(await fall.WennZustaendigeGesetztWirdAsync(mi, fall.Login, "ck"));
                antworten.Add(await fall.WennZustaendigeEntferntWirdAsync(mi, fall.Login, "entw"));
                antworten.Add(await fall.WennZustaendigeEntferntWirdAsync(mi, fall.Login, "entw"));
                for (var nummer = 0; nummer < 3; nummer++)
                {
                    beiEntwicklung.Add(await liesEntwicklung());
                    beiPersonal.Add(await liesPersonal());
                }
            });
        });

        AufgabeLesen.DannTraegtDieAufgabeDieZustaendigen(antworten[0], 2, Entwickler, Mira);
        AufgabeLesen.DannTraegtDieAufgabeDieZustaendigen(antworten[1], 2, Entwickler, Mira);
        AufgabeLesen.DannTraegtDieAufgabeDieZustaendigen(antworten[2], 3, Clara, Entwickler, Mira);
        AufgabeLesen.DannTraegtDieAufgabeDieZustaendigen(antworten[3], 4, Clara, Mira);
        AufgabeLesen.DannTraegtDieAufgabeDieZustaendigen(antworten[4], 4, Clara, Mira);
        var gelesen = await fall.WennGelesenWirdAsync(mi, fall.Login.ToString());
        Assert.That(AufgabeLesen.Text(antworten[4]), Is.EqualTo(gelesen.Inhalt), "die Antwort ist die Leseantwort aus der Sicht von mi, ohne „Personal“ (B4)");
        Assert.That(gelesen.Inhalt, Does.Not.Contain("ersonal"));
        Assert.That(await fall.ZustaendigenbestandVonAsync(fall.Login), Is.EqualTo("4|2|3|4"), "drei Änderungen = drei Zeilen aufgabe.zustaendige, 2 Zuständige; nur die Anlage kommt hinzu");
        var entw = await fall.PersonIdVonKuerzelAsync("entw");
        var ck = await fall.PersonIdVonKuerzelAsync("ck");
        var miId = await fall.BenutzerIdAsync("mi");
        var miPerson = await fall.PersonIdAsync("mi");
        Assert.That(await fall.ZustaendigenhistorieVonAsync(fall.Login), Is.EqualTo(string.Join("~",
            $$"""{"personId":{{entw}}}|<null>|{{miId}}|{{miPerson}}|mi""", $$"""{"personId":{{ck}}}|<null>|{{miId}}|{{miPerson}}|mi""",
            $$"""<null>|{"personId":{{entw}}}|{{miId}}|{{miPerson}}|mi""")), "drei Zeilen per Primärschlüssel, ohne Kürzel und Namen");
        foreach (var rahmen in beiEntwicklung.Concat(beiPersonal))
        {
            Assert.That(rahmen?.Art, Is.EqualTo("aufgabe.geaendert"));
            using var daten = JsonDocument.Parse(rahmen!.Daten);
            Assert.That(AufgabeLesen.Felder(daten.RootElement), Is.EqualTo(new[] { "art", "aufgabe", "board", "id", "zeit" }));
            Assert.That(rahmen.Daten, Does.Not.Contain("Entwickler").And.Not.Contain("Clara").And.Not.Contain("personId"), "die Meldung trägt nur Kennungen (H3)");
        }

        var zeilen = await fall.Zustaendigenzeilen(3);
        Assert.That(zeilen.Select(zeile => zeile.Roh), Has.Exactly(2).Contains($"\"personid\":{entw}").And.Exactly(2).Contains("\"richtung\":\"gesetzt\"")
            .And.Exactly(1).Contains("\"richtung\":\"entfernt\""));
        var patchMitZustaendigen = await fall.WennMitMethodeGerufenWirdAsync(HttpMethod.Patch, mi, fall.Login.ToString(), """{"zustaendige":["ck"],"version":4}""");
        AufgabeLesen.DannWurdeAbgewiesen(patchMitZustaendigen, 400, "anfrage.ungueltig");
        var patchMitIds = await fall.WennMitMethodeGerufenWirdAsync(HttpMethod.Patch, mi, fall.Login.ToString(), """{"zustaendigeIds":[1],"version":4}""");
        AufgabeLesen.DannWurdeAbgewiesen(patchMitIds, 400, "anfrage.ungueltig");
        Assert.That(await fall.ZustaendigeKuerzelVonAsync(fall.Login), Is.EqualTo("ck,mi"), "A8: kein anderer Weg schreibt Zuständige");
    }

    [Test]
    public async Task K2_R1_R2_R7_B1_B2_Wenn_mi_ungueltig_unbekannt_oder_stillgelegt_setzt_jb_ohne_Recht_aendert_oder_die_Aufgabe_fremd_ist_dann_je_der_genaue_Grund()
    {
        await using var fall = await AufgabeLesen.GegebenDieZustaendigenweltAsync();
        var mi = await fall.MiAsync();
        var jb = await fall.JbAsync();
        await fall.WennDerSuperadminStilllegtAsync("vl");
        var koerper = await fall.WennHerkunftGerufenWirdAsync("PUT", mi, AufgabeLesen.Zustaendigenweg(fall.Login, "entw"), ["Content-Type: application/json"], """{"a":1}""");
        var stillgelegt = await fall.WennZustaendigeGesetztWirdAsync(mi, fall.Login, "vl");
        var unbekannt = await fall.WennZustaendigeGesetztWirdAsync(mi, fall.Login, "xy");
        var grossgeschrieben = await fall.WennZustaendigeGesetztWirdAsync(mi, fall.Login, "MI");
        var neunZeichen = await fall.WennZustaendigeGesetztWirdAsync(mi, fall.Login, "abcdefghi");
        var vonJb = new[]
        {
            await fall.WennZustaendigeGesetztWirdAsync(jb, fall.Login, "entw"), await fall.WennZustaendigeGesetztWirdAsync(jb, fall.Login, "xy"),
            await fall.WennZustaendigeGesetztWirdAsync(jb, fall.Login, "vl"), await fall.WennZustaendigeEntferntWirdAsync(jb, fall.Login, "mi"),
            await fall.WennZustaendigeEntferntWirdAsync(jb, fall.Login, "xy")
        };
        var anGehalt = new List<Rohantwort>();
        var anUnbekannter = new List<Rohantwort>();
        foreach (var kuerzel in new[] { "entw", "xy", "vl", "MI" })
        {
            anGehalt.Add(await fall.WennZustaendigeGesetztWirdAsync(mi, fall.Gehalt, kuerzel));
            anUnbekannter.Add(await fall.WennZustaendigeGesetztWirdAsync(mi, Guid.NewGuid(), kuerzel));
            anGehalt.Add(await fall.WennZustaendigeEntferntWirdAsync(mi, fall.Gehalt, kuerzel));
            anUnbekannter.Add(await fall.WennZustaendigeEntferntWirdAsync(mi, Guid.NewGuid(), kuerzel));
        }

        AufgabeLesen.DannWurdeRohAbgewiesen(koerper, 400, "anfrage.ungueltig");
        AufgabeLesen.DannWurdeRohAbgewiesen(stillgelegt, 400, "zustaendige.stillgelegt");
        AufgabeLesen.DannWurdeRohAbgewiesen(unbekannt, 400, "zustaendige.unbekannt");
        AufgabeLesen.DannWurdeRohAbgewiesen(grossgeschrieben, 400, "zustaendige.ungueltig");
        AufgabeLesen.DannWurdeRohAbgewiesen(neunZeichen, 400, "zustaendige.ungueltig");
        foreach (var antwort in vonJb)
        {
            AufgabeLesen.DannWurdeRohAbgewiesen(antwort, 403, "recht.fehlt");
        }

        for (var nummer = 0; nummer < anGehalt.Count; nummer++)
        {
            var kuerzel = new[] { "entw", "xy", "vl", "MI" }[nummer / 2];
            if (kuerzel == "MI")
            {
                AufgabeLesen.DannWurdeRohAbgewiesen(anGehalt[nummer], 400, "zustaendige.ungueltig");
                AufgabeLesen.DannWurdeRohAbgewiesen(anUnbekannter[nummer], 400, "zustaendige.ungueltig");
                continue;
            }

            AufgabeLesen.DannWurdeRohAbgewiesen(anGehalt[nummer], 404, "aufgabe.nicht-gefunden");
            Assert.That((anGehalt[nummer].VergleichbareKopfzeilen, anGehalt[nummer].Koerper),
                Is.EqualTo((anUnbekannter[nummer].VergleichbareKopfzeilen, anUnbekannter[nummer].Koerper)), "byte-gleich für unsichtbar und unbekannt (R7)");
        }

        Assert.That(await fall.ZustaendigenbestandVonAsync(fall.Login), Is.EqualTo("1|1|0|1"), "in jedem Fall bleibt Stand 1 ohne Zeile");
        Assert.That(await fall.ZustaendigenbestandVonAsync(fall.Gehalt), Is.EqualTo("1|0|0|1"));
        AufgabeLesen.DannTraegtDieAufgabeDieZustaendigen(await fall.WennZustaendigeGesetztWirdAsync(fall.Superadmin, fall.Login, "entw"), 2, Entwickler, Mira);
        AufgabeLesen.DannTraegtDieAufgabeDieZustaendigen(await fall.WennZustaendigeGesetztWirdAsync(mi, fall.Login, "acht8888"), 3,
            "acht8888|Achtzeichen|false", Entwickler, Mira);
        AufgabeLesen.DannTraegtDieAufgabeDieZustaendigen(await fall.WennZustaendigeGesetztWirdAsync(fall.Superadmin, fall.Gehalt, "ck"), 2, Clara);
    }

    [Test]
    public async Task K3_R2_R3_S2_Wenn_vl_stillgelegt_pk_umbenannt_und_die_Aufgabe_voll_ist_dann_gelten_die_Regeln_in_beiden_Richtungen()
    {
        await using var fall = await AufgabeLesen.GegebenDieZustaendigenweltAsync();
        var mi = await fall.MiAsync();
        AufgabeLesen.DannTraegtDieAufgabeDieZustaendigen(await fall.WennZustaendigeGesetztWirdAsync(mi, fall.Zweite, "vl"), 2, "vl|Vincent Lohr|false");
        AufgabeLesen.DannTraegtDieAufgabeDieZustaendigen(await fall.WennZustaendigeGesetztWirdAsync(mi, fall.Zweite, "mi"), 3, Mira, "vl|Vincent Lohr|false");

        await fall.WennDerSuperadminStilllegtAsync("vl");

        var nachDemStilllegen = AufgabeLesen.DannIstGelesen(await fall.WennGelesenWirdAsync(mi, fall.Zweite.ToString()));
        Assert.That(AufgabeLesen.Zustaendige(nachDemStilllegen), Is.EqualTo(new[] { Mira, "vl|Vincent Lohr|true" }), "stillgelegt: true");
        Assert.That(nachDemStilllegen.GetProperty("version").GetInt32(), Is.EqualTo(3), "das Stilllegen ändert keine Aufgabe");
        AufgabeLesen.DannTraegtDieAufgabeDieZustaendigen(await fall.WennZustaendigeGesetztWirdAsync(mi, fall.Zweite, "vl"), 3, Mira, "vl|Vincent Lohr|true");
        AufgabeLesen.DannTraegtDieAufgabeDieZustaendigen(await fall.WennZustaendigeEntferntWirdAsync(mi, fall.Zweite, "vl"), 4, Mira);
        AufgabeLesen.DannWurdeRohAbgewiesen(await fall.WennZustaendigeGesetztWirdAsync(mi, fall.Zweite, "vl"), 400, "zustaendige.stillgelegt");
        AufgabeLesen.DannTraegtDieAufgabeDieZustaendigen(await fall.WennZustaendigeEntferntWirdAsync(mi, fall.Zweite, "mi"), 5);
        Assert.That(JsonDocument.Parse((await fall.WennGelesenWirdAsync(mi, fall.Zweite.ToString())).Inhalt).RootElement.GetProperty("zustaendige").GetArrayLength(), Is.Zero,
            "die letzte Zuständige ist entfernbar: zustaendige ist []");

        AufgabeLesen.DannTraegtDieAufgabeDieZustaendigen(await fall.WennZustaendigeGesetztWirdAsync(mi, fall.Login, "pk"), 2, Mira, "pk|Prüfer Karl|false");
        await fall.WennDerSuperadminDasKuerzelWechseltAsync("pk", "pa");
        AufgabeLesen.DannWurdeRohAbgewiesen(await fall.WennZustaendigeGesetztWirdAsync(mi, fall.Zweite, "pk"), 400, "zustaendige.unbekannt");
        AufgabeLesen.DannWurdeRohAbgewiesen(await fall.WennZustaendigeEntferntWirdAsync(mi, fall.Login, "pk"), 400, "zustaendige.unbekannt");
        AufgabeLesen.DannTraegtDieAufgabeDieZustaendigen(await fall.WennZustaendigeGesetztWirdAsync(mi, fall.Zweite, "pa"), 6, "pa|Prüfer Karl|false");
        Assert.That(await fall.ZustaendigeKuerzelVonAsync(fall.Login), Is.EqualTo("mi,pa"), "die Zuständigkeit bleibt an der Person, jetzt unter pa");

        await fall.GegebenWeiterePersonenAsync(2);
        await fall.GegebenDieAufgabeHatZustaendigeAsync(fall.Rechnung, 19);
        var zwanzigste = await fall.WennZustaendigeGesetztWirdAsync(mi, fall.Rechnung, "q1");
        var einundzwanzigste = await fall.WennZustaendigeGesetztWirdAsync(mi, fall.Rechnung, "q2");
        var getragene = await fall.WennZustaendigeGesetztWirdAsync(mi, fall.Rechnung, "q1");
        Assert.That(zwanzigste.Status, Is.EqualTo(200), "Kontrollpaar: bei 19 gelingt die 20.");
        AufgabeLesen.DannWurdeRohAbgewiesen(einundzwanzigste, 400, "zustaendige.zu-viele");
        Assert.That(getragene.Status, Is.EqualTo(200), "E5: schon getragen vor der Grenze");
        Assert.That(await fall.ZustaendigenbestandVonAsync(fall.Rechnung), Is.EqualTo("2|20|1|2"));
        var nachEntfernen = await fall.WennZustaendigeEntferntWirdAsync(mi, fall.Rechnung, "q1");
        Assert.That((await fall.WennZustaendigeGesetztWirdAsync(mi, fall.Rechnung, "q2")).Status, Is.EqualTo(200), "nach dem Entfernen gelingt das Setzen");
        Assert.That(nachEntfernen.Status, Is.EqualTo(200));
    }

    [Test]
    public async Task S3_S4_Wenn_zwanzig_gleichzeitig_die_20_Zustaendige_setzen_oder_zwei_dieselbe_Person_setzen_dann_genau_20_Zeilen_und_eine_Aenderung()
    {
        await using var fall = await AufgabeLesen.GegebenDieZustaendigenweltAsync();
        var mi = await fall.MiAsync();
        await fall.GegebenWeiterePersonenAsync(20);
        await fall.GegebenDieAufgabeHatZustaendigeAsync(fall.Rechnung, 19);

        var wettlauf = await Task.WhenAll(Enumerable.Range(1, 20).Select(nummer => fall.WennZustaendigeGesetztWirdAsync(mi, fall.Rechnung, $"q{nummer}")));

        Assert.That(wettlauf.Count(antwort => antwort.Status == 200), Is.EqualTo(1), "genau ein 200");
        Assert.That(wettlauf.Where(antwort => antwort.Status != 200).Select(antwort => (antwort.Status, AufgabeLesen.Text(antwort))),
            Is.All.EqualTo((400, "{\"fehler\":\"zustaendige.zu-viele\"}")), "alle anderen 400, nie 500");
        Assert.That(await fall.ZustaendigenbestandVonAsync(fall.Rechnung), Is.EqualTo("2|20|1|2"), "nie 21");

        var gleich = await Task.WhenAll(Enumerable.Range(1, 4).Select(_ => fall.WennZustaendigeGesetztWirdAsync(mi, fall.Zweite, "ck")));

        Assert.That(gleich.Select(antwort => antwort.Status), Is.All.EqualTo(200), "kein 409, kein 500");
        Assert.That(await fall.ZustaendigenbestandVonAsync(fall.Zweite), Is.EqualTo("2|1|1|2"), "Stand + 1 je tatsächlicher Änderung");
        var entfernen = await Task.WhenAll(Enumerable.Range(1, 4).Select(_ => fall.WennZustaendigeEntferntWirdAsync(mi, fall.Zweite, "ck")));
        Assert.That(entfernen.Select(antwort => antwort.Status), Is.All.EqualTo(200));
        Assert.That(await fall.ZustaendigenbestandVonAsync(fall.Zweite), Is.EqualTo("3|0|2|3"));
    }

    [Test]
    public async Task R5_B3_B4_Wenn_mi_Personen_ohne_Recht_an_der_Person_setzt_und_der_Superadmin_fremd_aendert_dann_gilt_nur_das_Recht_an_der_Aufgabe()
    {
        await using var fall = await AufgabeLesen.GegebenDieZustaendigenweltAsync();
        var mi = await fall.MiAsync();
        var jb = await fall.JbAsync();

        AufgabeLesen.DannTraegtDieAufgabeDieZustaendigen(await fall.WennZustaendigeGesetztWirdAsync(mi, fall.Login, "jb"), 2,
            "jb|Jonas Bauer|false", Mira);
        AufgabeLesen.DannTraegtDieAufgabeDieZustaendigen(await fall.WennZustaendigeGesetztWirdAsync(fall.Superadmin, fall.Gehalt, "jb"), 2, "jb|Jonas Bauer|false");
        AufgabeLesen.DannWurdeAbgewiesen(await fall.WennGelesenWirdAsync(jb, fall.Gehalt.ToString()), 404, "aufgabe.nicht-gefunden");
        var rechnung = await fall.WennZustaendigeGesetztWirdAsync(fall.Superadmin, fall.Rechnung, "entw");
        Assert.That(rechnung.Status, Is.EqualTo(200), "B4: Superadmin an einer Aufgabe auf zwei Boards");
    }
}
