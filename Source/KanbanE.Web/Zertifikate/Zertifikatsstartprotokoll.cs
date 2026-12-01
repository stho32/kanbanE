using KanbanE.BL.Zertifikate;
using Serilog;

namespace KanbanE.Web.Zertifikate;

internal static class Zertifikatsstartprotokoll
{
    internal static void Schreibe(string ordner, Ausstellart art, Zertifikatsprotokoll protokoll)
    {
        Log.Information(
            "zertifikate.bereit ordner={Ordner} ausgestellt={Ausgestellt} server_ablauf={Server_Ablauf} restlaufzeit_tage={Restlaufzeit_Tage} ca_ablauf={Ca_Ablauf}",
            ordner, art, protokoll.ServerAblauf, protokoll.RestlaufzeitTage, protokoll.CaAblauf);
        SchreibeErneuerung(protokoll.Erneuerung);
        if (protokoll.CaRestlaufzeitWarnung is { } restlaufzeit)
        {
            Log.Warning("zertifikate.ca-laeuft-ab ca_ablauf={Ca_Ablauf} restlaufzeit_tage={Restlaufzeit_Tage}",
                protokoll.CaAblauf, restlaufzeit);
        }
    }

    private static void SchreibeErneuerung(Zertifikatsprotokoll.Erneuerungsmeldung? erneuerung)
    {
        if (erneuerung is null)
        {
            return;
        }

        var protokoll = Log.Logger;
        if (erneuerung.AlterAblauf is not null)
        {
            protokoll = protokoll.ForContext("alter_ablauf", erneuerung.AlterAblauf);
        }

        protokoll.Information("zertifikate.erneuert grund={Grund} neuer_ablauf={Neuer_Ablauf} san_anzahl={San_Anzahl}",
            erneuerung.Grund, erneuerung.NeuerAblauf, erneuerung.SanAnzahl);
    }
}
