using System.Net;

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
