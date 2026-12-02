using System.Globalization;

namespace KanbanE.BL.Boards.Rechte.Verwaltung;

// Administratoren zuerst, dann nach Name, bei gleichem Namen nach Kürzel.
internal static class Rechteordnung
{
    private static readonly CompareInfo Namensvergleich = CultureInfo.InvariantCulture.CompareInfo;

    public static Rechteintrag[] Ordne(IEnumerable<Rechteintrag> eintraege)
    {
        var geordnet = eintraege.ToArray();
        Array.Sort(geordnet, Vergleiche);
        return geordnet;
    }

    private static int Vergleiche(Rechteintrag links, Rechteintrag rechts)
    {
        var linksIstAdministrator = links.Stufe == Boardstufe.Administrator;
        var rechtsIstAdministrator = rechts.Stufe == Boardstufe.Administrator;
        if (linksIstAdministrator != rechtsIstAdministrator)
        {
            return rechtsIstAdministrator.CompareTo(linksIstAdministrator);
        }

        var nachName = Namensvergleich.Compare(links.Name, rechts.Name, CompareOptions.IgnoreCase);
        if (nachName != 0)
        {
            return nachName;
        }

        return string.CompareOrdinal(links.Kuerzel, rechts.Kuerzel);
    }
}
