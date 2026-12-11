namespace KanbanE.BL.Benutzer.Handelnde;

public static class Wercodes
{
    public const string Ungueltig = "wer.ungueltig";
    public const string Unbekannt = "wer.unbekannt";
    public const string KeineVertretung = "wer.keine-vertretung";
    public const string Stillgelegt = "wer.stillgelegt";
    public const string Umbenannt = "wer.umbenannt";

    public static IReadOnlyList<string> Alle { get; } = [Ungueltig, Unbekannt, KeineVertretung, Stillgelegt, Umbenannt];
}
