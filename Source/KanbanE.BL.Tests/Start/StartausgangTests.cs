using KanbanE.BL.Start;

namespace KanbanE.BL.Tests.Start;

[TestFixture]
[Category("I0002")]
public class StartausgangTests
{
    [TestCase(Startcode.Konfiguration, 2)]
    [TestCase(Startcode.Migration, 3)]
    [TestCase(Startcode.PortBelegt, 4)]
    [TestCase(Startcode.DatenbankNichtErreichbar, 5)]
    public void Wenn_ein_Startfehler_bekannt_ist_dann_werden_Code_und_erste_Zeile_ausgegeben(Startcode startcode, int code)
    {
        var fehler = new StartVerweigertException(startcode, "Konkrete Ursache\r\nNicht für die Konsole");

        var ausgang = Startausgang.Abbilden(fehler);

        Assert.That((int)ausgang.Code, Is.EqualTo(code));
        Assert.That(ausgang.Zeile, Is.EqualTo($"kanbanE: Start verweigert ({code}): Konkrete Ursache"));
    }

    [Test]
    public void Wenn_der_Startfehler_unbekannt_ist_dann_liefert_die_Abbildung_Code_eins_ohne_Ausnahmedetails()
    {
        var fehler = Assert.Throws<InvalidOperationException>(
            () => throw new InvalidOperationException("Roher Fehler mit Passwort\nWeitere Zeile"));

        var ausgang = Startausgang.Abbilden(fehler);

        Assert.That((int)ausgang.Code, Is.EqualTo(1));
        Assert.That(ausgang.Zeile, Does.Match(@"\AkanbanE: Start verweigert \(1\): [^\r\n]+\z"));
        Assert.That(ausgang.Zeile, Does.Not.Contain("Passwort"));
        Assert.That(ausgang.Zeile, Does.Not.Contain(nameof(InvalidOperationException)));
    }
}
