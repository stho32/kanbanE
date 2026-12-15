using static KanbanE.AcceptanceTests.Testsprache.Eingeladener.Eingeladenenwelt;
using KanbanE.AcceptanceTests.Testsprache.Eingeladener;
using KanbanE.AcceptanceTests.Testsprache.Sichtbarkeit;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Superadmin;

internal sealed record Abweichung(string Weg, string Text);

internal sealed record Abtastergebnis(IReadOnlyList<Abweichung> Abweichungen, int Wege, int Ereignisse);

// Wer den Weg ruft: Name für die Meldung, der Aufruf selbst und die BenutzerId, die in jedem Ereignis des Aufrufs stehen muss.
internal sealed record Pruefling(string Name, Func<string, string, string?, Task<Apiantwort>> Ruf, int Handelnder);

// R00137 US-2 und US-3 (Angriffsmatrix I0093 S1, S2): jeder Schreibweg mit Wirkung „board“ oder „aufgabe“ aus GET /api/endpunkte, als Prüfling und als mi
// (Positivkontrolle im selben Lauf) auf je einem eigenen frischen Board gerufen; die Wege der Fälle sind die des Eingeladenen (I0089).
internal sealed class Schreibwegeabtastung(Superadminzugang sa)
{
    private const string SitzungErforderlich = "anmeldung.sitzung-erforderlich";
    private Eingeladenenwelt Welt => sa.Welt;

    public async Task<IReadOnlyList<Schreibweg>> BoardUndAufgabenwegeAsync()
    {
        var wege = (await EingeladenerSchreibtNie.LiesSchreibwegeAsync(Welt)).Where(weg => weg.Wirkung is "board" or "aufgabe").ToList();
        Assert.That(wege, Has.Count.GreaterThanOrEqualTo(40), "Untergrenze: die Beschreibung nennt mindestens 40 Board- und Aufgabenwege (24 + 16)");
        var ohneFall = wege.Where(weg => !Wegfaelle.Alle.ContainsKey(weg.Name)).Select(weg => weg.Name);
        Assert.That(ohneFall, Is.Empty, "diese Wege der Beschreibung haben keinen Fall in Wegfaelle");
        return wege;
    }

    // Der Nachtrag (Zeitpunkt vor dem Verlauf der Aufgabe) fragt das Nachtragsrecht, bevor er den Zeitpunkt prüft: wer es hat, bekommt 409 `zeitpunkt.vor-verlauf`,
    // wer es nicht hat, 403 `zeitpunkt.recht-fehlt`. Ein gelungener Nachtrag ließe sich hier nicht belegen (die Aufgabe ist eben erst angelegt); die Abweisung am
    // Zeitpunkt zeigt, dass `sa` am Recht vorbeikam.
    public async Task<IReadOnlyList<Abweichung>> PruefeNachtragAsync(Pruefling pruefling)
    {
        var ziel = await Welt.NeuesZielAsync();
        var vergleichsziel = await Welt.NeuesZielAsync();
        var koerper = Sichtbarkeitswelt.Koerper(new { text = "Nachtrag", zeitpunkt = "2026-12-01T10:00:00Z" });
        var alsPruefling = await pruefling.Ruf("POST", ziel.Aufgabenpfad + "/kommentare", koerper);
        var alsMi = await Welt.RufeAlsMiAsync("POST", vergleichsziel.Aufgabenpfad + "/kommentare", koerper);
        var bildMi = Antwortbild.Von(alsMi);
        var abweichungen = new List<Abweichung>();
        if (bildMi != new Antwortbild(409, "zeitpunkt.vor-verlauf"))
        {
            abweichungen.Add(new("POST /api/aufgaben/{guid}/kommentare (Nachtrag)", $"Positivkontrolle: mi bekommt {bildMi}, erwartet 409 zeitpunkt.vor-verlauf"));
        }

        var bildPruefling = Antwortbild.Von(alsPruefling);
        if (bildPruefling != bildMi)
        {
            abweichungen.Add(new("POST /api/aufgaben/{guid}/kommentare (Nachtrag)", $"{pruefling.Name} bekommt {bildPruefling}, mi bekommt {bildMi}"));
        }

        return abweichungen;
    }

    public async Task<Pruefling> SuperadminMitSitzungAsync() => new("sa mit Sitzung", sa.MitSitzungAsync, await sa.BenutzerIdAsync());

    public async Task<Pruefling> SuperadminMitKeyAsync() => new("sa mit Key", sa.MitKeyAsync, await sa.BenutzerIdAsync());

    public async Task<Pruefling> EingeladenerMitSitzungAsync() =>
        new("jb mit Sitzung", Welt.RufeAlsJbMitSitzungAsync, await Datenbankleser.BenutzerIdAsync(Welt.Verbindung, "jb"));

