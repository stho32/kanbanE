namespace KanbanE.AcceptanceTests.Treiber;

internal static class BrowserLesefrist
{
    private const float ZeichnenInMillisekunden = 5_000;

    // aufgabe-fenster.js und board-sicht.js erlauben 15 s für das Lesen;
    // klassen.js nutzt die Standardfrist von seite.frage (10 s).
    public const float AufgabeUndBoardInMillisekunden = 15_000 + ZeichnenInMillisekunden;
    public const float KlassenlisteInMillisekunden = 10_000 + ZeichnenInMillisekunden;
}
