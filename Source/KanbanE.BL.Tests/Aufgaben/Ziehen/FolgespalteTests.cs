using KanbanE.BL.Aufgaben.Ziehen;
using KanbanE.BL.Boards.Platzierung;

namespace KanbanE.BL.Tests.Aufgaben.Ziehen;

// R00156 B1617, Angriffsmatrix I0038 D2–D6, D9, E6, E7: die Wahl der Spalten ist rein.
[TestFixture]
public sealed class FolgespalteTests
{
    private static readonly Spaltenzeile[] Spalten =
    [
        new(1, "Bereit", 1, false), new(2, "In Arbeit", 2, false), new(3, "Fertig", 3, false)
    ];

    [Test]
    public void Ohne_nach_ist_die_Folgespalte_die_naechste_aktive()
    {
        var wahl = (Spaltenwahl.Gewaehlt)Folgespalte.Bestimme(Spalten, "Bereit", null);

        Assert.That(wahl.Von, Is.EqualTo(new Spaltenort(1, "Bereit")));
        Assert.That(wahl.Nach, Is.EqualTo(new Spaltenort(2, "In Arbeit")));
    }

    [Test]
    public void Eine_entfernte_Spalte_dazwischen_wird_uebersprungen()
    {
        Spaltenzeile[] mitLuecke = [Spalten[0], Spalten[1] with { Entfernt = true }, Spalten[2]];

        var wahl = (Spaltenwahl.Gewaehlt)Folgespalte.Bestimme(mitLuecke, "Bereit", null);

        Assert.That(wahl.Nach.Id, Is.EqualTo(3));
    }

    [Test]
    public void Eine_entfernte_Spalte_als_von_oder_nach_ist_ungueltig()
    {
        Spaltenzeile[] entfernt = [Spalten[0], Spalten[1] with { Entfernt = true }, Spalten[2]];

        Assert.That(Folgespalte.Bestimme(entfernt, "In Arbeit", null), Is.TypeOf<Spaltenwahl.Ungueltig>());
        Assert.That(Folgespalte.Bestimme(entfernt, "Bereit", "In Arbeit"), Is.TypeOf<Spaltenwahl.Ungueltig>());
    }

    [Test]
    public void Die_letzte_Spalte_ohne_nach_hat_keine_Folge()
    {
        Assert.That(Folgespalte.Bestimme(Spalten, "Fertig", null), Is.TypeOf<Spaltenwahl.KeineFolge>());
    }

    [Test]
    public void Nach_gleich_von_und_unbekannte_Namen_sind_ungueltig_auch_in_anderer_Schreibweise()
    {
        Assert.That(Folgespalte.Bestimme(Spalten, "Bereit", "bereit "), Is.TypeOf<Spaltenwahl.Ungueltig>());
        Assert.That(Folgespalte.Bestimme(Spalten, "Bereit", "Gibt es nicht"), Is.TypeOf<Spaltenwahl.Ungueltig>());
        Assert.That(Folgespalte.Bestimme(Spalten, "Gibt es nicht", null), Is.TypeOf<Spaltenwahl.Ungueltig>());
    }

    [Test]
    public void Rueckwaerts_ist_erlaubt_und_die_Namen_gelten_nach_der_Regel_der_Spalten()
    {
        var wahl = (Spaltenwahl.Gewaehlt)Folgespalte.Bestimme(Spalten, " fertig", "BEREIT");

        Assert.That(wahl.Von.Id, Is.EqualTo(3));
        Assert.That(wahl.Nach.Id, Is.EqualTo(1));
    }

    [Test]
    public void Die_Position_entscheidet_nicht_die_Reihenfolge_der_Liste()
    {
        Spaltenzeile[] verdreht = [Spalten[2], Spalten[0], Spalten[1]];

        var wahl = (Spaltenwahl.Gewaehlt)Folgespalte.Bestimme(verdreht, "Bereit", null);

        Assert.That(wahl.Nach.Id, Is.EqualTo(2));
    }
}
