using System.Text.Json;
using KanbanE.BL.Boards.Bewegen;

namespace KanbanE.BL.Tests.Boards;

[TestFixture]
public sealed class BewegungsformTests
{
    private const string Aufgabe = "94000000-0000-4000-8000-000000000062";

    [TestCase("", 0)]
    [TestCase(", \"index\": null", 0)]
    [TestCase(", \"index\": 0", 0)]
    [TestCase(", \"index\": 1", 1)]
    [TestCase(", \"index\": 2147483647", int.MaxValue)]
    public void Wenn_der_Index_ganzzahlig_oder_nicht_gesetzt_ist_dann_ist_der_Zug_gueltig(string zusatz, int index)
    {
        using var dokument = JsonDocument.Parse("{\"aufgabe\":\"" + Aufgabe + "\",\"spalte\":17" + zusatz + "}");
        var (anfrage, grund) = Bewegungsform.Pruefe(dokument.RootElement);
        Assert.That(grund, Is.Null);
        Assert.That(anfrage, Is.EqualTo(new Bewegungsanfrage(Guid.Parse(Aufgabe), 17, index)));
    }

    [TestCase("-1")]
    [TestCase("1.5")]
    [TestCase("\"1\"")]
    [TestCase("2147483648")]
    public void Wenn_der_Index_ungueltig_ist_dann_wird_keine_Bewegungsanfrage_erstellt(string index)
    {
        using var dokument = JsonDocument.Parse("{\"aufgabe\":\"" + Aufgabe + "\",\"spalte\":17,\"index\":" + index + "}");
        var (anfrage, grund) = Bewegungsform.Pruefe(dokument.RootElement);
        Assert.That(anfrage, Is.Null);
        Assert.That(grund, Is.EqualTo("index.ungueltig"));
    }

    [TestCase("{\"spalte\":17}", "aufgabe.ungueltig")]
    [TestCase("{\"aufgabe\":\"nein\",\"spalte\":17}", "aufgabe.ungueltig")]
    [TestCase("{\"aufgabe\":\"\\ud83d\",\"spalte\":17}", "aufgabe.ungueltig")]
    [TestCase("{\"aufgabe\":\"" + Aufgabe + "\"}", "spalte.ungueltig")]
    [TestCase("{\"aufgabe\":\"" + Aufgabe + "\",\"spalte\":1.5}", "spalte.ungueltig")]
    [TestCase("[]", "anfrage.ungueltig")]
    public void Wenn_Aufgabe_oder_Spalte_ungueltig_sind_dann_benennt_die_Abweisung_das_Feld(string roh, string erwartet)
    {
        using var dokument = JsonDocument.Parse(roh);
        var (anfrage, grund) = Bewegungsform.Pruefe(dokument.RootElement);
        Assert.That(anfrage, Is.Null);
        Assert.That(grund, Is.EqualTo(erwartet));
    }
}
