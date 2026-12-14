using KanbanE.AcceptanceTests.Testsprache.Eingeladener;
using KanbanE.AcceptanceTests.Testsprache.Superadmin;

namespace KanbanE.AcceptanceTests.Testfaelle.Superadmin;

// I0093 (R00137 US-2, US-3; Angriffsmatrix I0093 S1, S2, S2.4): Allquantor über die Schreibwege der Beschreibung, Testebene API gegen das echte Programm.
// `sa` ist der Superadmin ohne BoardRecht-Zeile, mi die Administratorin als Positivkontrolle im selben Lauf.
[TestFixture]
[Category("Akzeptanz")]
public class SchreibwegeDesSuperadminTests
{
    [Test]
    public async Task Wenn_sa_ohne_Rechtezeile_jeden_Board_und_Aufgabenweg_mit_Sitzung_ruft_dann_bekommt_er_dieselbe_Antwort_wie_mi_und_jedes_Ereignis_nennt_ihn()
    {
        await using var welt = await Eingeladenenwelt.GegebenAsync();
        var sa = await new Superadminzugang(welt).BereiteAsync();
        var abtastung = new Schreibwegeabtastung(sa);

        var ergebnis = await abtastung.VergleicheAsync(await abtastung.SuperadminMitSitzungAsync(), alsKey: false);

        TestContext.Out.WriteLine($"Schreibwege als sa mit Sitzung: {ergebnis.Wege}, Ereignisse von sa: {ergebnis.Ereignisse}.");
        Assert.That(ergebnis.Abweichungen, Is.Empty, string.Join('\n', ergebnis.Abweichungen.Select(abweichung => $"{abweichung.Weg}: {abweichung.Text}")));
        Assert.That(ergebnis.Ereignisse, Is.GreaterThanOrEqualTo(20), "Positivkontrolle: die gelungenen Änderungen des Superadmin stehen als Ereignisse mit ihm als Handelndem in der Historie");
        var nachtrag = await abtastung.PruefeNachtragAsync(await abtastung.SuperadminMitSitzungAsync());
        Assert.That(nachtrag, Is.Empty, string.Join('\n', nachtrag.Select(abweichung => $"{abweichung.Weg}: {abweichung.Text}")));
        await sa.PruefeOhneRechtezeileAsync();
    }

    [Test]
    public async Task Wenn_sa_mit_seinem_Key_die_Board_und_Aufgabenwege_ruft_dann_gleicht_er_an_den_Key_Wegen_mi_und_bekommt_an_den_Sitzungswegen_403()
    {
        await using var welt = await Eingeladenenwelt.GegebenAsync();
        var sa = await new Superadminzugang(welt).BereiteAsync();
        var abtastung = new Schreibwegeabtastung(sa);

        var ergebnis = await abtastung.VergleicheAsync(await abtastung.SuperadminMitKeyAsync(), alsKey: true);

        TestContext.Out.WriteLine($"Schreibwege als sa mit Key: {ergebnis.Wege}, Ereignisse von sa: {ergebnis.Ereignisse}.");
        Assert.That(ergebnis.Abweichungen, Is.Empty, string.Join('\n', ergebnis.Abweichungen.Select(abweichung => $"{abweichung.Weg}: {abweichung.Text}")));
        Assert.That(ergebnis.Ereignisse, Is.GreaterThanOrEqualTo(8), "Positivkontrolle: die Key-Wege schreiben Ereignisse mit sa als Handelndem");
    }

    [Test]
    public async Task Wenn_sa_mit_seinem_Key_einen_Instanzweg_ruft_dann_bekommt_er_403_und_die_Instanz_bleibt_unveraendert()
    {
        await using var welt = await Eingeladenenwelt.GegebenAsync();
        var sa = await new Superadminzugang(welt).BereiteAsync();

        var ergebnis = await new Schreibwegeabtastung(sa).PruefeInstanzwegeMitKeyAsync();

        TestContext.Out.WriteLine($"Instanzwege als sa mit Key: {ergebnis.Wege}.");
        Assert.That(ergebnis.Abweichungen, Is.Empty, string.Join('\n', ergebnis.Abweichungen.Select(abweichung => $"{abweichung.Weg}: {abweichung.Text}")));
    }

    [Test]
    public async Task Wenn_sa_mit_seinem_Key_Rechte_vergeben_oder_Keys_anlegen_will_dann_bekommt_er_403_Sitzung_erforderlich_und_nichts_aendert_sich()
    {
        await using var welt = await Eingeladenenwelt.GegebenAsync();
        var sa = await new Superadminzugang(welt).BereiteAsync();

        var abweichungen = await new Schreibwegeabtastung(sa).PruefeRechteUndKeysMitKeyAsync();

        Assert.That(abweichungen, Is.Empty, string.Join('\n', abweichungen.Select(abweichung => $"{abweichung.Weg}: {abweichung.Text}")));
    }

    // Kontrolle K4: derselbe Vergleich mit jb (nur eingeladen) findet an jedem Weg eine Abweichung — er misst also Unterschiede, und ein grüner Lauf für sa heißt etwas.
    [Test]
    public async Task Wenn_derselbe_Vergleich_mit_jb_statt_sa_laeuft_dann_findet_er_an_jedem_Board_und_Aufgabenweg_eine_Abweichung()
    {
        await using var welt = await Eingeladenenwelt.GegebenAsync();
        var sa = await new Superadminzugang(welt).BereiteAsync();
        var abtastung = new Schreibwegeabtastung(sa);

        var ergebnis = await abtastung.VergleicheAsync(await abtastung.EingeladenerMitSitzungAsync(), alsKey: false);

        var wegeMitAbweichung = ergebnis.Abweichungen.Select(abweichung => abweichung.Weg).Distinct().Count();
        Assert.That(wegeMitAbweichung, Is.EqualTo(ergebnis.Wege), "jeder Weg bekommt für jb eine andere Antwort als für mi");
    }

    // B1395 (Angriffsmatrix S2.4, Muss): Der Key des Superadmin bleibt von der Instanz fern, weil kein Instanzweg Keys annimmt — die Instanzrechte fragen nur das Merkmal.
    [Test]
    public async Task Wenn_die_Wege_der_Beschreibung_gelesen_werden_dann_nimmt_kein_Schreibweg_mit_Wirkung_instanz_einen_Key_an()
    {
        await using var welt = await Eingeladenenwelt.GegebenAsync();

        var wege = (await EingeladenerSchreibtNie.LiesSchreibwegeAsync(welt)).Where(weg => weg.Wirkung == "instanz").ToList();

        Assert.That(wege, Has.Count.GreaterThanOrEqualTo(25), "Untergrenze: die Probe läuft nie über eine leere Menge");
        var mitKey = wege.Where(weg => weg.Zugangsgrenze == "auch-key").Select(weg => weg.Name).ToList();
        Assert.That(mitKey, Is.Empty, "Diese Instanzwege nehmen Keys an; `Instanzrecht` prüft nur das Merkmal Superadmin, nicht den Zugang: " + string.Join(", ", mitKey));
    }
}
