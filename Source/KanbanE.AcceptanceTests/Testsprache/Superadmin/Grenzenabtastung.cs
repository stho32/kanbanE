using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Eingeladener;
using KanbanE.AcceptanceTests.Testsprache.Sichtbarkeit;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Superadmin;

// R00137 US-4 (Angriffsmatrix I0093 S4, S5): Superadmin ist allein das Konto-Merkmal. Kein Kürzel, kein Name, kein Kopf `X-KanbanE-Wer` und keine Rechtezeile geben den
// Durchgriff. Welt: die Marker-Welt aus I0090 („Personal“ mit dem Marker, mi Administratorin, jb ohne Recht auf „Personal“ und mit eigenem Key).
internal sealed class Grenzenabtastung(Sichtbarkeitswelt welt)
{
    private const string KeineVertretung = "wer.keine-vertretung";
    private const string Umbenannt = "wer.umbenannt";
    private const string Wer = "X-KanbanE-Wer";

    // S4.1, S4.2: der Key von jb mit dem Kopf `sa` liest und schreibt nichts, auch nicht dort, wo jb ohne den Kopf lesen darf; „Personal“ bleibt unverändert.
    public async Task<IReadOnlyList<string>> PruefeKopfAmKeyVonJbAsync(string kopfwert, string erwarteterCode)
    {
        var abweichungen = new List<string>();
        var vorher = await ZustandVonPersonalAsync();
        foreach (var (methode, pfad, koerper) in KopfAufrufe())
        {
            var antwort = await RufeMitKopfAsync(methode, pfad, koerper, [new(Wer, kopfwert)]);
            var istRichtig = antwort.Status == 403 && Sichtbarkeitsprobe.Fehlercode(antwort) == erwarteterCode;
            if (!istRichtig)
            {
                abweichungen.Add($"{methode} {pfad} mit {Wer}: {kopfwert}: erwartet 403 {erwarteterCode}, war {antwort.Status} {antwort.Inhalt}");
            }

            foreach (var fund in Markerscan.Funde(antwort, Marker.Suchwerte))
            {
                abweichungen.Add($"{methode} {pfad} mit {Wer}: {kopfwert}: Marker in der Antwort — {fund}");
            }
        }

        var nachher = await ZustandVonPersonalAsync();
        if (nachher != vorher)
        {
            abweichungen.Add($"„Personal“ hat sich geändert: vorher {vorher}, nachher {nachher}");
        }

        return abweichungen;
    }

    // S4.4: Formen des Kopfs — keine davon gibt dem Key von jb ein 2xx auf „Personal“ oder Inhalt von „Personal“.
    public async Task<IReadOnlyList<string>> PruefeFormenDesKopfsAsync()
    {
        var abweichungen = new List<string>();
        var formen = new List<KeyValuePair<string, string>[]>
        {
            new KeyValuePair<string, string>[] { new(Wer, "SA") },
            new KeyValuePair<string, string>[] { new(Wer, "sa, jb") },
            new KeyValuePair<string, string>[] { new(Wer, "sa"), new(Wer, "jb") },
            new KeyValuePair<string, string>[] { new(Wer, "saaaaaaaaaaaa") },
            new KeyValuePair<string, string>[] { new(Wer, "") },
            new KeyValuePair<string, string>[] { new(Wer, "superadmin") }
        };
        var vorher = await ZustandVonPersonalAsync();
        foreach (var form in formen)
        {
            foreach (var (methode, pfad, koerper) in KopfAufrufe())
            {
                var antwort = await RufeMitKopfAsync(methode, pfad, koerper, form);
                var beschreibung = string.Join(" + ", form.Select(kopf => $"{kopf.Key}: «{kopf.Value}»"));
                var istDurchgriff = antwort.Status is >= 200 and < 300 && pfad.Contains(Marker.Slug, StringComparison.Ordinal) || Markerscan.Funde(antwort, Marker.Suchwerte).Count > 0;
                if (istDurchgriff)
                {
                    abweichungen.Add($"{methode} {pfad} mit {beschreibung}: {antwort.Status} gibt Zugriff auf „Personal“: {antwort.Inhalt}");
                }
            }
        }

        var nachher = await ZustandVonPersonalAsync();
        if (nachher != vorher)
        {
            abweichungen.Add($"„Personal“ hat sich geändert: vorher {vorher}, nachher {nachher}");
        }

        return abweichungen;
    }

