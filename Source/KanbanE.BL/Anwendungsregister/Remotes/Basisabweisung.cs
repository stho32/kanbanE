namespace KanbanE.BL.Anwendungsregister.Remotes;

// Die zwei Gründe, aus denen eine Basis abgewiesen wird, und der Satz zu den Zugangsdaten: in der API und in der Maske gleich, ohne den Wert
// (R00056 K3). Zugangsdaten und Form bleiben getrennte Sätze; beide werden nie gemischt.
public static class Basisabweisung
{
    public const string Zugangsdaten = "remote.basis-zugangsdaten";
    public const string Ungueltig = "remote.basis-ungueltig";
    public const string ZugangsdatenMeldung = "Diese Adresse enthält Zugangsdaten. kanbanE speichert keine Passwörter oder Token; Agenten verwenden ihre eigenen Schlüssel. Trage die Adresse ohne Passwort oder Token ein.";
}
