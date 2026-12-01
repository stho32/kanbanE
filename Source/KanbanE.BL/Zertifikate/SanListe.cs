using System.Net;
using System.Security.Cryptography.X509Certificates;

namespace KanbanE.BL.Zertifikate;

public sealed class SanListe : IEquatable<SanListe>
{
    private readonly string[] _dnsNamen;
    private readonly string[] _ipAdressen;

    public SanListe(IEnumerable<string> dnsNamen, IEnumerable<IPAddress> ipAdressen)
    {
        _dnsNamen = SortiertOhneDoppelte(dnsNamen);
        _ipAdressen = SortiertOhneDoppelte(ipAdressen.Select(adresse => adresse.ToString()));
    }

    internal int Eintragsanzahl => _dnsNamen.Length + _ipAdressen.Length;

    public static SanListe AusZertifikat(X509Certificate2 zertifikat)
    {
        var erweiterung = zertifikat.Extensions.OfType<X509SubjectAlternativeNameExtension>().SingleOrDefault();
        if (erweiterung is null)
        {
            return new SanListe([], []);
        }

        return new SanListe(erweiterung.EnumerateDnsNames(), erweiterung.EnumerateIPAddresses());
    }

    public X509Extension AlsErweiterung()
    {
        var erweiterung = new SubjectAlternativeNameBuilder();
        foreach (var dnsName in _dnsNamen)
        {
            erweiterung.AddDnsName(dnsName);
        }

        foreach (var ipAdresse in _ipAdressen)
        {
            erweiterung.AddIpAddress(IPAddress.Parse(ipAdresse));
        }

        return erweiterung.Build(false);
    }

    public bool Equals(SanListe? andere)
    {
        return andere is not null && _dnsNamen.SequenceEqual(andere._dnsNamen) && _ipAdressen.SequenceEqual(andere._ipAdressen);
    }

    public override bool Equals(object? anderes)
    {
        return Equals(anderes as SanListe);
    }

    public override int GetHashCode()
    {
        return ToString().GetHashCode(StringComparison.Ordinal);
    }

    public override string ToString()
    {
        var eintraege = _dnsNamen.Select(name => $"DNS {name}").Concat(_ipAdressen.Select(adresse => $"IP {adresse}"));
        return string.Join(", ", eintraege);
    }

    private static string[] SortiertOhneDoppelte(IEnumerable<string> eintraege)
    {
        return new SortedSet<string>(eintraege, StringComparer.Ordinal).ToArray();
    }
}
