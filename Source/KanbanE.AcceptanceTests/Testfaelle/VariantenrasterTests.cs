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
        Assert.That(AufgabeAnlegenImBrowserTests.AusgangMalSchliessversuchMalRolle().Count(), Is.EqualTo(28), "Aufgabe: 27 und das Mitglied „stillgelegt“ der Klasse Zuständige");
    }

    [Test]
    public void Wenn_das_Passwortraster_entsteht_dann_deckt_es_beide_Behaelter_und_alle_Klassen_Wege_und_Rollen()
    {
        RasterPruefen(EigenesPasswortImBehaelterBrowserTests.Faelle,
            fall => (Achsenwert<Sichtbar>(fall, 0), Achsenwert<Behaelter>(fall, 1),
                Achsenwert<Behaelterweg>(fall, 2), Achsenwert<Passwortausgang>(fall, 3)),
            Enum.GetValues<Behaelter>(), Enum.GetValues<Sichtbar>(),
            (Passwortausgang.Netzabbruch, Passwortausgang.Serverfehler));
    }

    [Test]
    public void Wenn_das_Boardwechselraster_entsteht_dann_deckt_es_alle_Klassen_Wege_und_Rollen()
    {
        RasterPruefen(() => BoardWechselnImBrowserTests.SuchausgaengeUndSchliesswege,
            fall => (Achsenwert<Suchrolle>(fall, 2), string.Empty, Achsenwert<Suchschliessweg>(fall, 1),
                Achsenwert<Suchausgang>(fall, 0)),
            [""], Enum.GetValues<Suchrolle>(), (Suchausgang.Serverfehler, Suchausgang.Netzabbruch));
    }

    [Test]
    public void Wenn_das_Aufgabenraster_entsteht_dann_deckt_es_alle_Klassen_Wege_und_Rollen()
    {
        RasterPruefen(AufgabeAnlegenImBrowserTests.AusgangMalSchliessversuchMalRolle,
            fall => (Achsenwert<bool>(fall, 2), string.Empty, Achsenwert<Schliessversuch>(fall, 1),
                Achsenwert<Aufgabenausgang>(fall, 0)),
            [""], new[] { false, true },
            (Aufgabenausgang.ZustaendigeUnbekannt, Aufgabenausgang.ZustaendigeUngueltig),
            (Aufgabenausgang.ZustaendigeUnbekannt, Aufgabenausgang.ZustaendigeStillgelegt),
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

        PruefeRollenpaare(faelle, rollen, behaelter, wege, vertreter);
        PruefeFallnamen(faelle, namen, rollen[0], zusammengelegt);
    }

    private static void PruefeRollenpaare<TRolle, TBehaelter, TWeg, TAusgang>(
        (TRolle Rolle, TBehaelter Behaelter, TWeg Weg, TAusgang Ausgang)[] faelle,
        TRolle[] rollen, TBehaelter[] behaelter, TWeg[] wege, TAusgang[] vertreter)
    {
        foreach (var rolle in rollen)
        {
            var rollenfaelle = faelle.Where(fall => Equals(fall.Rolle, rolle)).ToArray();
            Assert.That(rollenfaelle.Select(fall => fall.Behaelter).Distinct(), Is.EquivalentTo(behaelter));
            Assert.That(rollenfaelle.Select(fall => fall.Weg).Distinct(), Is.EquivalentTo(wege));
            Assert.That(rollenfaelle.Select(fall => fall.Ausgang).Intersect(vertreter), Is.EquivalentTo(vertreter));
        }
    }

    private static void PruefeFallnamen<TRolle, TBehaelter, TWeg, TAusgang>(
        (TRolle Rolle, TBehaelter Behaelter, TWeg Weg, TAusgang Ausgang)[] faelle, string?[] namen,
        TRolle ersteRolle, (TAusgang Vertreter, TAusgang Mitglied)[] zusammengelegt) where TAusgang : struct, Enum
    {
        var vertreterJeMitglied = zusammengelegt.ToDictionary(paar => paar.Mitglied, paar => paar.Vertreter);
        foreach (var (fall, name) in faelle.Zip(namen))
        {
            var klasse = vertreterJeMitglied.GetValueOrDefault(fall.Ausgang, fall.Ausgang);
            Assert.That(name, Does.Contain($"_{klasse}_{fall.Ausgang}_{fall.Weg}"));
            var hatBehaelter = fall.Behaelter is Behaelter;
            if (hatBehaelter)
                Assert.That(name, Does.EndWith($"_{fall.Behaelter}"));

            var istSpiegel = !Equals(fall.Rolle, ersteRolle);
            var istMitglied = vertreterJeMitglied.ContainsKey(fall.Ausgang);
            if (istSpiegel)
                Assert.That(name, Does.Contain("_Spiegel_Superadmin_"));
            else if (istMitglied)
                Assert.That(name, Does.Contain("_Mitglied_Mi_"));
            else
                Assert.That(name, Does.Contain("_Vertreter_Mi_"));
        }
    }

    private static T Achsenwert<T>(TestCaseData fall, int position)
    {
        if (fall.Arguments[position] is T wert)
            return wert;

        throw new AssertionException($"Fall {fall.TestName}: Argument {position} ist kein {typeof(T).Name}.");
    }
}