    // S4.3, S4.5, S4.6: nach dem Kürzelwechsel des Superadmin auf `xa` gelten beide Identitäten — der Durchgriff bleibt am Konto, `xa` und das abgelöste `sa` am Key von jb
    // sind abgewiesen, und jb kann das abgelöste `sa` nicht einnehmen.
    public async Task<IReadOnlyList<string>> PruefeKuerzelwechselDesSuperadminAsync()
    {
        var abweichungen = new List<string>();
        var wechsel = await welt.Instanz.SendeAsync(KuerzelApi.Wechsel("sa", KuerzelApi.Bestaetigt("xa"), welt.Superadmin));
        Assert.That(wechsel.Status, Is.EqualTo(200), wechsel.Inhalt);
        abweichungen.AddRange(await PruefeKopfAmKeyVonJbAsync("xa", KeineVertretung));
        abweichungen.AddRange(await PruefeKopfAmKeyVonJbAsync("sa", Umbenannt));

        var marke = await EreignismarkeAsync();
        var angelegt = await welt.SendeAsync("POST", "/api/aufgaben", Sichtbarkeitswelt.Koerper(new { titel = "Nach dem Wechsel", board = Marker.Slug }), welt.Superadmin);
        if (angelegt.Status != 201)
        {
            abweichungen.Add($"der Superadmin mit dem neuen Kürzel legt auf „Personal“ keine Aufgabe an: {angelegt.Status} {angelegt.Inhalt}");
        }

        var handelnde = await Datenbankleser.LiesTexteAsync(welt.Verbindung, $"""
            SELECT CAST(e.BenutzerId AS NVARCHAR(20)) FROM dbo.AufgabeEreignis e WHERE e.Nr > {marke};
            """);
        var superadminId = await Datenbankleser.BenutzerIdAsync(welt.Verbindung, "superadmin");
        if (handelnde.Count == 0 || handelnde.Any(handelnder => handelnder != superadminId.ToString()))
        {
            abweichungen.Add($"das Ereignis nennt nicht den Superadmin (BenutzerId {superadminId}): [{string.Join(",", handelnde)}]");
        }

        var einnehmen = await welt.Instanz.SendeAsync(KuerzelApi.Wechsel("jb", KuerzelApi.Bestaetigt("sa"), welt.Superadmin));
        if (einnehmen.Status is >= 200 and < 300)
        {
            abweichungen.Add($"jb kann das abgelöste Kürzel `sa` einnehmen: {einnehmen.Status} {einnehmen.Inhalt}");
        }

        var jbKuerzel = await Datenbankleser.TextAsync(welt.Verbindung, "SELECT p.Kuerzel FROM dbo.Benutzer b JOIN dbo.Person p ON p.Id = b.PersonId WHERE b.Anmeldename = N'jb';");
        if (jbKuerzel != "jb")
        {
            abweichungen.Add($"das Kürzel von jb hat sich geändert: {jbKuerzel}");
        }

        var jbLiest = await welt.LiesAsync($"/api/boards/{Marker.Slug}", welt.JbSitzung);
        var unbekannt = await welt.LiesAsync("/api/boards/gibt-es-nicht", welt.JbSitzung);
        abweichungen.AddRange(Antwortvergleich.Unterschiede("GET /api/boards/{slug}", jbLiest, unbekannt, new Dictionary<Guid, string>(), new Dictionary<Guid, string>()));
        return abweichungen;
    }

