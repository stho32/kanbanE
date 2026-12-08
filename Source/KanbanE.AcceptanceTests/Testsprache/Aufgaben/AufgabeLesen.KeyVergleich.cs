using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Aufgaben;

internal sealed partial class AufgabeLesen
{
    // I0031: ein Key kommt durch dieselbe Tür wie die Sitzung des Eigentümers; die Abweisung stammt dann von Form, Recht oder Kennung — und ist dieselbe wie
    // mit der Sitzung. Die erfolgreiche Arbeit mit dem Key prüft KeyAufrufeSchreibenTests; diese Proben bleiben ohne Schreibwirkung.
    public static void DannAntwortetDerKeyWieDieSitzung(Apiantwort mitKey, Apiantwort mitSitzung, string wofuer)
    {
        Assert.That((mitKey.Status, mitKey.Inhalt), Is.EqualTo((mitSitzung.Status, mitSitzung.Inhalt)), wofuer);
        Assert.That(mitKey.GesetzteCookies, Is.Empty, wofuer);
    }

    public static void DannAntwortetDerKeyWieDieSitzung(Rohantwort mitKey, Rohantwort mitSitzung, string wofuer)
    {
        Assert.That((mitKey.Status, Text(mitKey)), Is.EqualTo((mitSitzung.Status, Text(mitSitzung))), wofuer);
        Assert.That(mitKey.SetztCookie, Is.False, wofuer);
    }
}
