using KanbanE.BL.Benutzer.Anmelden;

namespace KanbanE.BL.Benutzer.Aendern;

public sealed record Passwortaenderungsergebnis(
    Passwortaenderungsausgang Ausgang,
    int BeendeteSitzungen = 0,
    TimeSpan? Wartezeit = null,
    BegonneneWartezeit? Begonnen = null);
