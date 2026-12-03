namespace KanbanE.AcceptanceTests.Testsprache.Api;

// Art eines Zeichenkettenfelds im Körper (ADR-0052): einzeilig trägt die Einzeilerregel (Repository als Verweis die Zeichenklasse, R00061).
internal enum Feldart
{
    Einzeilig,
    Mehrzeilig,
    Geheim,
    Form
}
