using KanbanE.BL.Vorlieben;

namespace KanbanE.Web.Vorlieben;

// Der vollständige Satz der Vorlieben eines Benutzers, so wie ihn `PATCH /api/wer/vorlieben` und `GET /api/wer` (Feld `vorlieben`) nennen: `thema` und `tastenkuerzel`.
internal sealed record Vorliebenantwort(string Thema, bool Tastenkuerzel)
{
    public static Vorliebenantwort Aus(Anzeigevorlieben satz) => new(Themaregel.AlsWort(satz.Thema), satz.Tastenkuerzel);
}
