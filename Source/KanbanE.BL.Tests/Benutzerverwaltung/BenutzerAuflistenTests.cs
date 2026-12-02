using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Verzeichnis;
using KanbanE.BL.Benutzerverwaltung;

namespace KanbanE.BL.Tests.Benutzerverwaltung;

[TestFixture]
public sealed class BenutzerAuflistenTests
{
    private static readonly DateTimeOffset Angelegt = new(2026, 12, 1, 8, 0, 0, TimeSpan.Zero);

    [Test]
    public async Task Wenn_der_superadmin_seite_2_mit_suchtext_liest_dann_gelesen_mit_zustand_als_name()
    {
        var verzeichnis = new ZaehlendesBenutzerverzeichnis(new Verzeichniszeile("jb", "Jonas Bauer", "jb", true, Angelegt),
            new Verzeichniszeile("sa", "Superadmin", "superadmin", false, Angelegt));
        var auflisten = new BenutzerAuflisten(verzeichnis);

        var ergebnis = await auflisten.AuflistenAsync(Superadmin(), Wert(" bau "), Wert("2"), Wert("20"), CancellationToken.None);

        var gelesen = (Auflistungsergebnis.Aufgelistet)ergebnis;
        Assert.That(verzeichnis.LetzteSeitenfrage, Is.EqualTo(("bau", 20L, 20)));
        Assert.That(gelesen.Form, Is.EqualTo(new Benutzerlistenform("bau", 2, 20)));
        Assert.That(gelesen.Liste.Gesamt, Is.EqualTo(2));
        Assert.That(gelesen.Liste[0], Is.EqualTo(new Benutzereintrag("jb", "Jonas Bauer", "jb", "muss-passwort-aendern", Angelegt)));
        Assert.That(gelesen.Liste[1].Zustand, Is.EqualTo("aktiv"));
    }

    [TestCase(null, null, null)]
    [TestCase(null, "0", null)]
    [TestCase(null, null, "101")]
    [TestCase("a", "2", "100")]
    [TestCase("\u0000", "abc", "0")]
    public async Task Wenn_mi_ohne_superadmin_recht_liest_dann_kein_recht_vor_jeder_form_und_ohne_lesezugriff(string? q, string? seite, string? proSeite)
    {
        var verzeichnis = new ZaehlendesBenutzerverzeichnis();
        var auflisten = new BenutzerAuflisten(verzeichnis);

        var ergebnis = await auflisten.AuflistenAsync(Mi(), Wert(q), Wert(seite), Wert(proSeite), CancellationToken.None);

        Assert.That(ergebnis, Is.EqualTo(new Auflistungsergebnis.OhneVerwaltungsrecht()));
        Assert.That(verzeichnis.Lesezugriffe, Is.EqualTo(0));
    }

    [Test]
    public async Task Wenn_der_superadmin_eine_ungueltige_form_sendet_dann_ungueltig_mit_grund_und_ohne_lesezugriff()
    {
        var verzeichnis = new ZaehlendesBenutzerverzeichnis();
        var auflisten = new BenutzerAuflisten(verzeichnis);

        var seite = await auflisten.AuflistenAsync(Superadmin(), Wert(null), Wert("0"), Wert(null), CancellationToken.None);
        var proSeite = await auflisten.AuflistenAsync(Superadmin(), Wert(null), Wert(null), Wert("101"), CancellationToken.None);
        var suche = await auflisten.AuflistenAsync(Superadmin(), Wert(new string('a', 65)), Wert(null), Wert(null), CancellationToken.None);

        Assert.That(seite, Is.EqualTo(new Auflistungsergebnis.FormUngueltig(Benutzerlistenformgrund.Seite)));
        Assert.That(proSeite, Is.EqualTo(new Auflistungsergebnis.FormUngueltig(Benutzerlistenformgrund.ProSeite)));
        Assert.That(suche, Is.EqualTo(new Auflistungsergebnis.FormUngueltig(Benutzerlistenformgrund.Suche)));
        Assert.That(verzeichnis.Lesezugriffe, Is.EqualTo(0));
    }

    internal static AngemeldeterBenutzer Superadmin() => new(1, "superadmin", "sa", true, Sitzungswert.IdHashVon("sitzung"), false);

    internal static AngemeldeterBenutzer Mi() => new(2, "mi", "mi", false, Sitzungswert.IdHashVon("sitzung"), false);

    internal static Abfragewert Wert(string? text)
    {
        if (text is null)
        {
            return Abfragewert.Aus([]);
        }

        return Abfragewert.Aus([text]);
    }
}
