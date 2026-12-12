using KanbanE.BL.Abfragen;
using KanbanE.BL.Boards.Ansicht;

namespace KanbanE.BL.Tests.Boards;

[TestFixture]
public sealed class BoarduebersichtsformTests
{
    [Test]
    public void Vorgaben_und_Grenzen()
    {
        Assert.That(Form(), Is.EqualTo(new Boarduebersichtsform("aktiv", "zuletzt", 1, 25, null, 0)));
        Assert.That(Form("archiviert", "titel", "2147483647", "50", "  "),
            Is.EqualTo(new Boarduebersichtsform("archiviert", "titel", int.MaxValue, 50, null, 0)));
        var text = string.Concat(Enumerable.Repeat("🙂", 100));
        Assert.That(Form(groesse: "1", q: " " + text + " "), Is.EqualTo(new Boarduebersichtsform("aktiv", "zuletzt", 1, 1, text, 100)));
        Assert.That(Form(q: text + "x"), Is.EqualTo(new LeseformUngueltig(Leseformgrund.Suche)));
        Assert.That(Leseformpruefung.PruefeBoardauswahl(new("titel", false), Fehlt, Fehlt, Fehlt),
            Is.EqualTo(new LeseformUngueltig(Leseformgrund.Sortierung)));
    }

    [Test]
    public void E1_bis_E10_Nur_kanonische_Werte()
    {
        foreach (var wert in new[] { "0", "-1", "00", "-0", "51", "100", "1000000", "2147483647", "2147483648", "99999999999999999999",
            "025", "+5", " 5", "5 ", "5.0", "5e1", "0x5", "abc", "٥", "５", "" })
        {
            Assert.That(Form(groesse: wert), Is.EqualTo(new LeseformUngueltig(Leseformgrund.ProSeite)), wert);
        }
        foreach (var wert in new[] { "0", "-1", "abc", "02", "2147483648", "" })
        {
            Assert.That(Form(seite: wert), Is.EqualTo(new LeseformUngueltig(Leseformgrund.Seite)), wert);
        }
        foreach (var wert in new[] { "geloescht", "Aktiv", "ARCHIVIERT", "alle", " aktiv", "aktiv,archiviert", "\0", "" })
        {
            Assert.That(Form(wert), Is.EqualTo(new LeseformUngueltig(Leseformgrund.Zustand)), wert);
        }
        foreach (var wert in new[] { "karten", "Titel", "zuletzt;DROP", "titel desc", "rolle", " titel", "" })
        {
            Assert.That(Form(sortierung: wert), Is.EqualTo(new LeseformUngueltig(Leseformgrund.Sortierung)), wert);
        }
        foreach (var wert in new[] { "titel", "zuletzt" })
        {
            Assert.That(Form(sortierung: wert, q: "Bau"), Is.EqualTo(new LeseformUngueltig(Leseformgrund.SortierungMitSuche)));
        }
        foreach (var wert in new[] { "\n", "\r", "\t", "a\nb", "\0", new string('x', 101), new string('x', 1024 * 1024) })
        {
            Assert.That(Form(q: wert), Is.EqualTo(new LeseformUngueltig(Leseformgrund.Suche)));
        }
    }

    private static readonly Abfragewert Fehlt = new(null, false);

    private static Leseformergebnis Form(string? zustand = null, string? sortierung = null, string? seite = null, string? groesse = null, string? q = null) =>
        Leseformpruefung.PruefeBoarduebersicht(new(zustand, false), new(sortierung, false), new(seite, false), new(groesse, false), new(q, false));
}
