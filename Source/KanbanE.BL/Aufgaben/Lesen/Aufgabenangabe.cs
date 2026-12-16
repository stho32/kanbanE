using KanbanE.BL.Nummernkreise;

namespace KanbanE.BL.Aufgaben.Lesen;

// Die Aufgabe, die ein Leser einer Historie sieht (ADR-0111): Kennung immer; Nummer und Titel nur, wenn der Leser die Aufgabe heute sieht (Aufgabensichtbarkeit) — sonst fehlen beide gemeinsam.
// Die Nummer fehlt außerdem, wenn die Aufgabe keine hat oder ihr Kreis für den Leser nicht sichtbar ist (Kreissichtbarkeit).
public sealed record Aufgabenangabe(Guid Id, bool IstSichtbar, Aufgabennummer? Nummer, string? Titel);