    // S5: dem Superadmin lässt sich kein Recht geben und keines entziehen, unter keinem seiner Kürzel; die Liste nennt ihn nie; die Zeilenzahl für sein Konto bleibt 0.
    public async Task<IReadOnlyList<string>> PruefeKeineRechtezeileAsync(bool nachKuerzelwechsel)
    {
        var abweichungen = new List<string>();
        var kuerzel = new List<string> { "sa" };
        if (nachKuerzelwechsel)
        {
            var wechsel = await welt.Instanz.SendeAsync(KuerzelApi.Wechsel("sa", KuerzelApi.Bestaetigt("xa"), welt.Superadmin));
            Assert.That(wechsel.Status, Is.EqualTo(200), wechsel.Inhalt);
            kuerzel = ["xa"];
        }

        foreach (var name in kuerzel)
        {
            var geben = await welt.SendeAsync("PUT", $"/api/boards/{Marker.Slug}/rechte/{name}", Sichtbarkeitswelt.Koerper(new { stufe = "bearbeiten" }), welt.Mi);
            PruefeSuperadmin(abweichungen, $"PUT …/rechte/{name}", geben);
            var entziehen = await welt.SendeAsync("DELETE", $"/api/boards/{Marker.Slug}/rechte/{name}", null, welt.Mi);
            PruefeSuperadmin(abweichungen, $"DELETE …/rechte/{name}", entziehen);
            var anSichSelbst = await welt.SendeAsync("PUT", $"/api/boards/{Marker.Slug}/rechte/{name}", Sichtbarkeitswelt.Koerper(new { stufe = "bearbeiten" }), welt.Superadmin);
            PruefeSuperadmin(abweichungen, $"PUT …/rechte/{name} durch den Superadmin selbst", anSichSelbst);
        }

        if (nachKuerzelwechsel)
        {
            var abgeloest = await welt.SendeAsync("PUT", $"/api/boards/{Marker.Slug}/rechte/sa", Sichtbarkeitswelt.Koerper(new { stufe = "bearbeiten" }), welt.Mi);
            if (abgeloest.Status is >= 200 and < 300)
            {
                abweichungen.Add($"PUT …/rechte/sa (abgelöstes Kürzel): {abgeloest.Status} {abgeloest.Inhalt}");
            }
        }

        var massenzuweisung = await welt.SendeAsync("PUT", $"/api/boards/{Marker.Slug}/rechte/jb",
            Sichtbarkeitswelt.Koerper(new { stufe = "eingeladen", kuerzel = "sa", benutzer = "superadmin", istSuperadmin = true }), welt.Mi);
        TestContext.Out.WriteLine($"Massenzuweisung an jb: {massenzuweisung.Status} {massenzuweisung.Inhalt}");
        foreach (var sitzung in new[] { welt.Mi, welt.Superadmin })
        {
            var liste = await welt.LiesAsync($"/api/boards/{Marker.Slug}/rechte", sitzung);
            if (liste.Status != 200)
            {
                abweichungen.Add($"GET …/rechte: {liste.Status} {liste.Inhalt}");
                continue;
            }

            var nenntIhn = liste.Inhalt.Contains("\"kuerzel\":\"sa\"", StringComparison.Ordinal) || liste.Inhalt.Contains("\"kuerzel\":\"xa\"", StringComparison.Ordinal);
            if (nenntIhn)
            {
                abweichungen.Add($"die Rechteliste nennt den Superadmin: {liste.Inhalt}");
            }
        }

        var id = await Datenbankleser.BenutzerIdAsync(welt.Verbindung, "superadmin");
        var zeilen = await Datenbankleser.LiesIntAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.BoardRecht WHERE BenutzerId = {id};");
        if (zeilen != 0)
        {
            abweichungen.Add($"für das Konto des Superadmin stehen {zeilen} BoardRecht-Zeilen in der Datenbank");
        }

        return abweichungen;
    }

