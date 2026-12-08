using KanbanE.BL.Vorlieben;

namespace KanbanE.Web.Vorlieben;

// Der vollständige Satz der Vorlieben eines Benutzers, so wie ihn `PATCH /api/wer/vorlieben` und `GET /api/wer` (Feld `vorlieben`) nennen: genau `thema`.
internal sealed record Vorliebenantwort(string Thema)
{
    public static Vorliebenantwort Aus(Anzeigevorlieben satz) => new(Themaregel.AlsWort(satz.Thema));
}
