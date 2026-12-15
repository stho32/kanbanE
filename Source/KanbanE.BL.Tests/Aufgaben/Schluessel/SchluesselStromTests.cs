using KanbanE.BL.Ereignisse;

namespace KanbanE.BL.Tests.Aufgaben.Schluessel;

// R00146 B1502 (I0039), Angriffsmatrix I0039 H6, M14: der Ereignisstrom trägt nur Kennungen; der Schlüssel einer Karte steht in keiner Meldung, auch nicht in der der Anlage.
[TestFixture]
public sealed class SchluesselStromTests
{
    [Test]
    public void Wenn_die_Anlage_im_Strom_gemeldet_wird_dann_nennt_der_Rahmen_nur_Kennungen_und_keinen_Schluessel()
    {
        var felder = Strommeldung.Felder("aufgabe.angelegt");

        Assert.That(felder, Is.EqualTo(new[] { "id", "art", "board", "zeit", "aufgabe", "spalte" }));
    }

    [Test]
    public void Wenn_der_Rahmen_einer_Art_gebildet_wird_dann_traegt_er_nie_ein_Feld_key_oder_schluessel()
    {
        var arten = new[] { "aufgabe.angelegt", "aufgabe.geaendert", "aufgabe.bewegt", "aufgabe.umgeordnet" };

        var alleFelder = arten.SelectMany(art => Strommeldung.Felder(art)!).Select(feld => feld.ToLowerInvariant()).ToList();

        Assert.That(alleFelder, Has.None.EqualTo("key"));
        Assert.That(alleFelder, Has.None.Contain("schluessel"));
        Assert.That(alleFelder, Is.Not.Empty, "Positivkontrolle: es gibt Felder");
    }
}
