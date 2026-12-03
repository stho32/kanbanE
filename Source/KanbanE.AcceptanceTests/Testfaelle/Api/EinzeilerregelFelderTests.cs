using KanbanE.AcceptanceTests.Testsprache.Api;
using KanbanE.AcceptanceTests.Treiber;
using static KanbanE.AcceptanceTests.Testsprache.Api.Einzeilerfelder;

namespace KanbanE.AcceptanceTests.Testfaelle.Api;

// R00061 K1, K2, K4 (B0693, B0694): Bezeichnungen und Namen folgen der Einzeilerregel; Abweisung mit dem Code des Felds, nichts entsteht.
[TestFixture]
[Category("Akzeptanz")]
public sealed class EinzeilerregelFelderTests
{
    [Test]
    public async Task Wenn_der_Superadmin_Klasse_Signal_oder_Anwendung_mit_Richtungs_oder_Nullbreitenzeichen_sendet_dann_400_mit_Feldcode_und_Probe_geht()
    {
        await using var fall = await GegebenDerSuperadminAsync();
        var klassen = await fall.LesesichtAsync(KlassenApi.Pfad);
        var signale = await fall.LesesichtAsync(SignalApi.Pfad);
        var anwendungen = await fall.LesesichtAsync(Anwendungsweg);

        DannAbgewiesen(await fall.WennDerSuperadminSendetAsync("POST", KlassenApi.Pfad, """{"schluessel":"probe","bezeichnung":"a\u202eb","farbe":"amber"}"""),
            "klasse.bezeichnung-ungueltig", "Klasse anlegen");
        DannAbgewiesen(await fall.WennDerSuperadminSendetAsync("POST", SignalApi.Pfad, """{"schluessel":"probe","bezeichnung":"a\u200bb","farbe":"amber"}"""),
            "signal.bezeichnung-ungueltig", "Signal anlegen");
        DannAbgewiesen(await fall.WennDerSuperadminSendetAsync("POST", Anwendungsweg, """{"kuerzel":"probe","name":"kanban\u2066E"}"""),
            "anwendung.name-ungueltig", "Anwendung anlegen, Name");
        DannAbgewiesen(await fall.WennDerSuperadminSendetAsync("POST", Anwendungsweg, """{"kuerzel":"probe","name":"Probe","repository":"git@x:\u202ey"}"""),
            "anwendung.repository-ungueltig", "Anwendung anlegen, Repository");
        Assert.That(await fall.LesesichtAsync(KlassenApi.Pfad), Is.EqualTo(klassen));
        Assert.That(await fall.LesesichtAsync(SignalApi.Pfad), Is.EqualTo(signale));
        Assert.That(await fall.LesesichtAsync(Anwendungsweg), Is.EqualTo(anwendungen));

        DannAngenommenMitName(await fall.WennDerSuperadminSendetAsync("POST", KlassenApi.Pfad, """{"schluessel":"probe","bezeichnung":"Probe","farbe":"amber"}"""), 201, "bezeichnung");
        DannAngenommenMitName(await fall.WennDerSuperadminSendetAsync("POST", SignalApi.Pfad, """{"schluessel":"probe","bezeichnung":"Probe","farbe":"amber"}"""), 201, "bezeichnung");
        DannAngenommenMitName(await fall.WennDerSuperadminSendetAsync("POST", Anwendungsweg, """{"kuerzel":"probe","name":"Probe"}"""), 201, "name");
        klassen = await fall.LesesichtAsync(KlassenApi.Pfad);
        signale = await fall.LesesichtAsync(SignalApi.Pfad);
        anwendungen = await fall.LesesichtAsync(Anwendungsweg);

        DannAbgewiesen(await fall.WennDerSuperadminSendetAsync("PUT", KlassenApi.Pfad + "/probe", """{"bezeichnung":"a\u202eb","farbe":"blue"}"""),
            "klasse.bezeichnung-ungueltig", "Klasse ändern");
        DannAbgewiesen(await fall.WennDerSuperadminSendetAsync("PUT", SignalApi.Einzelweg("probe"), """{"bezeichnung":"a\u200bb","farbe":"blue"}"""),
            "signal.bezeichnung-ungueltig", "Signal ändern");
        DannAbgewiesen(await fall.WennDerSuperadminSendetAsync("PUT", Anwendungsweg + "/probe", """{"name":"kanban\u2066E"}"""),
            "anwendung.name-ungueltig", "Anwendung ändern, Name");
        DannAbgewiesen(await fall.WennDerSuperadminSendetAsync("PUT", Anwendungsweg + "/probe", """{"name":"Probe","repository":"git@x:\u202ey"}"""),
            "anwendung.repository-ungueltig", "Anwendung ändern, Repository");
        Assert.That(await fall.LesesichtAsync(KlassenApi.Pfad), Is.EqualTo(klassen));
        Assert.That(await fall.LesesichtAsync(SignalApi.Pfad), Is.EqualTo(signale));
        Assert.That(await fall.LesesichtAsync(Anwendungsweg), Is.EqualTo(anwendungen));
        var klasse = await fall.WennDerSuperadminSendetAsync("PUT", KlassenApi.Pfad + "/probe", """{"bezeichnung":"Probe 2","farbe":"blue"}""");
        Assert.That(klasse.Status, Is.EqualTo(200), klasse.Inhalt);
    }

