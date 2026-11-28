using System.Net.NetworkInformation;

namespace KanbanE.BL.Zertifikate;

public sealed class Netzwerkschnittstellen : INetzwerkschnittstellen
{
    public Schnittstellenadressen LiesAdressen()
    {
        var adressen = new List<Schnittstellenadresse>();
        foreach (var schnittstelle in NetworkInterface.GetAllNetworkInterfaces())
        {
            var istAufwaerts = schnittstelle.OperationalStatus == OperationalStatus.Up;
            foreach (var eintrag in schnittstelle.GetIPProperties().UnicastAddresses)
            {
                adressen.Add(new Schnittstellenadresse(eintrag.Address, istAufwaerts));
            }
        }

        return new Schnittstellenadressen(adressen);
    }
}
