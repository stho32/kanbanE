namespace KanbanE.BL.Datenzugriff;

// Wirft, wenn die Datenbank nicht benutzbar ist; die Ausnahme dient nur dem Protokoll (Typname, nie Text).
internal interface IDatenbankpruefung
{
    Task PruefeAsync(CancellationToken ct);
}