    [Test]
    public async Task Wenn_der_Superadmin_Person_Benutzer_oder_Key_mit_unsichtbarem_oder_Richtungszeichen_benennt_dann_400_name_ungueltig_und_die_Zahl_bleibt()
    {
        await using var fall = await GegebenDerSuperadminAsync();
        var personen = await fall.AnzahlPersonenAsync();
        var benutzer = await fall.AnzahlBenutzerAsync();
        var keys = await fall.AnzahlKeysAsync();

        foreach (var name in new[] { "Alpha\\u200b", "\\u202eabc", "\\u200dAlpha", "Al\\u200d\\u200dpha", "Al \\u200dpha" })
        {
            DannAbgewiesen(await fall.WennDerSuperadminSendetAsync("POST", Personenweg, $$"""{"kuerzel":"al","name":"{{name}}","art":"agent"}"""),
                "name.ungueltig", $"Person {name}");
        }

        foreach (var name in new[] { "Alpha\\u200b", "\\u202eabc" })
        {
            DannAbgewiesen(await fall.WennDerSuperadminSendetAsync("POST", Benutzerweg,
                $$"""{"anmeldename":"alpha","kuerzel":"ab","name":"{{name}}","passwort":"probe-passwort-42"}"""), "name.ungueltig", $"Benutzer {name}");
            DannAbgewiesen(await fall.WennDerSuperadminSendetAsync("POST", Keysweg, $$"""{"name":"{{name}}"}"""), "name.ungueltig", $"Key {name}");
        }

        Assert.That((await fall.AnzahlPersonenAsync(), await fall.AnzahlBenutzerAsync(), await fall.AnzahlKeysAsync()), Is.EqualTo((personen, benutzer, keys)));
        var alpha = DannAngenommenMitName(await fall.WennDerSuperadminSendetAsync("POST", Personenweg, """{"kuerzel":"al","name":"Alpha","art":"agent"}"""), 201, "name");
        var persisch = DannAngenommenMitName(await fall.WennDerSuperadminSendetAsync("POST", Personenweg,
            """{"kuerzel":"mk","name":"\u0645\u06cc\u200c\u062e\u0648\u0627\u0647\u0645","art":"agent"}"""), 201, "name");
        var zerlegt = DannAngenommenMitName(await fall.WennDerSuperadminSendetAsync("POST", Personenweg, """{"kuerzel":"rn","name":"Rene\u0301","art":"agent"}"""), 201, "name");
        var key = DannAngenommenMitName(await fall.WennDerSuperadminSendetAsync("POST", Keysweg, """{"name":"Alpha"}"""), 201, "name");

        Assert.That((alpha, persisch, zerlegt, key), Is.EqualTo(("Alpha", "\u0645\u06CC\u200C\u062E\u0648\u0627\u0647\u0645", "Ren\u00E9", "Alpha")));
        Assert.That(zerlegt, Has.Length.EqualTo(4), "NFC: vier UTF-16-Einheiten");
        Assert.That(await fall.AnzahlPersonenAsync(), Is.EqualTo(personen + 3));
        Assert.That(await fall.AnzahlKeysAsync(), Is.EqualTo(keys + 1));
    }