    // Sitzung: gleicher Status und gleicher benannter Grund wie mi mit Sitzung. Key: dasselbe an den Wegen, die Keys annehmen; an den übrigen 403 „Sitzung erforderlich“
    // mit unverändertem Fachstand.
    public async Task<Abtastergebnis> VergleicheAsync(Pruefling pruefling, bool alsKey)
    {
        var wege = await BoardUndAufgabenwegeAsync();
        var mi = await Datenbankleser.BenutzerIdAsync(Welt.Verbindung, "mi");
        var abweichungen = new List<Abweichung>();
        var ereignisse = 0;
        foreach (var weg in wege)
        {
            var verlangtSitzung = alsKey && weg.Zugangsgrenze == "sitzung";
            if (verlangtSitzung)
            {
                abweichungen.AddRange(await PruefeSitzungswegMitKeyAsync(pruefling, weg));
                continue;
            }

            var ziel = await Welt.NeuesZielAsync();
            var vergleichsziel = await Welt.NeuesZielAsync();
            var aufruf = Vereinzelt(await Wegfaelle.Alle[weg.Name](ziel), "p");
            var vergleichsaufruf = Vereinzelt(await Wegfaelle.Alle[weg.Name](vergleichsziel), "m");
            var marke = await sa.EreignismarkeAsync();
            var alsPruefling = await pruefling.Ruf(weg.Methode, aufruf.Pfad, aufruf.Koerper);
            var handelndePruefling = await sa.HandelndeSeitAsync(marke);
            marke = await sa.EreignismarkeAsync();
            var alsMi = await Welt.RufeAlsMiAsync(weg.Methode, vergleichsaufruf.Pfad, vergleichsaufruf.Koerper);
            var handelndeMi = await sa.HandelndeSeitAsync(marke);

            var bildMi = Antwortbild.Von(alsMi);
            if (!bildMi.IstGelungen)
            {
                abweichungen.Add(new(weg.Name, $"Positivkontrolle: mi (Administratorin) bekommt {bildMi}: {alsMi.Inhalt}"));
            }

            var bildPruefling = Antwortbild.Von(alsPruefling);
            if (bildPruefling != bildMi)
            {
                abweichungen.Add(new(weg.Name, $"{pruefling.Name} bekommt {bildPruefling}, mi bekommt {bildMi}"));
            }

            var fremderHandelnder = handelndePruefling.Any(handelnder => handelnder != pruefling.Handelnder);
            if (fremderHandelnder || handelndePruefling.Count != handelndeMi.Count || handelndeMi.Any(handelnder => handelnder != mi))
            {
                abweichungen.Add(new(weg.Name, $"Ereignisse: {pruefling.Name} schrieb {handelndePruefling.Count} (Handelnde {string.Join(",", handelndePruefling)}), mi schrieb {handelndeMi.Count}"));
            }

            ereignisse += handelndePruefling.Count;
        }

        return new Abtastergebnis(abweichungen, wege.Count, ereignisse);
    }

    // S2.3: kein Schreibweg mit Wirkung „instanz“ nimmt den Key des Superadmin an; Instanz und Rechte sind danach unverändert.
    public async Task<Abtastergebnis> PruefeInstanzwegeMitKeyAsync()
    {
        var wege = (await EingeladenerSchreibtNie.LiesSchreibwegeAsync(Welt)).Where(weg => weg.Wirkung == "instanz").ToList();
        Assert.That(wege, Has.Count.GreaterThanOrEqualTo(25), "Untergrenze: die Beschreibung nennt mindestens 25 Instanzwege");
        var abweichungen = new List<Abweichung>();
        foreach (var weg in wege)
        {
            var pfad = EingeladenerSchreibtNie.Beispielpfad(weg.Pfad);
            var koerper = EingeladenerSchreibtNie.KoerperDesInstanzwegs(weg.Name);
            var vorher = await Datenbankstand.LiesAsync(Welt.Verbindung);
            var antwort = await sa.MitKeyAsync(weg.Methode, pfad, koerper);
            var nachher = await Datenbankstand.LiesAsync(Welt.Verbindung);
            if (antwort.Status != 403)
            {
                abweichungen.Add(new(weg.Name, $"der Key des Superadmin bekommt {antwort.Status} statt 403: {antwort.Inhalt}"));
            }

            var verandert = vorher.Abweichungen(nachher);
            if (verandert.Count > 0)
            {
                abweichungen.Add(new(weg.Name, $"der Fachstand hat sich geändert ({string.Join(", ", verandert)})"));
            }
        }

        return new Abtastergebnis(abweichungen, wege.Count, 0);
    }

