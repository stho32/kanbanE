namespace KanbanE.AcceptanceTests.Treiber;

internal sealed partial class Anmeldeseite
{
    internal Task OhneSegmenterStartenAsync() => _seite.AddInitScriptAsync("Intl.Segmenter = undefined;");

    internal Task<string?[]> ErsteSichtbareAsync(string[] namen) =>
        _seite.EvaluateAsync<string?[]>("namen => namen.map(name => window.kanbanE.fremdtext?.ersterSichtbarer(name) ?? null)", namen);
}
