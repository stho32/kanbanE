namespace KanbanE.AcceptanceTests.Treiber;

internal sealed partial class Anmeldeseite
{
    internal SpaltenlisteImBrowser Spaltenliste(Spaltenlistenart liste) => new(_seite, Listenkennung(liste));

    internal static string[] Spaltenlistenkennungen => Enum.GetValues<Spaltenlistenart>().Select(Listenkennung).ToArray();

    private static string Listenkennung(Spaltenlistenart liste) => liste switch
    {
        Spaltenlistenart.Benutzer => ".personen-tabelle",
        Spaltenlistenart.Verlauf => "#benutzer-verlauf-tabelle",
        Spaltenlistenart.Rechte => "#rechte-liste",
        Spaltenlistenart.ApiKeys => "#keys-liste",
        _ => throw new ArgumentOutOfRangeException(nameof(liste))
    };
}

internal enum Spaltenlistenart
{
    Benutzer,
    Verlauf,
    Rechte,
    ApiKeys
}
