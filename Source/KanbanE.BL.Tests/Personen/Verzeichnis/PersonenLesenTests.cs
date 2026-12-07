using KanbanE.BL.Abfragen;
using KanbanE.BL.Personen;
using KanbanE.BL.Personen.Verzeichnis;
using KanbanE.BL.Personen.Zustand;

namespace KanbanE.BL.Tests.Personen.Verzeichnis;

[TestFixture]
public sealed class PersonenLesenTests
{
    [Test]
    public async Task Wenn_die_form_gueltig_ist_dann_liest_das_verzeichnis_einmal_mit_genau_dieser_form()
    {
        var verzeichnis = new ZaehlendesPersonenverzeichnis(new Personenzeile("entw", "Entwickler", Personenart.Agent, false, Personenzustand.Aktiv));
        var lesen = new PersonenLesen(verzeichnis);

        var ergebnis = await lesen.AusfuehrenAsync(Wert(" ent "), Wert("agent"), Wert(null), Wert("2"), Wert("5"), Suchbereich.NameUndKuerzel, CancellationToken.None);

        var gelesen = ergebnis as Personenleseergebnis.Gelesen;
        Assert.That(gelesen, Is.Not.Null);
        Assert.That(gelesen!.Form, Is.EqualTo(new Personenlistenform("ent", Personenart.Agent, 2, 5)));
        Assert.That(gelesen.Seite.Gesamt, Is.EqualTo(1));
        Assert.That(verzeichnis.Lesezugriffe, Is.EqualTo(1));
        Assert.That(verzeichnis.LetzteForm, Is.EqualTo(new Personenlistenform("ent", Personenart.Agent, 2, 5)));
    }

    [TestCase("x", null, null, Personenlistenformgrund.Art)]
    [TestCase(null, "0", null, Personenlistenformgrund.Seite)]
    [TestCase(null, null, "101", Personenlistenformgrund.ProSeite)]
    public async Task Wenn_die_form_ungueltig_ist_dann_liest_das_verzeichnis_nichts(string? art, string? seite, string? proSeite,
        Personenlistenformgrund grund)
    {
        var verzeichnis = new ZaehlendesPersonenverzeichnis();
        var lesen = new PersonenLesen(verzeichnis);

        var ergebnis = await lesen.AusfuehrenAsync(Wert(null), Wert(art), Wert(null), Wert(seite), Wert(proSeite), Suchbereich.NameUndKuerzel, CancellationToken.None);

        Assert.That(ergebnis, Is.EqualTo(new Personenleseergebnis.Abgewiesen(grund)));
        Assert.That(verzeichnis.Lesezugriffe, Is.Zero);
    }

    [Test]
    public async Task Wenn_ein_filter_gegeben_ist_dann_liest_das_verzeichnis_einmal_mit_dem_filter()
    {
        var verzeichnis = new ZaehlendesPersonenverzeichnis(new Personenzeile("entw", "Entwickler", Personenart.Agent, false, Personenzustand.Aktiv));
        var lesen = new PersonenLesen(verzeichnis);

        var ergebnis = await lesen.AusfuehrenAsync(Wert(null), Wert(null), Wert("agenten"), Wert(null), Wert(null), Suchbereich.NameUndKuerzel, CancellationToken.None);

        Assert.That((ergebnis as Personenleseergebnis.Gelesen)?.Form, Is.EqualTo(new Personenlistenform("", null, 1, 40, Personenfilter.Agenten)));
        Assert.That(verzeichnis.LetzteForm?.Filter, Is.EqualTo(Personenfilter.Agenten));
    }

    [Test]
    public async Task Wenn_der_filter_ungueltig_ist_dann_liest_das_verzeichnis_nichts()
    {
        var verzeichnis = new ZaehlendesPersonenverzeichnis();
        var lesen = new PersonenLesen(verzeichnis);

        var ergebnis = await lesen.AusfuehrenAsync(Wert(null), Wert(null), Wert("x"), Wert(null), Wert(null), Suchbereich.NameUndKuerzel, CancellationToken.None);

        Assert.That(ergebnis, Is.EqualTo(new Personenleseergebnis.Abgewiesen(Personenlistenformgrund.Filter)));
        Assert.That(verzeichnis.Lesezugriffe, Is.Zero);
    }

    [Test]
    public async Task Wenn_der_suchtext_zu_lang_ist_dann_liest_das_verzeichnis_nichts()
    {
        var verzeichnis = new ZaehlendesPersonenverzeichnis();
        var lesen = new PersonenLesen(verzeichnis);

        var ergebnis = await lesen.AusfuehrenAsync(Wert(new string('a', 65)), Wert(null), Wert(null), Wert(null), Wert(null), Suchbereich.NameUndKuerzel, CancellationToken.None);

        Assert.That(ergebnis, Is.EqualTo(new Personenleseergebnis.Abgewiesen(Personenlistenformgrund.Suche)));
        Assert.That(verzeichnis.Lesezugriffe, Is.Zero);
    }

    private static Abfragewert Wert(string? text)
    {
        if (text is null)
        {
            return Abfragewert.Aus([]);
        }

        return Abfragewert.Aus([text]);
    }
}
