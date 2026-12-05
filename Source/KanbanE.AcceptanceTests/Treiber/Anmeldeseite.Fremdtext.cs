namespace KanbanE.AcceptanceTests.Treiber;

internal sealed partial class Anmeldeseite
{
    internal Task OhneSegmenterStartenAsync() => _seite.AddInitScriptAsync("Intl.Segmenter = undefined;");

    internal Task<string?[]> ErsteSichtbareAsync(string[] namen) =>
        _seite.EvaluateAsync<string?[]>("namen => namen.map(name => window.kanbanE.fremdtext?.ersterSichtbarer(name) ?? null)", namen);

    // Liest die zur Laufzeit wirksame Füllzeichenmenge über das öffentliche Prädikat, ohne dem Modul eine Schnittstelle hinzuzufügen.
    internal Task<int[]> WirksameFuellzeichenAsync() =>
        _seite.EvaluateAsync<int[]>(
            """
            () => {
              const gefunden = [];
              for (let codepunkt = 0; codepunkt <= 0x10FFFF; codepunkt++) {
                if (window.kanbanE.fremdtext.istFuellzeichen(String.fromCodePoint(codepunkt))) {
                  gefunden.push(codepunkt);
                }
              }

              return gefunden;
            }
            """);
}
