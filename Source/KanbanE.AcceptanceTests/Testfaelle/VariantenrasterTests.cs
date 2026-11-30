using KanbanE.AcceptanceTests.Testfaelle.Aufgaben;
using KanbanE.AcceptanceTests.Testfaelle.Benutzer;
using KanbanE.AcceptanceTests.Testfaelle.Boards;
using KanbanE.AcceptanceTests.Treiber;
using Sichtbar = KanbanE.AcceptanceTests.Testfaelle.Benutzer.EigenesPasswortImBehaelterBrowserTests.Sichtbar;

namespace KanbanE.AcceptanceTests.Testfaelle;

[TestFixture]
public sealed class VariantenrasterTests
{
    [Test]
    public void Wenn_die_Browserklassen_ihre_Faelle_erzeugen_dann_stimmt_die_Anzahl_der_Rasterfaelle()
    {
        Assert.That(EigenesPasswortImBehaelterBrowserTests.Faelle().Count(), Is.EqualTo(56), "Passwort");
        Assert.That(BoardWechselnImBrowserTests.SuchausgaengeUndSchliesswege.Count(), Is.EqualTo(37), "Boardwechsel");
        Assert.That(AufgabeAnlegenImBrowserTests.AusgangMalSchliessversuchMalRolle().Count(), Is.EqualTo(27), "Aufgabe");
    }

    [Test]
    public void Wenn_das_Passwortraster_entsteht_dann_deckt_es_beide_Behaelter_und_alle_Klassen_Wege_und_Rollen()
    {
        RasterPruefen(EigenesPasswortImBehaelterBrowserTests.Faelle,
            fall => ((Sichtbar)fall.Arguments[0]!, (Behaelter)fall.Arguments[1]!,
                (Behaelterweg)fall.Arguments[2]!, (Passwortausgang)fall.Arguments[3]!),
            Enum.GetValues<Behaelter>(), Enum.GetValues<Sichtbar>(),
            (Passwortausgang.Netzabbruch, Passwortausgang.Serverfehler));
    }

    [Test]
    public void Wenn_das_Boardwechselraster_entsteht_dann_deckt_es_alle_Klassen_Wege_und_Rollen()
    {
        RasterPruefen(() => BoardWechselnImBrowserTests.SuchausgaengeUndSchliesswege,
            fall => ((Suchrolle)fall.Arguments[2]!, "", (Suchschliessweg)fall.Arguments[1]!, (Suchausgang)fall.Arguments[0]!),
            [""], Enum.GetValues<Suchrolle>(), (Suchausgang.Serverfehler, Suchausgang.Netzabbruch));
    }

    [Test]
    public void Wenn_das_Aufgabenraster_entsteht_dann_deckt_es_alle_Klassen_Wege_und_Rollen()
    {
        RasterPruefen(AufgabeAnlegenImBrowserTests.AusgangMalSchliessversuchMalRolle,
            fall => ((bool)fall.Arguments[2]!, "", (Schliessversuch)fall.Arguments[1]!, (Aufgabenausgang)fall.Arguments[0]!),
            [""], new[] { false, true },
            (Aufgabenausgang.ZustaendigeUnbekannt, Aufgabenausgang.ZustaendigeUngueltig),
            (Aufgabenausgang.Netzabbruch, Aufgabenausgang.Fristablauf));
    }

    private static void RasterPruefen<TRolle, TBehaelter, TWeg, TAusgang>(
        Func<IEnumerable<TestCaseData>> erzeuge,
        Func<TestCaseData, (TRolle Rolle, TBehaelter Behaelter, TWeg Weg, TAusgang Ausgang)> achsen,
        TBehaelter[] behaelter, TRolle[] rollen, params (TAusgang Vertreter, TAusgang Mitglied)[] zusammengelegt)
        where TWeg : struct, Enum where TAusgang : struct, Enum
    {
        var daten = erzeuge().ToArray();
        var namen = daten.Select(fall => fall.TestName).ToArray();
        Assert.That(namen, Is.EqualTo(erzeuge().Select(fall => fall.TestName)), "stabile Reihenfolge");
        Assert.That(namen, Is.Unique);

        var faelle = daten.Select(achsen).ToArray();
        var wege = Enum.GetValues<TWeg>();
        var mitglieder = zusammengelegt.Select(klasse => klasse.Mitglied).ToArray();
        var vertreter = Enum.GetValues<TAusgang>().Except(mitglieder).ToArray();

        var vertreterfaelle = from ort in behaelter
                             from weg in wege
                             from ausgang in vertreter
                             select (rollen[0], ort, weg, ausgang);
        Assert.That(faelle.Where(fall => Equals(fall.Rolle, rollen[0]) && !mitglieder.Contains(fall.Ausgang)),
            Is.EquivalentTo(vertreterfaelle));
        Assert.That(faelle.Where(fall => mitglieder.Contains(fall.Ausgang)).Select(fall => fall.Ausgang),
            Is.EquivalentTo(mitglieder));

        foreach (var rolle in rollen)
        {
            var rollenfaelle = faelle.Where(fall => Equals(fall.Rolle, rolle)).ToArray();
            Assert.That(rollenfaelle.Select(fall => fall.Behaelter).Distinct(), Is.EquivalentTo(behaelter));
            Assert.That(rollenfaelle.Select(fall => fall.Weg).Distinct(), Is.EquivalentTo(wege));
            Assert.That(rollenfaelle.Select(fall => fall.Ausgang).Intersect(vertreter), Is.EquivalentTo(vertreter));
        }

        for (var index = 0; index < faelle.Length; index++)
        {
            var fall = faelle[index];
            var name = namen[index];
            var klasse = zusammengelegt.ToDictionary(paar => paar.Mitglied, paar => paar.Vertreter)
                .GetValueOrDefault(fall.Ausgang, fall.Ausgang);
            Assert.That(name, Does.Contain($"_{klasse}_{fall.Ausgang}_{fall.Weg}"));
            if (!Equals(fall.Rolle, rollen[0]))
                Assert.That(name, Does.Contain("_Spiegel_Superadmin_"));
            else if (mitglieder.Contains(fall.Ausgang))
                Assert.That(name, Does.Contain("_Mitglied_Mi_"));
            else
                Assert.That(name, Does.Contain("_Vertreter_Mi_"));
        }
    }
}
