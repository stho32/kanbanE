namespace KanbanE.BL.Aufgaben.Teilaufgaben;

// Eine zu entfernende Zeile und die Kennung des nächsten Vorgängers, der nicht mit entfernt wird (ADR-0055, Änderung 1): die Stelle steht
// per Kennung im Ereigniswert, nie als Position (ADR-0049 Festlegung 5).
//
// Beim Ausgliedern (ADR-0056 Festlegung 5, B0936) trägt der Wert zusätzlich die Kennung der neuen Aufgabe; ohne sie bleibt er byte-gleich zu heute.
internal sealed record Entfernung(Teilaufgabenzeile Zeile, Guid? Nach, Guid? NeueAufgabeId = null)
{
    public Teilaufgabenereignis Ereignis
    {
        get
        {
            var eintrag = Zeile.Eintrag;
            if (NeueAufgabeId is Guid neueAufgabe)
            {
                return new Teilaufgabenereignis("teilaufgabe.entfernt",
                    new { teilaufgabeId = eintrag.Id, text = eintrag.Text, erledigt = eintrag.Erledigt, version = eintrag.Version, nach = Nach, neueAufgabeId = neueAufgabe }, null);
            }

            return new Teilaufgabenereignis("teilaufgabe.entfernt",
                new { teilaufgabeId = eintrag.Id, text = eintrag.Text, erledigt = eintrag.Erledigt, version = eintrag.Version, nach = Nach }, null);
        }
    }
}

// Was beim Entfernen einer Liste wirklich geschieht (R00089 K3, K4): die Zeilen in der Reihenfolge der Aufgabe, nicht der Anfrage; alle
// Kennungen werden vor jedem Stand geprüft (404 vor 409), und eine Abweisung nimmt die ganze Liste.
internal sealed record Entfernungsplan(IReadOnlyList<Entfernung> Entfernungen, Teilaufgabenausgang? Abweisung)
{
    public static Entfernungsplan Plane(IReadOnlyList<Teilaufgabenzeile> zeilen, IReadOnlyList<Entfernungswunsch> wuensche, Guid? neueAufgabeId = null)
    {
        var geordnet = zeilen.OrderBy(zeile => zeile.Position).ToArray();
        var wunschJeKennung = new Dictionary<Guid, Entfernungswunsch>();
        foreach (var wunsch in wuensche)
        {
            wunschJeKennung.TryAdd(wunsch.Kennung.Wert, wunsch);
        }

        var vorhanden = geordnet.Select(zeile => zeile.Eintrag.Id).ToHashSet();
        var istJedeKennungDa = wunschJeKennung.Keys.All(vorhanden.Contains);
        if (!istJedeKennungDa)
        {
            return Abgewiesen(Teilaufgabenausgang.TeilaufgabeNichtGefunden);
        }

        var istEinStandVeraltet = geordnet.Any(zeile => wunschJeKennung.TryGetValue(zeile.Eintrag.Id, out var wunsch)
            && wunsch.Version is int gelesen && gelesen != zeile.Eintrag.Version);
        if (istEinStandVeraltet)
        {
            return Abgewiesen(Teilaufgabenausgang.Veraltet);
        }

        var entfernungen = new List<Entfernung>();
        Guid? letzterBleibender = null;
        foreach (var zeile in geordnet)
        {
            var wirdEntfernt = wunschJeKennung.ContainsKey(zeile.Eintrag.Id);
            if (wirdEntfernt)
            {
                entfernungen.Add(new Entfernung(zeile, letzterBleibender, neueAufgabeId));
                continue;
            }

            letzterBleibender = zeile.Eintrag.Id;
        }

        return new Entfernungsplan(entfernungen, null);
    }

    private static Entfernungsplan Abgewiesen(Teilaufgabenausgang ausgang) => new([], ausgang);
}
