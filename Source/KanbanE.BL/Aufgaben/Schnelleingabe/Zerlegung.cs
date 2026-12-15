namespace KanbanE.BL.Aufgaben.Schnelleingabe;

// Was ein Wort der Zerlegung sein könnte; über die Existenz entscheidet erst die Auflösung. `Unlesbar` sieht wie ein Schlüsselwort aus, hat aber keine
// gültige Form (`class:BUG`, `label:`) und bleibt Text, den die Vorschau nennt; `Text` ist ein gewöhnliches Wort (auch ein mit Rückstrich ausdrücklich zu Text gemachtes).
internal enum Wortart
{
    Text,
    Unlesbar,
    Person,
    Klasse,
    Label,
    Faelligkeit,
    Herkunft
}

// `Anzeige` ist der Text, der im Titel bleibt, wenn das Wort nicht gedeutet wird (ohne den Rückstrich eines Escapes); `Wert` das, was gedeutet würde
// (Kürzel, Schlüssel, Labeltext, Datumswort oder `kuerzel:verweis`); `Vorlauf` der Leerraum vor dem Wort im Rohtext.
internal sealed record Wort(Wortart Art, string Wert, string Anzeige, string Vorlauf);

// Ein Fehler, der schon vor jeder Abfrage feststeht (Kandidatengrenze, Entscheidung E-1): mehr als 20 verschiedene Kandidaten einer Art.
internal sealed record Bildfehler(string Feld, string Code, IReadOnlyList<string>? Kuerzel = null);

internal sealed record Zerlegung(IReadOnlyList<Wort> Woerter, IReadOnlyList<Bildfehler> Kandidatenfehler)
{
    public IReadOnlyList<string> Personen => Distinct(Wortart.Person);

    public IReadOnlyList<string> Herkunftswoerter => Distinct(Wortart.Herkunft);

    // Höchstens die ersten 20 verschiedenen Schlüssel kommen in die Mengenabfrage; weitere bleiben Text.
    public IReadOnlyList<string> Klassenschluessel => Distinct(Wortart.Klasse).Take(Schnelleingabezerlegung.HoechstensJeArt).ToArray();

    private List<string> Distinct(Wortart art) => Woerter.Where(wort => wort.Art == art).Select(wort => wort.Wert).Distinct(StringComparer.Ordinal).ToList();
}
