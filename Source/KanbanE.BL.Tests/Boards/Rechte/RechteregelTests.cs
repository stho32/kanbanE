using KanbanE.BL.Benutzer.Anzeige;
using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Boards.Rechte.Verwaltung;

namespace KanbanE.BL.Tests.Boards.Rechte;

[TestFixture]
public sealed class RechteregelTests
{
    private static readonly DateTimeOffset Seit = new(2026, 12, 2, 10, 0, 0, TimeSpan.Zero);
    private static readonly Zielbenutzer Jb = new(7, "jb", "Jonas Bauer", false);

    [Test]
    public void Wenn_das_Ziel_keine_Zeile_hat_dann_wird_vergeben_und_beim_Entziehen_bleibt_alles()
    {
        var lage = Lage(ziel: Jb, zeileDesZiels: null);

        Assert.That(Rechteregel.EntscheideSetzen(lage, Boardstufe.Eingeladen), Is.EqualTo(Rechteentscheidung.Vergeben));
        Assert.That(Rechteregel.EntscheideEntziehen(lage), Is.EqualTo(Rechteentscheidung.Unveraendert));
    }

    [Test]
    public void Wenn_die_Stufe_gleich_bleibt_dann_ist_nichts_zu_tun_sonst_wird_geaendert()
    {
        var lage = Lage(ziel: Jb, zeileDesZiels: Zeile(Boardstufe.Bearbeiten));

        Assert.That(Rechteregel.EntscheideSetzen(lage, Boardstufe.Bearbeiten), Is.EqualTo(Rechteentscheidung.Unveraendert));
        Assert.That(Rechteregel.EntscheideSetzen(lage, Boardstufe.Eingeladen), Is.EqualTo(Rechteentscheidung.Aendern));
        Assert.That(Rechteregel.EntscheideSetzen(lage, Boardstufe.Administrator), Is.EqualTo(Rechteentscheidung.Aendern));
        Assert.That(Rechteregel.EntscheideEntziehen(lage), Is.EqualTo(Rechteentscheidung.Entziehen));
    }

    [TestCase(Boardstufe.Bearbeiten)]
    [TestCase(Boardstufe.Eingeladen)]
    public void Wenn_der_einzige_Administrator_herabgestuft_oder_entzogen_wird_dann_bleibt_er(Boardstufe neu)
    {
        var einziger = Lage(ziel: Jb, zeileDesZiels: Zeile(Boardstufe.Administrator), administratoren: 1);
        var einerVonZweien = einziger with { Administratoren = 2 };

        Assert.That(Rechteregel.EntscheideSetzen(einziger, neu), Is.EqualTo(Rechteentscheidung.LetzterAdministrator));
        Assert.That(Rechteregel.EntscheideEntziehen(einziger), Is.EqualTo(Rechteentscheidung.LetzterAdministrator));
        Assert.That(Rechteregel.EntscheideSetzen(einziger, Boardstufe.Administrator), Is.EqualTo(Rechteentscheidung.Unveraendert));
        Assert.That(Rechteregel.EntscheideSetzen(einerVonZweien, neu), Is.EqualTo(Rechteentscheidung.Aendern));
        Assert.That(Rechteregel.EntscheideEntziehen(einerVonZweien), Is.EqualTo(Rechteentscheidung.Entziehen));
    }

    [Test]
    public void Wenn_der_Superadmin_ruft_dann_gilt_die_Regel_des_letzten_Administrators_auch_fuer_ihn()
    {
        var lage = Lage(ziel: Jb, zeileDesZiels: Zeile(Boardstufe.Administrator), administratoren: 1) with
        {
            AufruferIstSuperadmin = true,
            ZeileDesAufrufers = null
        };

        Assert.That(Rechteregel.EntscheideEntziehen(lage), Is.EqualTo(Rechteentscheidung.LetzterAdministrator));
        Assert.That(Rechteregel.EntscheideSetzen(lage with { ZeileDesZiels = null }, Boardstufe.Administrator),
            Is.EqualTo(Rechteentscheidung.Vergeben), "ein Board ohne Zeilen bekommt seinen ersten Administrator");
    }

    [Test]
    public void Wenn_die_Abweisungen_zusammentreffen_dann_gewinnt_Board_vor_Aufrufer_vor_Ziel_vor_Superadmin()
    {
        var superadminAlsZiel = new Zielbenutzer(1, "sa", "Superadmin", true);
        var alles = Lage(ziel: superadminAlsZiel, zeileDesZiels: null) with
        {
            BoardBesteht = false,
            ZeileDesAufrufers = Zeile(Boardstufe.Bearbeiten)
        };

        Assert.That(Rechteregel.EntscheideSetzen(alles, Boardstufe.Eingeladen), Is.EqualTo(Rechteentscheidung.BoardUnbekannt));
        Assert.That(Rechteregel.EntscheideSetzen(alles with { BoardBesteht = true }, Boardstufe.Eingeladen), Is.EqualTo(Rechteentscheidung.KeinRecht));
        Assert.That(Rechteregel.EntscheideSetzen(alles with { BoardBesteht = true, ZeileDesAufrufers = null }, Boardstufe.Eingeladen),
            Is.EqualTo(Rechteentscheidung.BoardUnbekannt), "der Aufrufer hat das Recht inzwischen verloren");
        var verwaltet = alles with { BoardBesteht = true, ZeileDesAufrufers = Zeile(Boardstufe.Administrator) };
        Assert.That(Rechteregel.EntscheideSetzen(verwaltet with { Ziel = null }, Boardstufe.Eingeladen), Is.EqualTo(Rechteentscheidung.ZielUnbekannt));
        Assert.That(Rechteregel.EntscheideSetzen(verwaltet, Boardstufe.Eingeladen), Is.EqualTo(Rechteentscheidung.Superadmin));
        Assert.That(Rechteregel.EntscheideEntziehen(verwaltet), Is.EqualTo(Rechteentscheidung.Superadmin));
        Assert.That(Rechteregel.EntscheideEntziehen(verwaltet with { ZeileDesAufrufers = Zeile(Boardstufe.Eingeladen) }),
            Is.EqualTo(Rechteentscheidung.KeinRecht));
    }

    private static Rechtelage Lage(Zielbenutzer? ziel, Rechtzeile? zeileDesZiels, int administratoren = 2) =>
        new(true, false, Zeile(Boardstufe.Administrator), ziel, zeileDesZiels, administratoren);

    private static Rechtzeile Zeile(Boardstufe stufe) => new(3, stufe, Seit);
}
