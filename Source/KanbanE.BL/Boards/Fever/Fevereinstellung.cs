namespace KanbanE.BL.Boards.Fever;

// Was für das Fever-Chart eines Boards gilt: die sieben Werte mit aufgelösten Vorgaben, dazu die Namen der Felder, die der Vorgabe folgen (Zone als eine Einheit). Puffer und Zieltermin
// ohne Wert sind leer. Gelesen wird nur über Boardfever.LiesAsync; ein Bericht speichert keine Kopie (ADR-0086 Entscheidung 4).
public sealed record Fevereinstellung(int? Puffer, int Perzentil, int Wochentage, Feverzone Gelb, Feverzone Rot, int AufloesungInTagen, DateOnly? Zieltermin, IReadOnlyList<string> Vorgabe)
{
    // Eine Zeile ohne Wahl oder ohne Zeile ergibt die Vorgaben; welche Felder ihnen folgen, steht in Vorgabe (in der Reihenfolge der Felder).
    internal static Fevereinstellung Aus(Feverzeile zeile)
    {
        List<string> vorgabe = [];
        if (zeile.Perzentil is null)
        {
            vorgabe.Add(Feverfelder.Perzentil);
        }

        if (zeile.Wochentage is null)
        {
            vorgabe.Add(Feverfelder.Wochentage);
        }

        if (zeile.Gelb is null)
        {
            vorgabe.Add(Feverfelder.Gelb);
        }

        if (zeile.Rot is null)
        {
            vorgabe.Add(Feverfelder.Rot);
        }

        if (zeile.Aufloesung is null)
        {
            vorgabe.Add(Feverfelder.Aufloesung);
        }

        return new Fevereinstellung(zeile.Puffer, zeile.Perzentil ?? Feverstandard.Perzentil, zeile.Wochentage ?? Feverstandard.Wochentage, zeile.WirksamesGelb, zeile.WirksamesRot,
            zeile.Aufloesung ?? Feverstandard.AufloesungInTagen, zeile.Zieltermin, vorgabe);
    }
}
