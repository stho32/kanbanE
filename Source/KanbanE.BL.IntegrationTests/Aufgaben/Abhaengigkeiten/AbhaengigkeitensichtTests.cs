using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Benutzer;
using KanbanE.BL.IntegrationTests.Aufgaben.Lesen;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Abhaengigkeiten;

// B1787 (R00166 K5–K7, Angriffsmatrix I0109 Z61, Z70, Z73): die Sicht einer Aufgabe auf ihre Kanten — wer wartet, wer gebraucht wird, wer verwandt ist, und nur über Sichtbares.
[TestFixture]
public sealed class AbhaengigkeitensichtTests
{
    private static async Task<Abhaengigkeitenbild> LiesAsync(Abhaengigkeitswelt welt, AngemeldeterBenutzer leser, Guid aufgabe) =>
        Aufgabenlesewelt.Gelesen(await welt.Lese.LiestAsync(leser, aufgabe.ToString())).Abhaengigkeiten!;

    [Test]
    public async Task Wenn_der_Vorgaenger_in_die_Erledigt_Spalte_kommt_dann_wartet_die_Aufgabe_nicht_mehr_und_zurueck_wieder()
    {
        await using var welt = await Abhaengigkeitswelt.AnlegenAsync();
        var entwicklung = welt.Lese.Entwicklung;
        var a = await welt.LegeAnAsync(entwicklung, "A");
        var b = await welt.LegeAnAsync(entwicklung, "B", "In Arbeit");
        await welt.BrauchtAsync(a, b);

        var offen = (await LiesAsync(welt, welt.Lese.Welt.Mi, a)).Braucht.Single();
        await welt.VerschiebeAsync(b, entwicklung, "Erledigt");
        var erledigt = (await LiesAsync(welt, welt.Lese.Welt.Mi, a)).Braucht.Single();
        await welt.VerschiebeAsync(b, entwicklung, "In Arbeit");
        var wiederOffen = (await LiesAsync(welt, welt.Lese.Welt.Mi, a)).Braucht.Single();

        Assert.That(offen.Wartet, Is.True, "außerhalb der Erledigt-Spalte wartet die Aufgabe");
        Assert.That(offen.Aufgabe.Wert, Is.EqualTo(b));
        Assert.That(offen.Titel, Is.EqualTo("B"));
        Assert.That(erledigt.Wartet, Is.False, "in der Erledigt-Spalte wartet sie nicht mehr; die Kante bleibt");
        Assert.That(wiederOffen.Wartet, Is.True, "zurückbewegt wartet sie wieder");
    }

    [Test]
    public async Task Wenn_der_Vorgaenger_auf_mehreren_Boards_liegt_dann_ist_er_erst_erledigt_wenn_er_auf_jedem_aktiven_Board_erledigt_ist()
    {
        await using var welt = await Abhaengigkeitswelt.AnlegenAsync();
        var entwicklung = welt.Lese.Entwicklung;
        var personal = welt.Lese.Personal;
        var a = await welt.LegeAnAsync(entwicklung, "A");
        var b = await welt.LegeAnAsync(entwicklung, "B", "Erledigt");
        await welt.Lese.LegeAuchAufAsync(personal, "In Arbeit", b);
        await welt.BrauchtAsync(a, b);

        var aufPersonalOffen = (await LiesAsync(welt, welt.Lese.Welt.Mi, a)).Braucht.Single().Wartet;
        await welt.VerschiebeAsync(b, personal, "Erledigt");
        var aufBeidenErledigt = (await LiesAsync(welt, welt.Lese.Welt.Mi, a)).Braucht.Single().Wartet;
        await welt.VerschiebeAsync(b, personal, "In Arbeit");
        await welt.ArchiviereAsync(personal);
        var personalArchiviert = (await LiesAsync(welt, welt.Lese.Welt.Mi, a)).Braucht.Single().Wartet;

        Assert.That(aufPersonalOffen, Is.True, "erledigt auf „Entwicklung“, offen auf „Personal“, das mi nicht sieht: sie wartet (PO #109 (1))");
        Assert.That(aufBeidenErledigt, Is.False);
        Assert.That(personalArchiviert, Is.False, "ein archiviertes Board zählt nicht");
    }

    [Test]
    public async Task Wenn_der_Vorgaenger_auf_keinem_aktiven_Board_liegt_dann_wartet_die_Aufgabe_fuer_den_der_ihn_sehen_darf()
    {
        await using var welt = await Abhaengigkeitswelt.AnlegenAsync();
        var a = await welt.LegeAnAsync(welt.Lese.Entwicklung, "A");
        var ohnePlatz = await welt.Lese.LegeOhnePlatzAnAsync("Ohne Platz");
        await welt.BrauchtAsync(a, ohnePlatz);

        var fuerMi = (await LiesAsync(welt, welt.Lese.Welt.Mi, a)).Braucht;
        var fuerSuperadmin = (await LiesAsync(welt, welt.Lese.Welt.Superadmin, a)).Braucht;

        Assert.That(fuerMi, Is.Empty, "mi sieht die Aufgabe ohne Board nicht");
        Assert.That(fuerSuperadmin.Single().Wartet, Is.True, "ohne Platz ist ein Vorgänger nicht erledigt (PO #109 (1b))");
    }

