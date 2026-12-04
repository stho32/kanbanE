namespace KanbanE.BL.Aufgaben.Teilaufgaben;

// Der gelesene Körper einer Anlage: die Kennung vom Client (fehlt: der Server vergibt eine) und der rohe, noch ungeprüfte Text.
public sealed record Teilaufgabenanlage(Teilaufgabenkennung? Kennung, string? Text);