    // ADR-0101: Der Key als eigene Person darf Rechte ändern, die Liste liest weiterhin die Sitzung.
    public async Task PruefeRechteMitEigenemKeyAsync()
    {
        var ziel = await Welt.NeuesZielAsync();
        var pfad = RechteApi.Einzelweg(ziel.Slug, "jb");
        Assert.That(await StufenVonJbAsync(ziel.Slug), Is.EqualTo(new[] { "eingeladen" }));

        var erteilt = await sa.MitKeyAsync("PUT", pfad, RechteApi.Stufe("bearbeiten"));
        Assert.That(erteilt.Status, Is.EqualTo(200), erteilt.Inhalt);
        Assert.That(await StufenVonJbAsync(ziel.Slug), Is.EqualTo(new[] { "bearbeiten" }));

        var entzogen = await sa.MitKeyAsync("DELETE", pfad, null);
        Assert.That(entzogen.Status, Is.EqualTo(204), entzogen.Inhalt);
        Assert.That(await StufenVonJbAsync(ziel.Slug), Is.Empty);
    }

    private async Task<string[]> StufenVonJbAsync(string slug)
    {
        var liste = await sa.MitSitzungAsync("GET", RechteApi.Listenweg(slug), null);
        Assert.That(liste.Status, Is.EqualTo(200), liste.Inhalt);
        var rechteVonJb = RechteApi.Rechte(liste).Where(recht => recht["kuerzel"] == "jb");
        return rechteVonJb.Select(recht => recht["stufe"]).ToArray();
    }

    public async Task PruefeKeyanlageNurMitSitzungAsync()
    {
        // Der Fachstand spart dbo.ApiKey wegen des Nutzungsvermerks aus.
        const string zaehleKeys = """
            SELECT COUNT(*)
              FROM dbo.ApiKey;
            """;
        var vorher = await Datenbankstand.LiesAsync(Welt.Verbindung);
        var keys = await Datenbankleser.LiesIntAsync(Welt.Verbindung, zaehleKeys);

        var antwort = await sa.MitKeyAsync("POST", ApiKeyApi.Keys, Koerper(new { name = "zweiter-key" }));

        Assert.That(antwort.Status, Is.EqualTo(403));
        Assert.That(EingeladenerSchreibtNie.Fehlercode(antwort), Is.EqualTo(SitzungErforderlich));
        Assert.That(await Datenbankleser.LiesIntAsync(Welt.Verbindung, zaehleKeys), Is.EqualTo(keys));
        var nachher = await Datenbankstand.LiesAsync(Welt.Verbindung);
        Assert.That(vorher.Abweichungen(nachher), Is.Empty);
    }

    private async Task<IReadOnlyList<Abweichung>> PruefeSitzungswegMitKeyAsync(Pruefling pruefling, Schreibweg weg)
    {
        var ziel = await Welt.NeuesZielAsync();
        var aufruf = await Wegfaelle.Alle[weg.Name](ziel);
        var vorher = await Datenbankstand.LiesAsync(Welt.Verbindung);
        var antwort = await pruefling.Ruf(weg.Methode, aufruf.Pfad, aufruf.Koerper);
        var nachher = await Datenbankstand.LiesAsync(Welt.Verbindung);
        var abweichungen = new List<Abweichung>();
        var istRichtig = antwort.Status == 403 && EingeladenerSchreibtNie.Fehlercode(antwort) == SitzungErforderlich;
        if (!istRichtig)
        {
            abweichungen.Add(new(weg.Name, $"{pruefling.Name} bekommt {antwort.Status} {antwort.Inhalt}, erwartet 403 {SitzungErforderlich} (Weg nur mit Sitzung)"));
        }

        var verandert = vorher.Abweichungen(nachher);
        if (verandert.Count > 0)
        {
            abweichungen.Add(new(weg.Name, $"der Fachstand hat sich geändert ({string.Join(", ", verandert)})"));
        }

        return abweichungen;
    }

    // Zwei Aufrufe auf zwei Boards dürfen sich nicht an einem gleichen Titel stoßen: der Prüfling und mi bekommen je einen eigenen Text.
    private static Aufruf Vereinzelt(Aufruf aufruf, string akteur)
    {
        if (aufruf.Koerper is null)
        {
            return aufruf;
        }

        var koerper = aufruf.Koerper
            .Replace("\"Neuer Titel\"", $"\"Neuer Titel {akteur}\"", StringComparison.Ordinal)
            .Replace("\"Kopie\"", $"\"Kopie {akteur}\"", StringComparison.Ordinal);
        return aufruf with { Koerper = koerper };
    }
}
