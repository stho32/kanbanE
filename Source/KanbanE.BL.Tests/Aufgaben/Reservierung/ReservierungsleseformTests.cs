using System.Text;
using KanbanE.BL.Abfragen;
using KanbanE.BL.Aufgaben.Reservierung;
using KanbanE.BL.Boards.Ansicht;

namespace KanbanE.BL.Tests.Aufgaben.Reservierung;

// R00165 B1767, Angriffsmatrix I0074 B1, B2, B5: limit 1 bis 100 (Vorgabe 50), nach nur in der Form von „weiter“; beides vor der Sicht und gleich für jedes Board.
[TestFixture]
public sealed class ReservierungsleseformTests
{
    private static readonly Guid Aufgabe = new("3f2a9c1e-0000-4000-8000-000000000001");

    private static Leseformergebnis Pruefe(string? nach, string? limit) =>
        Reservierungsleseformpruefung.Pruefe(new Abfragewert(nach, false), new Abfragewert(limit, false));

    [TestCase(null, 50)]
    [TestCase("1", 1)]
    [TestCase("50", 50)]
    [TestCase("100", 100)]
    public void Wenn_limit_fehlt_oder_in_der_Spanne_liegt_dann_ist_die_Form_gueltig(string? limit, int erwartet)
    {
        var form = Pruefe(null, limit);

        Assert.That(form, Is.TypeOf<Reservierungsleseform>());
        Assert.That(((Reservierungsleseform)form).Limit, Is.EqualTo(erwartet));
        Assert.That(((Reservierungsleseform)form).Nach, Is.Null);
    }

    [TestCase("0")]
    [TestCase("101")]
    [TestCase("200")]
    [TestCase("-1")]
    [TestCase("+5")]
    [TestCase("05")]
    [TestCase("1e3")]
    [TestCase("")]
    [TestCase("x")]
    [TestCase("9999999999999999999")]
    [TestCase("１０")]
    public void Wenn_limit_ausserhalb_der_Spanne_oder_nicht_kanonisch_ist_dann_ungueltig(string limit)
    {
        Assert.That(Pruefe(null, limit), Is.EqualTo(new LeseformUngueltig(Leseformgrund.Limit)));
    }

    [Test]
    public void Wenn_limit_zweimal_kommt_dann_ungueltig()
    {
        Assert.That(Reservierungsleseformpruefung.Pruefe(new Abfragewert(null, false), new Abfragewert("1", true)), Is.EqualTo(new LeseformUngueltig(Leseformgrund.Limit)));
    }

    [Test]
    public void Wenn_nach_zweimal_kommt_dann_ungueltig()
    {
        Assert.That(Reservierungsleseformpruefung.Pruefe(new Abfragewert("x", true), new Abfragewert(null, false)), Is.EqualTo(new LeseformUngueltig(Leseformgrund.Cursor)));
    }

    [Test]
    public void Wenn_ein_Cursor_aus_einer_Antwort_kommt_dann_laeuft_er_unveraendert_rund()
    {
        var cursor = new Reservierungscursor(639_000_000_123_456_789, Aufgabe);

        var form = (Reservierungsleseform)Pruefe(cursor.AlsText(), "2");

        Assert.That(form.Nach, Is.EqualTo(cursor));
        Assert.That(form.Nach!.AlsText(), Is.EqualTo(cursor.AlsText()));
        Assert.That(form.Limit, Is.EqualTo(2));
    }

    [Test]
    public void Wenn_der_Cursor_verfaelscht_ist_dann_ist_er_ungueltig()
    {
        var gueltig = new Reservierungscursor(639_000_000_000_000_000, Aufgabe).AlsText();
        var andereAufgabe = Convert.ToBase64String(Encoding.ASCII.GetBytes("1.639000000000000000.3F2A9C1E-0000-4000-8000-000000000001")).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        var fuehrendeNull = Convert.ToBase64String(Encoding.ASCII.GetBytes("1.0639000000000000000.3f2a9c1e-0000-4000-8000-000000000001")).TrimEnd('=');
        var andereVersion = Convert.ToBase64String(Encoding.ASCII.GetBytes("2.639000000000000000.3f2a9c1e-0000-4000-8000-000000000001")).TrimEnd('=');
        string[] verfaelscht = ["", "!!", gueltig + "A", gueltig[..^1], gueltig + "=", andereAufgabe, fuehrendeNull, andereVersion, new string('A', 81), gueltig.ToLowerInvariant() + "x"];

        foreach (var text in verfaelscht)
        {
            Assert.That(Pruefe(text, null), Is.EqualTo(new LeseformUngueltig(Leseformgrund.Cursor)), text);
        }
    }

    [Test]
    public void Wenn_Cursor_und_limit_beide_ungueltig_sind_dann_nennt_die_Antwort_den_Cursor_zuerst()
    {
        Assert.That(Pruefe("!!", "0"), Is.EqualTo(new LeseformUngueltig(Leseformgrund.Cursor)));
    }
}
