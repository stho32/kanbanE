using KanbanE.BL.Benutzerverwaltung.Verlauf;

namespace KanbanE.BL.Tests.Benutzerverwaltung;

[TestFixture]
public class VerlaufszusatzTests
{
    [Test]
    public void Wenn_der_wert_die_zahl_beendeter_sitzungen_traegt_dann_zeigt_der_zusatz_genau_sie()
    {
        var zusatz = Verlaufszusatz.NurZahlenAus("""{"beendeteSitzungen":2}""");

        Assert.That(Paare(zusatz), Is.EqualTo(new[] { "beendeteSitzungen=2" }));
    }

    [TestCase("""{"kuerzel":"jb"}""")]
    [TestCase("""{"hash":"pbkdf2$abc","passwort":"Marke-7f3a-Passwort","anmeldename":"jb"}""")]
    [TestCase("""{"verschachtelt":{"zahl":1},"liste":[1,2],"wahr":true,"nichts":null,"bruch":1.5}""")]
    [TestCase("[1,2]")]
    [TestCase("7")]
    [TestCase("{}")]
    [TestCase("kein json")]
    [TestCase("")]
    [TestCase(null)]
    public void Wenn_der_wert_keine_ganze_zahl_auf_oberster_ebene_hat_dann_ist_der_zusatz_leer(string? neuerWert)
    {
        Assert.That(Verlaufszusatz.NurZahlenAus(neuerWert).Zahlenanzahl, Is.Zero);
    }

    [Test]
    public void Wenn_texte_und_zahlen_gemischt_sind_dann_bleiben_nur_die_zahlen()
    {
        var zusatz = Verlaufszusatz.NurZahlenAus("""{"kuerzel":"jb","beendeteSitzungen":0,"name":"Jonas"}""");

        Assert.That(Paare(zusatz), Is.EqualTo(new[] { "beendeteSitzungen=0" }));
    }

    private static List<string> Paare(Verlaufszusatz zusatz)
    {
        var paare = new List<string>();
        foreach (var paar in zusatz)
        {
            paare.Add($"{paar.Key}={paar.Value}");
        }

        return paare;
    }
}
