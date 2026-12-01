using KanbanE.BL.Konfiguration;
using KanbanE.BL.Start;

namespace KanbanE.BL.Zertifikate;

public static class StammzertifikatAusgebenInteractor
{
    public static AusgegebenesStammzertifikat GibAus(string[] argumente, string datei)
    {
        var konfigurationspfad = ErmittleKonfigurationspfad(argumente);
        var ablage = Zertifikatsablage.NebenDerKonfiguration(konfigurationspfad);
        var stammzertifikat = Stammzertifikat.Lies(ablage);
        var ziel = Ausgabeziel.Pruefe(datei, ablage.Ordner);
        Stammzertifikatdatei.Schreibe(ziel, stammzertifikat);
        return new AusgegebenesStammzertifikat(ziel.Pfad, stammzertifikat.Fingerabdruck, stammzertifikat.Ablauf);
    }

    private static string ErmittleKonfigurationspfad(string[] argumente)
    {
        try
        {
            return new Konfigurationsdatei().Ermittle(argumente);
        }
        catch (Exception fehler) when (fehler is FormatException or ArgumentException or IOException or NotSupportedException)
        {
            throw new StartVerweigertException(Startcode.Konfiguration, "Stammzertifikat: Der Konfigurationspfad ist ungültig.", fehler);
        }
    }
}
