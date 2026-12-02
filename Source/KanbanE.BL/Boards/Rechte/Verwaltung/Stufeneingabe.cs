using System.Text.Json;
using System.Text.Unicode;

namespace KanbanE.BL.Boards.Rechte.Verwaltung;

// Der Körper trägt genau das Feld „stufe“: unbekannte und doppelte Felder lehnt der Leser selbst ab,
// denn JsonDocument nähme bei doppeltem Schlüssel stillschweigend den letzten.
public static class Stufeneingabe
{
    public const string AnfrageUngueltig = "anfrage.ungueltig";
    public const string StufeUngueltig = "stufe.ungueltig";
    private const string Feldname = "stufe";
    private const int HoechsteTiefe = 4;

    public static Stufenlesung Lies(byte[] koerper)
    {
        var istUtf8 = Utf8.IsValid(koerper);
        if (!istUtf8)
        {
            return new Stufenlesung.StufeAbgewiesen(AnfrageUngueltig);
        }

        try
        {
            return LiesObjekt(koerper);
        }
        catch (JsonException)
        {
            return new Stufenlesung.StufeAbgewiesen(AnfrageUngueltig);
        }
        catch (InvalidOperationException)
        {
            // Ein einzelnes Surrogat ("\ud800") ist kein gültiger Text.
            return new Stufenlesung.StufeAbgewiesen(AnfrageUngueltig);
        }
    }

    private static Stufenlesung LiesObjekt(byte[] koerper)
    {
        var leser = new Utf8JsonReader(koerper, new JsonReaderOptions { MaxDepth = HoechsteTiefe });
        var beginntMitObjekt = leser.Read() && leser.TokenType == JsonTokenType.StartObject;
        if (!beginntMitObjekt)
        {
            return new Stufenlesung.StufeAbgewiesen(AnfrageUngueltig);
        }

        Stufenlesung? stufe = null;
        while (leser.Read() && leser.TokenType == JsonTokenType.PropertyName)
        {
            var istDasErsteFeldStufe = leser.ValueTextEquals(Feldname) && stufe is null;
            if (!istDasErsteFeldStufe)
            {
                return new Stufenlesung.StufeAbgewiesen(AnfrageUngueltig);
            }

            leser.Read();
            stufe = LiesWert(ref leser);
        }

        var folgtNochEtwas = leser.Read();
        if (folgtNochEtwas || stufe is null)
        {
            return new Stufenlesung.StufeAbgewiesen(AnfrageUngueltig);
        }

        return stufe;
    }

    private static Stufenlesung LiesWert(ref Utf8JsonReader leser)
    {
        var istZeichenkette = leser.TokenType == JsonTokenType.String;
        if (!istZeichenkette)
        {
            leser.Skip();
            return new Stufenlesung.StufeAbgewiesen(StufeUngueltig);
        }

        var stufe = Stufenregel.Lies(leser.GetString());
        if (stufe is not Boardstufe gelesen)
        {
            return new Stufenlesung.StufeAbgewiesen(StufeUngueltig);
        }

        return new Stufenlesung.StufeGelesen(gelesen);
    }
}
