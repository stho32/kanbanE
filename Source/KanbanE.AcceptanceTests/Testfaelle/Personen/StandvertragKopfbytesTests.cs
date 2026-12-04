using System.Text;
using KanbanE.AcceptanceTests.Testsprache.Personen;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Personen;

// Angriffsmatrix I0199 G15: „If-Match mit Nicht-ASCII-Bytes“ meint die UTF-8-Bytes des Zeichens (é = C3 A9), nicht dessen Latin-1-Lesung (C3 83 C2 A9).
// Der Nachweis liegt im Testtreiber selbst: die Bytes des Kopfes, ehe sie auf die Verbindung gehen.
[TestFixture]
public sealed class StandvertragKopfbytesTests
{
    private const string Authority = "127.0.0.1:4711";

    [Test]
    public void Wenn_die_Angabe_ein_e_akut_enthaelt_dann_gehen_genau_die_Bytes_C3_A9_hinaus_und_sonst_nichts_ueber_ASCII()
    {
        const string angabe = "\"person-3\"\u00e9";
        Assert.That(Standvertrag.UnlesbareAngaben("person", 3, "anwendung"), Does.Contain(angabe), "die Tabelle nennt é selbst, nicht dessen Latin-1-Lesung");

        var kopf = ApiTreiber.Anfragekopf(Authority, "PUT", "/api/personen/pk/kuerzel", ["Accept: application/json", $"If-Match: {angabe}"], "Content-Length: 2\r\n", true);

        var erwartet = Encoding.ASCII.GetBytes(
                $"PUT /api/personen/pk/kuerzel HTTP/1.1\r\nHost: {Authority}\r\nAccept: application/json\r\nIf-Match: \"person-3\"")
            .Concat(new byte[] { 0xC3, 0xA9 })
            .Concat(Encoding.ASCII.GetBytes("\r\nContent-Length: 2\r\nConnection: close\r\n\r\n"))
            .ToArray();
        Assert.That(kopf, Is.EqualTo(erwartet), Convert.ToHexString(kopf));
        Assert.That(kopf.Where(wert => wert >= 0x80), Is.EqualTo(new byte[] { 0xC3, 0xA9 }), "keine zweite Kodierung: C3 83 C2 A9 wäre das Latin-1-Echo");
    }

    [Test]
    public void Wenn_jede_Angabe_der_Tabelle_als_UTF8_gesendet_wird_dann_steht_im_Kopf_genau_ihre_UTF8_Kodierung_und_der_Rahmen_bleibt_ASCII()
    {
        var angaben = Standvertrag.UnlesbareAngaben("anwendung", 3, "person").Concat(Standvertrag.Listen("anwendung", 3, 4)).ToArray();
        var nichtAscii = angaben.Where(wert => wert.Any(zeichen => zeichen > 127)).ToArray();
        Assert.That(nichtAscii, Has.Length.EqualTo(5), "arabisch-indische und Vollbreite-Ziffern, geschütztes Leerzeichen, Nullbreitenzeichen, é");

        foreach (var angabe in nichtAscii)
        {
            var kopf = ApiTreiber.Anfragekopf(Authority, "PUT", "/x", [$"If-Match: {angabe}"], "", true);

            var wertbytes = Encoding.UTF8.GetBytes(angabe);
            var imKopf = kopf.AsSpan(kopf.AsSpan().IndexOf("If-Match: "u8) + "If-Match: ".Length).ToArray();
            Assert.That(imKopf.Take(wertbytes.Length), Is.EqualTo(wertbytes), angabe);
            Assert.That(Encoding.ASCII.GetString(imKopf, wertbytes.Length, imKopf.Length - wertbytes.Length), Is.EqualTo("\r\nConnection: close\r\n\r\n"), angabe);
            Assert.That(kopf.Count(wert => wert >= 0x80), Is.EqualTo(wertbytes.Count(wert => wert >= 0x80)), angabe);
        }
    }

    [Test]
    public void Wenn_der_Kopf_nicht_als_UTF8_gesendet_wird_dann_bleibt_er_ASCII()
    {
        var kopf = ApiTreiber.Anfragekopf(Authority, "GET", "/x", ["Accept: application/json"], "", false);

        Assert.That(kopf, Has.All.LessThan((byte)0x80));
        Assert.That(Encoding.ASCII.GetString(kopf), Is.EqualTo($"GET /x HTTP/1.1\r\nHost: {Authority}\r\nAccept: application/json\r\nConnection: close\r\n\r\n"));
    }
}
