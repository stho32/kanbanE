namespace KanbanE.AcceptanceTests.Testsprache.Api;

// Art eines Zeichenkettenfelds im Körper (ADR-0052): einzeilig trägt ab I0208 die Einzeilerregel.
internal enum Feldart
{
    Einzeilig,
    Mehrzeilig,
    Geheim,
    Form
}
