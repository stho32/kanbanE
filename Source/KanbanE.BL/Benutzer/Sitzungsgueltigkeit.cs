namespace KanbanE.BL.Benutzer;

public static class Sitzungsgueltigkeit
{
    private static readonly TimeSpan Vermerkabstand = TimeSpan.FromMinutes(5);

    public static bool IstGueltig(GespeicherteSitzung sitzung, DateTimeOffset jetzt)
    {
        var istVorDemAblauf = jetzt < sitzung.Ablauf;
        var istVorDemLeerlaufende = jetzt < sitzung.ZuletztGesehen + Sitzungswert.Leerlauf;
        return istVorDemAblauf && istVorDemLeerlaufende;
    }

    public static bool IstZuletztGesehenZuVermerken(GespeicherteSitzung sitzung, DateTimeOffset jetzt)
    {
        return jetzt - sitzung.ZuletztGesehen >= Vermerkabstand;
    }
}
