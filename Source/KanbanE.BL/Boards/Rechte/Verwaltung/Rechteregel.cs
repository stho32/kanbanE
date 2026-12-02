namespace KanbanE.BL.Boards.Rechte.Verwaltung;

// Reihenfolge der Abweisungen unter der Sperre: Board vor Aufrufer vor Ziel vor Superadmin vor letzter Administrator.
internal static class Rechteregel
{
    public static Rechteentscheidung EntscheideSetzen(Rechtelage lage, Boardstufe gewuenscht)
    {
        var zugang = PruefeZugangUndZiel(lage);
        if (zugang is Rechteentscheidung abgewiesen)
        {
            return abgewiesen;
        }

        if (lage.ZeileDesZiels is null)
        {
            return Rechteentscheidung.Vergeben;
        }

        var bleibtGleich = lage.ZeileDesZiels.Stufe == gewuenscht;
        if (bleibtGleich)
        {
            return Rechteentscheidung.Unveraendert;
        }

        var verliertDerLetzteSeinRecht = IstLetzterAdministrator(lage) && gewuenscht != Boardstufe.Administrator;
        if (verliertDerLetzteSeinRecht)
        {
            return Rechteentscheidung.LetzterAdministrator;
        }

        return Rechteentscheidung.Aendern;
    }

    public static Rechteentscheidung EntscheideEntziehen(Rechtelage lage)
    {
        var zugang = PruefeZugangUndZiel(lage);
        if (zugang is Rechteentscheidung abgewiesen)
        {
            return abgewiesen;
        }

        if (lage.ZeileDesZiels is null)
        {
            return Rechteentscheidung.Unveraendert;
        }

        if (IstLetzterAdministrator(lage))
        {
            return Rechteentscheidung.LetzterAdministrator;
        }

        return Rechteentscheidung.Entziehen;
    }

    private static Rechteentscheidung? PruefeZugangUndZiel(Rechtelage lage)
    {
        var aufruferSiehtDasBoard = lage.AufruferIstSuperadmin || lage.ZeileDesAufrufers is not null;
        if (!lage.BoardBesteht || !aufruferSiehtDasBoard)
        {
            return Rechteentscheidung.BoardUnbekannt;
        }

        var aufruferVerwaltet = lage.AufruferIstSuperadmin || lage.ZeileDesAufrufers?.Stufe == Boardstufe.Administrator;
        if (!aufruferVerwaltet)
        {
            return Rechteentscheidung.KeinRecht;
        }

        if (lage.Ziel is null)
        {
            return Rechteentscheidung.ZielUnbekannt;
        }

        if (lage.Ziel.IstSuperadmin)
        {
            return Rechteentscheidung.Superadmin;
        }

        return null;
    }

    private static bool IstLetzterAdministrator(Rechtelage lage) =>
        lage.ZeileDesZiels?.Stufe == Boardstufe.Administrator && lage.Administratoren <= 1;
}
