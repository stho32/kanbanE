using System.Text;
using KanbanE.BL.Benutzer.Notweg;

namespace KanbanE.BL.Tests.Benutzer.Notweg;

[TestFixture]
public sealed class PassworteingabeTests
{
    [TestCase("Grüße-Straße-2026 \nGrüße-Straße-2026 ", "Grüße-Straße-2026 ", "Grüße-Straße-2026 ")]
    [TestCase("\uFEFFGrüße-Straße-2026 \r\nGrüße-Straße-2026 \r\n", "Grüße-Straße-2026 ", "Grüße-Straße-2026 ")]
    [TestCase("links\0rechts\n links\0rechts \r\n", "links\0rechts", " links\0rechts ")]
    [TestCase("vorne\n\uFEFFhinten\n", "vorne", "\uFEFFhinten")]
    [TestCase("eine Zeile\n", "eine Zeile", null)]
    public void Wenn_zwei_Zeilen_gelesen_werden_dann_bleiben_UTF8_und_Zeileninhalt_erhalten(string inhalt,
        string erstesPasswort, string? wiederholung)
    {
        using var strom = new MemoryStream(Encoding.UTF8.GetBytes(inhalt));

        var paar = Passwortzeilen.Lies(strom);

        Assert.That(paar.Passwort, Is.EqualTo(erstesPasswort));
        Assert.That(paar.Wiederholung, Is.EqualTo(wiederholung));
        Assert.That(paar.IstZeileZuLang, Is.False);
    }

    [TestCase(false, 4096)]
    [TestCase(false, 1_000_000)]
    [TestCase(true, 4096)]
    public void Wenn_eine_Zeile_die_Grenze_erreicht_dann_bleibt_der_Rest_ungelesen(bool zweiteZeile, int laenge)
    {
        var praefix = "";
        if (zweiteZeile)
        {
            praefix = "erste-Zeile\n";
        }

        using var strom = new MemoryStream(Encoding.UTF8.GetBytes(praefix + new string('x', laenge) + "\n"));

        var paar = Passwortzeilen.Lies(strom);

        Assert.That(paar.IstZeileZuLang, Is.True);
        Assert.That(strom.Position, Is.EqualTo(praefix.Length + 4096));
    }

    [Test]
    public void Wenn_die_Zeile_nie_endet_dann_liest_der_Notweg_nur_bis_zur_Grenze()
    {
        using var strom = new EndloserStrom();

        var paar = Passwortzeilen.Lies(strom);

        Assert.That(paar.IstZeileZuLang, Is.True);
        Assert.That(strom.GeleseneBytes, Is.EqualTo(4096));
    }

    [Test]
    public void Wenn_Tasten_gelesen_werden_dann_wirkt_Rueckschritt_und_jede_Taste_bleibt_ohne_Echo()
    {
        var tasten = "Marke-Notweg-4711".Select(Zeichen).ToList();
        tasten.Add(new ConsoleKeyInfo('\b', ConsoleKey.Backspace, false, false, false));
        tasten.Add(Zeichen('2'));
        tasten.Add(Enter());
        tasten.AddRange("Marke-Notweg-4712".Select(Zeichen));
        tasten.Add(Enter());
        var quelle = new Queue<ConsoleKeyInfo>(tasten);
        var ohneEcho = new List<bool>();
        using var ausgabe = new StringWriter();

        var paar = Passworttasten.Lies(intercept =>
        {
            ohneEcho.Add(intercept);
            return quelle.Dequeue();
        }, ausgabe);

        Assert.That(paar.Passwort, Is.EqualTo("Marke-Notweg-4712"));
        Assert.That(paar.Wiederholung, Is.EqualTo(paar.Passwort));
        Assert.That(ohneEcho, Has.Count.EqualTo(tasten.Count).And.All.True);
        Assert.That(ausgabe.ToString(), Is.EqualTo($"Neues Superadmin-Passwort: {Environment.NewLine}Passwort wiederholen: {Environment.NewLine}"));
    }

    [Test]
    public void Wenn_nach_der_ersten_Eingabe_Strg_C_kommt_dann_liefert_das_Terminal_kein_Passwortpaar()
    {
        var quelle = new Queue<ConsoleKeyInfo>([Zeichen('a'), Enter(), new ConsoleKeyInfo('\u0003', ConsoleKey.C, false, false, true)]);
        using var ausgabe = new StringWriter();

        var paar = Passworttasten.Lies(_ => quelle.Dequeue(), ausgabe);

        Assert.That(paar.Wiederholung, Is.Null);
        Assert.That(ausgabe.ToString(), Does.Contain("Passwort wiederholen:"));
    }

    private static ConsoleKeyInfo Enter() => new('\r', ConsoleKey.Enter, false, false, false);

    private static ConsoleKeyInfo Zeichen(char zeichen) => new(zeichen, ConsoleKey.A, false, false, false);

    private sealed class EndloserStrom : MemoryStream
    {
        public int GeleseneBytes { get; private set; }

        public override int ReadByte()
        {
            GeleseneBytes++;
            Assert.That(GeleseneBytes, Is.LessThanOrEqualTo(4096), "Die Eingabe muss am Limit ohne EOF aufhören.");
            return 'x';
        }
    }
}
