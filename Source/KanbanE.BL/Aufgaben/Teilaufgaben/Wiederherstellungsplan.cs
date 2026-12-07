using KanbanE.BL.Aufgaben.Lesen;

namespace KanbanE.BL.Aufgaben.Teilaufgaben;

// NeueAufgabeId: die Kennung der Aufgabe, zu der die Teilaufgabe ausgegliedert wurde (ADR-0056); mit ihr ist sie nicht wiederherstellbar.
internal sealed record Entfernungsspur(long Nr, Guid Id, string Text, bool Erledigt, int Version, Guid? Nach, Guid? NeueAufgabeId = null);

internal sealed record Einfuegung(Entfernungsspur Spur, string Text)
{
    public Teilaufgabeneintrag Eintrag => new(Spur.Id, Text, Spur.Erledigt, Spur.Version + 1);

    public Teilaufgabenereignis Ereignis => new("teilaufgabe.wiederhergestellt", null,
        new { teilaufgabeId = Spur.Id, text = Text, erledigt = Spur.Erledigt, version = Spur.Version + 1, nach = Spur.Nach });
}

internal sealed record Wiederherstellungsplan(IReadOnlyList<Einfuegung> Einfuegungen, IReadOnlyList<Guid> Reihenfolge,
    IReadOnlyList<Teilaufgabeneintrag> Ergebnis, Teilaufgabenausgang? Abweisung)
{
    public static Wiederherstellungsplan Plane(IReadOnlyList<Guid> kennungen, IReadOnlyList<Teilaufgabenzeile> bestand,
        IReadOnlyDictionary<Guid, Entfernungsspur> spuren, IReadOnlySet<Guid> anderswoVergeben)
    {
        var geordnet = bestand.OrderBy(zeile => zeile.Position).ToArray();
        var vorhandene = geordnet.ToDictionary(zeile => zeile.Eintrag.Id);
        var neue = kennungen.Where(id => !vorhandene.ContainsKey(id)).Distinct().ToArray();

        var hatNeueOhneEntfernung = neue.Any(id => !spuren.ContainsKey(id));
        if (hatNeueOhneEntfernung)
        {
            return Abgewiesen(Teilaufgabenausgang.TeilaufgabeNichtGefunden);
        }

        // Reihenfolge der Gründe (Angriffsmatrix I0229 E7): jede Kennung bekannt (404) vor ausgegliedert (409) vor vergeben (409) vor zu viele vor Text.
        var istEineAusgegliedert = neue.Any(id => spuren[id].NeueAufgabeId is not null);
        if (istEineAusgegliedert)
        {
            return Abgewiesen(Teilaufgabenausgang.Ausgegliedert);
        }

        var istEineAnderswoVergeben = neue.Any(anderswoVergeben.Contains);
        if (istEineAnderswoVergeben)
        {
            return Abgewiesen(Teilaufgabenausgang.KennungVergeben);
        }

        var istZuViel = geordnet.Length + neue.Length > Teilaufgabentransaktion.HoechstensTeilaufgaben;
        if (istZuViel)
        {
            return Abgewiesen(Teilaufgabenausgang.ZuViele);
        }

        var einfuegungen = new List<Einfuegung>();
        foreach (var id in neue.OrderByDescending(id => spuren[id].Nr))
        {
            var spur = spuren[id];
            var text = Teilaufgabentextregel.Pruefe(spur.Text);
            if (text is null)
            {
                return Abgewiesen(Teilaufgabenausgang.TextUngueltig);
            }

            einfuegungen.Add(new Einfuegung(spur, text));
        }

        var reihenfolge = geordnet.Select(zeile => zeile.Eintrag.Id).ToList();
        Guid? ersteAmEnde = null;
        foreach (var einfuegung in einfuegungen)
        {
            var nach = einfuegung.Spur.Nach;
            var hatVorgaenger = nach is Guid vorgaenger && reihenfolge.Contains(vorgaenger);
            if (hatVorgaenger || nach is null)
            {
                reihenfolge.Insert(StelleHinter(reihenfolge, nach), einfuegung.Spur.Id);
                continue;
            }

            // Der Vorgänger steht nicht mehr in der Reihe: ans Ende, und weil absteigend eingefügt wird, vor die schon am Ende eingefügten (alte Reihenfolge).
            var stelle = ersteAmEnde is Guid erste ? reihenfolge.IndexOf(erste) : reihenfolge.Count;
            reihenfolge.Insert(stelle, einfuegung.Spur.Id);
            ersteAmEnde = einfuegung.Spur.Id;
        }

        var eintraege = geordnet.Select(zeile => zeile.Eintrag).Concat(einfuegungen.Select(einfuegung => einfuegung.Eintrag)).ToDictionary(eintrag => eintrag.Id);
        var genannt = kennungen.ToHashSet();
        var ergebnis = reihenfolge.Where(genannt.Contains).Select(id => eintraege[id]).ToArray();
        return new Wiederherstellungsplan(einfuegungen, reihenfolge, ergebnis, null);
    }

    // Hinter der Kennung `nach`; leer heißt an den Anfang.
    private static int StelleHinter(List<Guid> reihenfolge, Guid? nach)
    {
        if (nach is null)
        {
            return 0;
        }

        return reihenfolge.IndexOf(nach.Value) + 1;
    }

    private static Wiederherstellungsplan Abgewiesen(Teilaufgabenausgang ausgang) => new([], [], [], ausgang);
}