    [Test]
    public async Task Wenn_gelesen_wird_dann_nennt_jede_Sicht_ihre_Gegenstuecke_nach_Nummer_und_gebraucht_von_wartet_solange_die_Aufgabe_offen_ist()
    {
        await using var welt = await Abhaengigkeitswelt.AnlegenAsync();
        var entwicklung = welt.Lese.Entwicklung;
        var a = await welt.LegeAnAsync(entwicklung, "A");
        var b = await welt.LegeAnAsync(entwicklung, "B");
        var c = await welt.LegeAnAsync(entwicklung, "C");
        var d = await welt.LegeAnAsync(entwicklung, "D");
        await welt.BrauchtAsync(a, d);
        await welt.BrauchtAsync(a, b);
        await welt.BrauchtAsync(c, a);
        await welt.VerwandtAsync(a, c);
        await welt.VerwandtAsync(d, a);

        var sicht = await LiesAsync(welt, welt.Lese.Welt.Mi, a);
        var sichtVonB = await LiesAsync(welt, welt.Lese.Welt.Mi, b);

        Assert.That(sicht.Braucht.Select(e => e.Titel), Is.EqualTo(new[] { "B", "D" }), "geordnet nach Nummer, nicht nach der Reihenfolge des Setzens");
        Assert.That(sicht.GebrauchtVon.Select(e => e.Titel), Is.EqualTo(new[] { "C" }));
        Assert.That(sicht.GebrauchtVon.Single().Wartet, Is.True, "C wartet auf A, solange A offen ist");
        Assert.That(sicht.Verwandt.Select(e => e.Titel), Is.EqualTo(new[] { "C", "D" }), "verwandt gilt von beiden Seiten");
        Assert.That(sicht.Verwandt.Any(e => e.Wartet), Is.False, "verwandt wartet nie");
        Assert.That(sicht.Braucht[0].Nummer!.Kreis, Is.EqualTo("entwicklung"));
        Assert.That(sicht.Braucht[0].Nummer!.Nummer, Is.EqualTo(2));
        Assert.That(sichtVonB.GebrauchtVon.Single().Titel, Is.EqualTo("A"), "die Gegenrichtung ist dieselbe Zeile");
        Assert.That(sichtVonB.Braucht, Is.Empty);
    }

    [Test]
    public async Task Wenn_ein_Gegenstueck_dem_Leser_unsichtbar_ist_dann_fehlt_es_in_allen_drei_Sichten_und_der_Superadmin_sieht_es()
    {
        await using var welt = await Abhaengigkeitswelt.AnlegenAsync();
        var entwicklung = welt.Lese.Entwicklung;
        var a = await welt.LegeAnAsync(entwicklung, "A");
        var sichtbar = await welt.LegeAnAsync(entwicklung, "Sichtbar");
        var geheim = await welt.LegeAnAsync(welt.Lese.Personal, "GEHEIM-P");
        var nachfolger = await welt.LegeAnAsync(welt.Lese.Personal, "GEHEIM-NACHFOLGER");
        var verwandt = await welt.LegeAnAsync(welt.Lese.Personal, "GEHEIM-VERWANDT");
        await welt.BrauchtAsync(a, geheim);
        await welt.BrauchtAsync(a, sichtbar);
        await welt.BrauchtAsync(nachfolger, a);
        await welt.VerwandtAsync(a, verwandt);

        var fuerMi = await LiesAsync(welt, welt.Lese.Welt.Mi, a);
        var fuerSuperadmin = await LiesAsync(welt, welt.Lese.Welt.Superadmin, a);

        Assert.That(fuerMi.Braucht.Select(e => e.Titel), Is.EqualTo(new[] { "Sichtbar" }));
        Assert.That(fuerMi.GebrauchtVon, Is.Empty);
        Assert.That(fuerMi.Verwandt, Is.Empty);
        Assert.That(fuerSuperadmin.Braucht, Has.Count.EqualTo(2), "Positivkontrolle: wer Personal sieht, sieht die Kante");
        Assert.That(fuerSuperadmin.GebrauchtVon, Has.Count.EqualTo(1));
        Assert.That(fuerSuperadmin.Verwandt, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task Wenn_das_Gegenstueck_sichtbar_aber_sein_Kreis_unsichtbar_ist_dann_fehlt_die_Nummer()
    {
        await using var welt = await Abhaengigkeitswelt.AnlegenAsync();
        var a = await welt.LegeAnAsync(welt.Lese.Entwicklung, "A");
        var aufBeiden = await welt.LegeAnAsync(welt.Lese.Personal, "Auf beiden");
        await welt.Lese.LegeAuchAufAsync(welt.Lese.Entwicklung, "Zu erledigen", aufBeiden);
        await welt.BrauchtAsync(a, aufBeiden);

        var fuerMi = (await LiesAsync(welt, welt.Lese.Welt.Mi, a)).Braucht.Single();
        var fuerSuperadmin = (await LiesAsync(welt, welt.Lese.Welt.Superadmin, a)).Braucht.Single();

        Assert.That(fuerMi.Titel, Is.EqualTo("Auf beiden"));
        Assert.That(fuerMi.Nummer, Is.Null, "der Kreis „personal“ ist für mi unsichtbar: Kreis und Zahl fehlen gemeinsam");
        Assert.That(fuerSuperadmin.Nummer!.Kreis, Is.EqualTo("personal"), "Positivkontrolle");
    }
}
