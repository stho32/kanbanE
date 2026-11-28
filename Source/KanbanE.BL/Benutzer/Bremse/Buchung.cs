namespace KanbanE.BL.Benutzer.Bremse;

public sealed class Buchung
{
    private readonly Fehlversuchsbremse _bremse;
    private readonly Zaehlschluessel _schluessel;

    internal Buchung(Fehlversuchsbremse bremse, Zaehlschluessel schluessel, int fehlversuche)
    {
        _bremse = bremse;
        _schluessel = schluessel;
        Fehlversuche = fehlversuche;
    }

    public int Fehlversuche { get; }

    public TimeSpan? WartezeitNachFehlversuch => Wartezeit.Nach(Fehlversuche);

    public void Erfolg()
    {
        _bremse.LoescheEintrag(_schluessel);
    }

    public void Zuruecknehmen()
    {
        _bremse.NimmEineBuchungZurueck(_schluessel);
    }
}
