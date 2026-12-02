using System.Text;
using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Boards.Rechte.Verwaltung;

namespace KanbanE.BL.Tests.Boards.Rechte;

[TestFixture]
public sealed class StufeneingabeTests
{
    [TestCase("""{"stufe":"eingeladen"}""", Boardstufe.Eingeladen)]
    [TestCase("""{"stufe":"bearbeiten"}""", Boardstufe.Bearbeiten)]
    [TestCase("""{"stufe":"administrator"}""", Boardstufe.Administrator)]
    [TestCase("""  {  "stufe" :  "eingeladen"  }  """, Boardstufe.Eingeladen)]
    [TestCase("""{"stufe":"eingeladen"}""", Boardstufe.Eingeladen)]
    [TestCase("""{"stufe":"bearbeiten"}""", Boardstufe.Bearbeiten)]
    public void Wenn_genau_eine_der_drei_Stufen_kommt_dann_gilt_sie(string koerper, Boardstufe erwartet)
    {
        var gelesen = Stufeneingabe.Lies(Encoding.UTF8.GetBytes(koerper));

        Assert.That(gelesen, Is.EqualTo(new Stufenlesung.StufeGelesen(erwartet)));
    }

    [TestCase("0")]
    [TestCase("1")]
    [TestCase("2")]
    [TestCase("3")]
    [TestCase("4")]
    [TestCase("-1")]
    [TestCase("1.0")]
    [TestCase("1e999999")]
    [TestCase("\"3\"")]
    [TestCase("\"1\"")]
    [TestCase("null")]
    [TestCase("true")]
    [TestCase("[]")]
    [TestCase("{}")]
    [TestCase("[\"administrator\"]")]
    [TestCase("{\"stufe\":\"administrator\"}")]
    [TestCase("\"Administrator\"")]
    [TestCase("\"ADMINISTRATOR\"")]
    [TestCase("\" eingeladen\"")]
    [TestCase("\"eingeladen \"")]
    [TestCase("\"eingeladen\\u0000\"")]
    [TestCase("\"\"")]
    [TestCase("\"Bearbeiten\"")]
    [TestCase("\"admin\"")]
    [TestCase("\"viewer\"")]
    [TestCase("\"eingeladen,administrator\"")]
    [TestCase("\"eingeladen\\nadministrator\"")]
    [TestCase("\"marke-stufe-87\"")]
    public void Wenn_die_Stufe_keine_der_drei_Zeichenketten_ist_dann_ist_sie_ungueltig(string wert)
    {
        var gelesen = Stufeneingabe.Lies(Encoding.UTF8.GetBytes("{\"stufe\":" + wert + "}"));

        Assert.That(gelesen, Is.EqualTo(new Stufenlesung.StufeAbgewiesen("stufe.ungueltig")));
    }

