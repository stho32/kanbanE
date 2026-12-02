namespace KanbanE.BL.Benutzer.Bremse;

public sealed class Fehlversuchsbremse
{
    private static readonly TimeSpan AbstandDesAufraeumens = TimeSpan.FromMinutes(1);

    private readonly TimeProvider _uhr;
    private readonly Dictionary<Zaehlschluessel, Eintrag> _eintraege = [];
    private readonly Lock _sperre = new();
    private DateTimeOffset _zuletztAufgeraeumt;

    public Fehlversuchsbremse(TimeProvider uhr)
    {
        _uhr = uhr;
        _zuletztAufgeraeumt = uhr.GetUtcNow();
    }

    internal int AnzahlEintraege
    {
        get
        {
            lock (_sperre)
            {
                return _eintraege.Count;
            }
        }
    }

    public Bremsentscheid Buche(Zaehlschluessel schluessel)
    {
        lock (_sperre)
        {
            var jetzt = _uhr.GetUtcNow();
            RaeumAufWennEineMinuteVergangenIst(jetzt);
            var bisher = LiesLebendenEintrag(schluessel, jetzt);
            var restDerWartezeit = RestDerWartezeit(bisher, jetzt);
            if (restDerWartezeit is not null)
            {
                return Bremsentscheid.Gesperrt(restDerWartezeit.Value);
            }

            var fehlversuche = (bisher?.Fehlversuche ?? 0) + 1;
            var gebucht = new Eintrag(fehlversuche, jetzt);
            _eintraege[schluessel] = gebucht;
            return Bremsentscheid.Gebucht(new Buchung(this, schluessel, fehlversuche, bisher, gebucht));
        }
    }

    // Ein neu gesetztes Passwort beendet die Sperre (R00036): die Fehlversuche galten dem alten.
    public void SetzeZurueck(Zaehlschluessel schluessel)
    {
        LoescheEintrag(schluessel);
    }

    internal void LoescheEintrag(Zaehlschluessel schluessel)
    {
        lock (_sperre)
        {
            _eintraege.Remove(schluessel);
        }
    }

    internal void NimmEineBuchungZurueck(Zaehlschluessel schluessel, Eintrag? vorher, Eintrag gebucht)
    {
        lock (_sperre)
        {
            var hatEinenEintrag = _eintraege.TryGetValue(schluessel, out var eintrag);
            if (!hatEinenEintrag)
            {
                return;
            }

            var istNochDieEigeneBuchung = eintrag == gebucht;
            if (istNochDieEigeneBuchung)
            {
                StelleWiederHer(schluessel, vorher);
                return;
            }

            var bleibtEtwasUebrig = eintrag!.Fehlversuche > 1;
            if (bleibtEtwasUebrig)
            {
                _eintraege[schluessel] = eintrag with { Fehlversuche = eintrag.Fehlversuche - 1 };
                return;
            }

            _eintraege.Remove(schluessel);
        }
    }

    private void StelleWiederHer(Zaehlschluessel schluessel, Eintrag? vorher)
    {
        if (vorher is null)
        {
            _eintraege.Remove(schluessel);
            return;
        }

        _eintraege[schluessel] = vorher;
    }

    private Eintrag? LiesLebendenEintrag(Zaehlschluessel schluessel, DateTimeOffset jetzt)
    {
        var hatEinenEintrag = _eintraege.TryGetValue(schluessel, out var eintrag);
        if (!hatEinenEintrag)
        {
            return null;
        }

        if (IstVergessen(eintrag!, jetzt))
        {
            _eintraege.Remove(schluessel);
            return null;
        }

        return eintrag;
    }

    private static TimeSpan? RestDerWartezeit(Eintrag? eintrag, DateTimeOffset jetzt)
    {
        if (eintrag is null)
        {
            return null;
        }

        var wartezeit = Wartezeit.Nach(eintrag.Fehlversuche);
        if (wartezeit is null)
        {
            return null;
        }

        var rest = eintrag.LetzteBuchung + wartezeit.Value - jetzt;
        if (rest <= TimeSpan.Zero)
        {
            return null;
        }

        return rest;
    }

    private void RaeumAufWennEineMinuteVergangenIst(DateTimeOffset jetzt)
    {
        var istZuFrueh = jetzt - _zuletztAufgeraeumt < AbstandDesAufraeumens;
        if (istZuFrueh)
        {
            return;
        }

        _zuletztAufgeraeumt = jetzt;
        var vergessene = _eintraege.Where(paar => IstVergessen(paar.Value, jetzt)).Select(paar => paar.Key).ToList();
        foreach (var schluessel in vergessene)
        {
            _eintraege.Remove(schluessel);
        }
    }

    private static bool IstVergessen(Eintrag eintrag, DateTimeOffset jetzt)
    {
        return jetzt >= eintrag.LetzteBuchung + Wartezeit.Vergessensfrist(eintrag.Fehlversuche);
    }

    internal sealed record Eintrag(int Fehlversuche, DateTimeOffset LetzteBuchung);
}
