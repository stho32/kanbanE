using System.Net;
using KanbanE.BL.Zertifikate;

namespace KanbanE.BL.IntegrationTests.Zertifikate;

internal sealed class GestellteNetzwerkschnittstellen : INetzwerkschnittstellen
{
    private readonly string[] _aufwaertsGerichteteAdressen;

    public GestellteNetzwerkschnittstellen(params string[] aufwaertsGerichteteAdressen)
    {
        _aufwaertsGerichteteAdressen = aufwaertsGerichteteAdressen;
    }

    public Schnittstellenadressen LiesAdressen()
    {
        return new Schnittstellenadressen(_aufwaertsGerichteteAdressen.Select(adresse => new Schnittstellenadresse(IPAddress.Parse(adresse), true)));
    }
}
