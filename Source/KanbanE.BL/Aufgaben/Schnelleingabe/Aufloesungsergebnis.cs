namespace KanbanE.BL.Aufgaben.Schnelleingabe;

internal sealed record Kuerzeltreffer(string Kuerzel, int PersonId, string Name, bool IstStillgelegt);

internal sealed record ErkannteKlasse(int KlasseId, string Schluessel, string Bezeichnung, string Farbe);

internal sealed record ErkannteHerkunft(string Anwendung, int AnwendungId, string Verweis);

// Was die Mengenabfragen der Auflösung geantwortet haben: je Kürzel oder Schlüssel ein Treffer, was fehlt, ist unbekannt. Ein Nachschlag ohne Abfrage ist leer.
internal sealed record Nachschlag(IReadOnlyDictionary<string, Kuerzeltreffer> Personen, IReadOnlyDictionary<string, ErkannteKlasse> Klassen,
    IReadOnlyDictionary<string, int> Anwendungen)
{
    public static readonly Nachschlag Leer = new(new Dictionary<string, Kuerzeltreffer>(), new Dictionary<string, ErkannteKlasse>(), new Dictionary<string, int>());
}

// Das Bild eines Rohtexts nach der Auflösung (ADR-0104 Entscheidung 2): was erkannt wurde, was Text blieb und was ein Fehler ist.
internal sealed record Schnelleingabebild(string Resttitel, IReadOnlyList<Kuerzeltreffer> Zustaendige, ErkannteKlasse? Klasse, IReadOnlyList<string> Labels,
    DateOnly? Faellig, IReadOnlyList<ErkannteHerkunft> Herkunft, IReadOnlyList<string> Text, IReadOnlyList<Bildfehler> Fehler)
{
    // Das Bild einer Anlage ohne Wörter: nichts erkannt, nichts als Text, kein Fehler.
    public static readonly Schnelleingabebild OhneWoerter = new(string.Empty, [], null, [], null, [], [], []);
}