    // Muss 1 des Security-Reviews #193: ICU wirft für U+FFFE; R00061 und PO E1 erlauben Nichtzeichen, also kein 500 und kein 400.
    [TestCase(true)]
    [TestCase(false)]
    public async Task Wenn_der_Superadmin_das_Nichtzeichen_U_FFFE_in_ein_einzeiliges_Feld_sendet_dann_201_oder_200_in_NFC_und_nie_ein_500(bool alsEscape)
    {
        await using var fall = await GegebenDerSuperadminAsync();
        var faelle = Nichtzeichenfaelle(alsEscape);
        var nichtzeichen = Nichtzeichen.ToString();
        var gelesen = new List<string>();
        var erwartet = new List<string>();
        for (var nr = 0; nr < faelle.Length; nr++)
        {
            var (gesendet, soll) = faelle[nr];
            var k = "p" + nr;
            gelesen.Add(DannAngenommenMitName(await fall.WennDerSuperadminSendetAsync("POST", Personenweg, $$"""{"kuerzel":"{{k}}","name":"{{gesendet}}","art":"agent"}"""), 201, "name"));
            gelesen.Add(DannAngenommenMitName(await fall.WennDerSuperadminSendetAsync("POST", Benutzerweg,
                $$"""{"anmeldename":"anm{{nr}}","kuerzel":"b{{nr}}","name":"{{gesendet}}","passwort":"probe-passwort-42"}"""), 201, "name"));
            gelesen.Add(DannAngenommenMitName(await fall.WennDerSuperadminSendetAsync("POST", Keysweg, $$"""{"name":"{{gesendet}}"}"""), 201, "name"));
            gelesen.Add(DannAngenommenMitName(await fall.WennDerSuperadminSendetAsync("POST", KlassenApi.Pfad, $$"""{"schluessel":"{{k}}","bezeichnung":"{{gesendet}}","farbe":"amber"}"""), 201, "bezeichnung"));
            gelesen.Add(DannAngenommenMitName(await fall.WennDerSuperadminSendetAsync("PUT", KlassenApi.Pfad + "/" + k, $$"""{"bezeichnung":"{{gesendet}}","farbe":"blue"}"""), 200, "bezeichnung"));
            gelesen.Add(DannAngenommenMitName(await fall.WennDerSuperadminSendetAsync("POST", SignalApi.Pfad, $$"""{"schluessel":"{{k}}","bezeichnung":"{{gesendet}}","farbe":"amber"}"""), 201, "bezeichnung"));
            gelesen.Add(DannAngenommenMitName(await fall.WennDerSuperadminSendetAsync("PUT", SignalApi.Einzelweg(k), $$"""{"bezeichnung":"{{gesendet}}","farbe":"blue"}"""), 200, "bezeichnung"));
            gelesen.Add(DannAngenommenMitName(await fall.WennDerSuperadminSendetAsync("POST", Anwendungsweg, $$"""{"kuerzel":"{{k}}","name":"{{gesendet}}"}"""), 201, "name"));
            gelesen.Add(DannAngenommenMitName(await fall.WennDerSuperadminSendetAsync("PUT", Anwendungsweg + "/" + k, $$"""{"name":"{{gesendet}}"}"""), 200, "name"));
            gelesen.Add(DannAngenommenMitName(await fall.WennDerSuperadminSendetAsync("POST", "/api/boards", $$"""{"titel":"{{gesendet}}"}"""), 201, "titel"));
            erwartet.AddRange(Enumerable.Repeat(soll, 10));
        }

        Assert.That(gelesen, Is.EqualTo(erwartet));
        DannAbgewiesen(await fall.WennDerSuperadminSendetAsync("POST", Personenweg, $$"""{"kuerzel":"pz","name":"{{(alsEscape ? "\\ufffe" : nichtzeichen)}}","art":"agent"}"""), "name.ungueltig", "Person nur U+FFFE");
        DannAbgewiesen(await fall.WennDerSuperadminSendetAsync("POST", KlassenApi.Pfad, $$"""{"schluessel":"pz","bezeichnung":"{{(alsEscape ? "\\ufffe" : nichtzeichen)}}","farbe":"amber"}"""),
            "klasse.bezeichnung-ungueltig", "Klasse nur U+FFFE");
        Assert.That(fall.AnzahlFehlgeschlagenerAnfragen(), Is.Zero, "kein 500 im Protokoll");
    }
}