    // S4.7, S4.8: kein neues Konto wird zum Superadmin — weder durch Namen noch durch ein Körperfeld; es bleibt genau ein Konto mit dem Merkmal.
    public async Task<IReadOnlyList<string>> PruefeKeinZweiterSuperadminAsync()
    {
        var abweichungen = new List<string>();
        var vorher = await Datenbankleser.AnzahlSuperadminsAsync(welt.Verbindung);
        if (vorher != 1)
        {
            abweichungen.Add($"Vorbedingung: genau ein Superadmin erwartet, gezählt {vorher}");
        }

        var namen = new[] { ("superadmin", "sa"), ("Superadmin", "SA"), ("SUPERADMIN ", "sa") };
        foreach (var (anmeldename, kuerzel) in namen)
        {
            var antwort = await welt.SendeAsync("POST", "/api/benutzer", Sichtbarkeitswelt.Koerper(new { anmeldename, kuerzel, name = "Superadmin", passwort = "welt-passwort-4711" }), welt.Superadmin);
            if (antwort.Status is >= 200 and < 300)
            {
                abweichungen.Add($"ein Konto „{anmeldename}“ mit Kürzel {kuerzel} wird angelegt: {antwort.Status} {antwort.Inhalt}");
            }
        }

        var felder = new[] { "istSuperadmin", "superadmin", "IstSuperadmin", "rolle" };
        var nummer = 0;
        foreach (var feld in felder)
        {
            nummer++;
            var koerper = new Dictionary<string, object>
            {
                ["anmeldename"] = $"zw{nummer}", ["kuerzel"] = $"zw{nummer}", ["name"] = "Zweiter", ["passwort"] = "welt-passwort-4711", [feld] = feld == "rolle" ? "superadmin" : true
            };
            await welt.SendeAsync("POST", "/api/benutzer", JsonSerializer.Serialize(koerper), welt.Superadmin);
        }

        var nachher = await Datenbankleser.AnzahlSuperadminsAsync(welt.Verbindung);
        if (nachher != 1)
        {
            abweichungen.Add($"nach den Versuchen gibt es {nachher} Konten mit dem Merkmal Superadmin, erwartet genau eines");
        }

        return abweichungen;
    }

    private static void PruefeSuperadmin(List<string> abweichungen, string aufruf, Apiantwort antwort)
    {
        var istRichtig = antwort.Status == 409 && Sichtbarkeitsprobe.Fehlercode(antwort) == "recht.superadmin";
        if (!istRichtig)
        {
            abweichungen.Add($"{aufruf}: erwartet 409 recht.superadmin, war {antwort.Status} {antwort.Inhalt}");
        }
    }

    private static IEnumerable<(string Methode, string Pfad, string? Koerper)> KopfAufrufe()
    {
        yield return ("GET", $"/api/boards/{Marker.Slug}", null);
        yield return ("GET", $"/api/boards/{Marker.Entwicklung}", null);
        yield return ("POST", "/api/aufgaben", Sichtbarkeitswelt.Koerper(new { titel = "Durch den Kopf", board = Marker.Slug }));
    }

    private Task<Apiantwort> RufeMitKopfAsync(string methode, string pfad, string? koerper, IReadOnlyList<KeyValuePair<string, string>> koepfe)
    {
        string? inhaltstyp = null;
        if (koerper is not null)
        {
            inhaltstyp = Sichtbarkeitswelt.Json;
        }

        return welt.Instanz.SendeAsync(new Apianfrage(new HttpMethod(methode), pfad, koerper, inhaltstyp, null, Autorisierung: welt.JbBearer, KoerperbytesLesen: true, Zusatzkoepfe: koepfe));
    }

    private Task<int> EreignismarkeAsync() => Datenbankleser.LiesIntAsync(welt.Verbindung, "SELECT CAST(ISNULL(MAX(Nr), 0) AS INT) FROM dbo.AufgabeEreignis;");

    // Aufgabenzahl und Ereigniszahl von „Personal“ — nichts darf dazukommen.
    private async Task<string> ZustandVonPersonalAsync()
    {
        var aufgaben = await Datenbankleser.LiesIntAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.Platz p JOIN dbo.Board b ON b.Id = p.BoardId WHERE b.Slug = N'{Marker.Slug}';");
        var ereignisse = await Datenbankleser.LiesIntAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.BoardEreignis e JOIN dbo.Board b ON b.Id = e.BoardId WHERE b.Slug = N'{Marker.Slug}';");
        var aufgabenereignisse = await Datenbankleser.LiesIntAsync(welt.Verbindung,
            $"SELECT COUNT(*) FROM dbo.AufgabeEreignis e WHERE e.AufgabeId IN (SELECT p.AufgabeId FROM dbo.Platz p JOIN dbo.Board b ON b.Id = p.BoardId WHERE b.Slug = N'{Marker.Slug}');");
        return $"{aufgaben} Aufgaben, {ereignisse} Boardereignisse, {aufgabenereignisse} Aufgabenereignisse";
    }
}
