namespace KanbanE.BL.Aufgaben.Aendern;

// Je geändertem Feld alter und neuer Wert; ein nicht gesendetes oder gleich gebliebenes Feld ist null. Die Klasse per Id (ADR-0049).
internal sealed record Feldaenderungen(Feldwechsel<string>? Titel, Feldwechsel<int?>? Klasse, Feldwechsel<Labelliste>? Labels, Feldwechsel<DateOnly?>? Faellig,
    Aufgabenbeschreibung? Beschreibung)
{
    public bool SindLeer => Titel is null && Klasse is null && Labels is null && Faellig is null && Beschreibung is null;
}

internal sealed record Feldwechsel<T>(T Alt, T Neu);

// Die Klasse, die eine Änderung setzen will: KlasseId null heißt „entfernen“.
internal sealed record Klassenziel(int? KlasseId);