    [TestCase("")]
    [TestCase("   ")]
    [TestCase("{}")]
    [TestCase("null")]
    [TestCase("[]")]
    [TestCase("""[{"stufe":"eingeladen"}]""")]
    [TestCase("\"eingeladen\"")]
    [TestCase("5")]
    [TestCase("""{"Stufe":"eingeladen"}""")]
    [TestCase("""{"STUFE":"eingeladen"}""")]
    [TestCase("""{" stufe":"eingeladen"}""")]
    [TestCase("""{"stufe ":"eingeladen"}""")]
    [TestCase("""{"stufe":"eingeladen","kuerzel":"sa"}""")]
    [TestCase("""{"stufe":"eingeladen","benutzer":"sa"}""")]
    [TestCase("""{"stufe":"eingeladen","benutzerId":1}""")]
    [TestCase("""{"stufe":"eingeladen","boardId":2}""")]
    [TestCase("""{"stufe":"eingeladen","board":"marketing"}""")]
    [TestCase("""{"stufe":"eingeladen","seit":"2000-01-01"}""")]
    [TestCase("""{"stufe":"eingeladen","stufeSeit":"2000-01-01"}""")]
    [TestCase("""{"stufe":"eingeladen","vorher":null}""")]
    [TestCase("""{"stufe":"eingeladen","ich":true}""")]
    [TestCase("""{"stufe":"eingeladen","anmeldename":"sa"}""")]
    [TestCase("""{"stufe":"eingeladen","istSuperadmin":true}""")]
    [TestCase("""{"stufe":"eingeladen","grund":"benutzer-geloescht"}""")]
    [TestCase("""{"stufe":"eingeladen","__proto__":{"stufe":3}}""")]
    [TestCase("""{"$type":"x","stufe":"eingeladen"}""")]
    [TestCase("""{"stufe":"eingeladen","stufe":"administrator"}""")]
    [TestCase("""{"stufe":"administrator","stufe":"eingeladen"}""")]
    [TestCase("""{"stufe":"eingeladen","Stufe":"administrator"}""")]
    [TestCase("""{"stufe":"bearbeiten","stufe":"bearbeiten"}""")]
    [TestCase("""{"stufe":"bearbeiten","stufe":"bearbeiten"}""")]
    [TestCase("""{"stufe":"eingeladen"} {"stufe":"administrator"}""")]
    [TestCase("""{"stufe":"eingeladen"}garbage""")]
    [TestCase("""{"stufe":"eingeladen" """)]
    [TestCase("""{"stufe":/*x*/"eingeladen"}""")]
    [TestCase("""{"stufe":"eingeladen",}""")]
    [TestCase("""{'stufe':'eingeladen'}""")]
    [TestCase("{\"stufe\":\"ein\u0001geladen\"}")]
    [TestCase("""{"stufe":"\ud800"}""")]
    public void Wenn_der_Koerper_kein_Objekt_mit_genau_dem_Feld_stufe_ist_dann_ist_die_Anfrage_ungueltig(string koerper)
    {
        var gelesen = Stufeneingabe.Lies(Encoding.UTF8.GetBytes(koerper));

        Assert.That(gelesen, Is.EqualTo(new Stufenlesung.StufeAbgewiesen("anfrage.ungueltig")));
    }

    [Test]
    public void Wenn_der_Koerper_mit_BOM_ungueltigem_UTF8_oder_zu_tief_kommt_dann_ist_die_Anfrage_ungueltig()
    {
        var mitBom = new byte[] { 0xEF, 0xBB, 0xBF }.Concat(Encoding.UTF8.GetBytes("""{"stufe":"eingeladen"}""")).ToArray();
        var ungueltigesUtf8 = Encoding.UTF8.GetBytes("""{"stufe":"eingeladen"}""").Concat(new byte[] { 0xFF }).ToArray();
        var zuTief = Encoding.UTF8.GetBytes("{\"stufe\":" + new string('[', 1000) + new string(']', 1000) + "}");
        var ungueltigInDerZeichenkette = Encoding.UTF8.GetBytes("{\"stufe\":\"ein").Concat(new byte[] { 0xFF }).Concat(Encoding.UTF8.GetBytes("\"}")).ToArray();

        Assert.That(Stufeneingabe.Lies(mitBom), Is.EqualTo(new Stufenlesung.StufeAbgewiesen("anfrage.ungueltig")), "BOM");
        Assert.That(Stufeneingabe.Lies(ungueltigesUtf8), Is.EqualTo(new Stufenlesung.StufeAbgewiesen("anfrage.ungueltig")), "UTF-8 hinten");
        Assert.That(Stufeneingabe.Lies(zuTief), Is.EqualTo(new Stufenlesung.StufeAbgewiesen("anfrage.ungueltig")), "Tiefe 1000");
        Assert.That(Stufeneingabe.Lies(ungueltigInDerZeichenkette), Is.EqualTo(new Stufenlesung.StufeAbgewiesen("anfrage.ungueltig")), "UTF-8 in der Stufe");
    }

    [Test]
    public void Wenn_der_Koerper_auf_1024_Byte_gepolstert_ist_dann_bleibt_die_Stufe_lesbar()
    {
        var kern = """{"stufe":"eingeladen"}""";
        var gepolstert = kern[..^1] + new string(' ', 1024 - kern.Length) + "}";

        Assert.That(Encoding.UTF8.GetByteCount(gepolstert), Is.EqualTo(1024));
        Assert.That(Stufeneingabe.Lies(Encoding.UTF8.GetBytes(gepolstert)), Is.EqualTo(new Stufenlesung.StufeGelesen(Boardstufe.Eingeladen)));
    }
}
