using KanbanE.BL.Ereignisse.Nachtragen;

namespace KanbanE.BL.Aufgaben;

public sealed record Aufgabenanfrage(string? Titel, string? Board, IReadOnlyList<string>? Zustaendige, int? Spalte, Nachtragswunsch? Nachtrag = null,
    string? Schluessel = null, Anlagefelder? Felder = null);

// Die Felder, die beim Anlegen mitkommen (I0095): Klasse als Schlüssel, Labels, Fälligkeit als JJJJ-MM-TT, Herkunft als `kürzel:verweis`, dazu das Flag der Schnelleingabe
// (ohne Flag bleibt der Titel wörtlich). `Lesefehler` trägt den Code eines Feldes falschen Typs; er wird erst nach dem Recht gemeldet (Recht vor Wert).
public sealed record Anlagefelder(string? Klasse = null, IReadOnlyList<string>? Labels = null, string? Faellig = null, IReadOnlyList<string>? Herkunft = null,
    bool Schnelleingabe = false, string? Lesefehler = null);
