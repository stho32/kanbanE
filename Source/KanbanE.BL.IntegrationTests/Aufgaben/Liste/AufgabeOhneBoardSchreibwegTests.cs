using KanbanE.BL.Aufgaben.Kommentare;
using KanbanE.BL.IntegrationTests.Aufgaben.Kommentare;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Liste;

// I0128 B1851, Angriffsmatrix I0128 Abschnitt K (Prüfen-dann-Handeln, deterministisch über den Haken `NachDemSperren`: die Aufgabe ist gesperrt, die Sichtfrage steht noch aus):
// K1 das Board der Aufgabe wird gelöscht, K2 dem Anleger wird nach dem Löschen sein Recht entzogen (Q1 Variante B). Nie ein halber Schreibvorgang, nie ein Fehler, nie eine Meldung
// an das gelöschte Board; ein Schreiben nach dem Entzug gibt es nicht.
[TestFixture]
public class AufgabeOhneBoardSchreibwegTests
{
    [Test]
    public async Task K1_Wenn_das_Board_zwischen_Sperre_und_Sichtfrage_geloescht_wird_dann_schreibt_der_Anleger_und_der_Bearbeiter_bekommt_404()
    {
        await using var welt = await Kommentarwelt.AnlegenAsync();
        var vonMi = await LegeAufgabeDesAnlegersAnAsync(welt, "Von mi");
        var vonSa = await LegeAufgabeDesAnlegersAnAsync(welt, "Von sa", welt.Superadmin.Id);
        await welt.Lese.Welt.EntziehAsync(welt.Lese.Entwicklung, welt.Jb);
        await welt.Lese.Welt.GewaehreAsync(welt.Lese.Entwicklung, welt.Jb, 2);

        var alsAnleger = await welt.KommentiertAsync(welt.Mi, vonMi, "x", LoescheDasBoard(welt));
        Assert.That(alsAnleger, Is.TypeOf<Kommentarergebnis.KommentarAngehaengt>(), "mi ist Anleger: 200 vorher wie nachher");
        Assert.That(await welt.AnzahlAsync(), Is.EqualTo(1), "Stand und Zeile stimmen überein");
        Assert.That(welt.Meldungen(), Is.Empty, "keine Meldung an das gelöschte Board");

        await HebeDieLoeschungAufAsync(welt);
        var alsBearbeiter = await welt.KommentiertAsync(welt.Jb, vonSa, "x", LoescheDasBoard(welt));
        Assert.That(alsBearbeiter, Is.EqualTo(new Kommentarergebnis.KommentarOhneSichtbareAufgabe()), "jb ist nicht Anleger: die Aufgabe ist ohne Board verborgen");
        Assert.That(await welt.AnzahlAsync(), Is.EqualTo(1), "kein halber Schreibvorgang für jb");
        Assert.That(welt.Meldungen(), Is.Empty);
    }

    [Test]
    public async Task K2_Wenn_dem_Anleger_nach_dem_Loeschen_das_Recht_zwischen_Sperre_und_Sichtfrage_entzogen_wird_dann_schreibt_er_nicht_mehr()
    {
        await using var welt = await Kommentarwelt.AnlegenAsync();
        var aufgabe = await LegeAufgabeDesAnlegersAnAsync(welt, "Von mi");
        await welt.Lese.Welt.LoescheBoardAsync(welt.Lese.Entwicklung);
        var vorher = await welt.KommentiertAsync(welt.Mi, aufgabe, "vorher");
        Assert.That(vorher, Is.TypeOf<Kommentarergebnis.KommentarAngehaengt>(), "Positivkontrolle: mit verbliebenem Recht schreibt der Anleger");

        var haken = new Kommentarhaken(NachDemSperren: async _ => await welt.Lese.Welt.EntziehAsync(welt.Lese.Entwicklung, welt.Mi));
        var nachDemEntzug = await welt.KommentiertAsync(welt.Mi, aufgabe, "nachher", haken);

        Assert.That(nachDemEntzug, Is.EqualTo(new Kommentarergebnis.KommentarOhneSichtbareAufgabe()), "nie 200 nach dem Entzug");
        Assert.That(await welt.AnzahlAsync(), Is.EqualTo(1), "nur der Kommentar von vorher steht");
    }

    private static Kommentarhaken LoescheDasBoard(Kommentarwelt welt) =>
        new(NachDemSperren: async _ => await welt.Lese.Welt.LoescheBoardAsync(welt.Lese.Entwicklung));

    private static async Task HebeDieLoeschungAufAsync(Kommentarwelt welt) =>
        await Datenbank.FuehreAusAsync(welt.Verbindung, $"UPDATE dbo.Board SET GeloeschtAm = NULL WHERE Id = {welt.Lese.Entwicklung.Id};");

    private static async Task<Guid> LegeAufgabeDesAnlegersAnAsync(Kommentarwelt welt, string titel, int? anleger = null)
    {
        var aufgabe = await welt.Lese.LegeAnAsync(welt.Lese.Entwicklung, titel, "In Arbeit");
        await Datenbank.FuehreAusAsync(welt.Verbindung, $"UPDATE dbo.Aufgabe SET AngelegtVonBenutzerId = {anleger ?? welt.Mi.Id} WHERE Id = '{aufgabe}';");
        return aufgabe;
    }
}
