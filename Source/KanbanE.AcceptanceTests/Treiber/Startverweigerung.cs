using KanbanE.AcceptanceTests.Testumgebung;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed class Startverweigerung(int exitCode, IReadOnlyList<string> stderr, IReadOnlyList<string> protokoll)
{
    public static async Task<Startverweigerung> StarteAsync(Testkonfiguration konfiguration)
    {
        await using var prozess = Programmprozess.Starte(konfiguration, null, null);
        var code = await prozess.WarteAufEndeAsync();
        return new Startverweigerung(code, prozess.Fehlerausgabe(), prozess.Ausgabe());
    }

    public void DannVerweigertKanbanEDenStart(int erwarteterCode, string ursachenPraefix, string hinweis = "")
    {
        Assert.That(exitCode, Is.EqualTo(erwarteterCode));
        Assert.That(stderr, Has.Count.EqualTo(1));
        var praefix = $"kanbanE: Start verweigert ({erwarteterCode}): ";
        Assert.That(stderr[0], Does.StartWith(praefix));
        var ursache = stderr[0][praefix.Length..];
        Assert.That(ursache, Does.StartWith(ursachenPraefix));
        Assert.That(ursache[ursachenPraefix.Length..].Trim(), Is.Not.Empty);
        var hinweisWirdErwartet = hinweis.Length > 0;
        if (hinweisWirdErwartet)
        {
            Assert.That(ursache, Does.Contain(hinweis));
        }
        var zeilen = Protokollleser.AusKonsole(protokoll);
        var verweigerungen = zeilen.Where(zeile => zeile.Ereignis == "start.verweigert").ToArray();
        Assert.That(verweigerungen, Has.Length.EqualTo(1));
        Assert.That(verweigerungen[0].Zahl("code"), Is.EqualTo(erwarteterCode));
        Assert.That(verweigerungen[0].Text("ursache"), Is.EqualTo(ursache));
        Assert.That(zeilen.Select(zeile => zeile.Ereignis), Has.None.EqualTo("start.bereit"));
        Assert.That(protokoll, Has.None.Contains("start.bereit"));
    }

    public void DannStehtAufDerKonsoleEineJsonZeileStartVerweigert(int erwarteterCode)
    {
        Assert.That(Protokollleser.NichtLesbareZeilen(protokoll), Is.Empty, "jede Zeile der Konsole ist JSON");
        var zeile = Protokollleser.AusKonsole(protokoll).Single(eintrag => eintrag.Ereignis == "start.verweigert");
        Assert.That(zeile.Stufe, Is.EqualTo("Error"));
        Assert.That(zeile.Zahl("code"), Is.EqualTo(erwarteterCode));
        Assert.That(stderr[0], Does.StartWith($"kanbanE: Start verweigert ({erwarteterCode}): "));
    }

    public void DannMeldetDieVorprobeDenBelegtenPort(int port, int fehlernummer)
    {
        var grund = $"Port {port} auf 127.0.0.1 ist belegt.";
        DannVerweigertKanbanEDenStart(4, $"Port {port} ");
        Assert.That(stderr, Is.EqualTo(new[] { $"kanbanE: Start verweigert (4): {grund}" }));

        var verweigerung = LiesStartverweigerung();
        Assert.That(verweigerung.Text("quelle"), Is.EqualTo("vorprobe"));
        Assert.That(verweigerung.Text("socketfehler"), Is.EqualTo("AddressAlreadyInUse"));
        Assert.That(verweigerung.Zahl("fehlernummer"), Is.EqualTo(fehlernummer));
    }

    public void DannFehltDiePortdiagnose()
    {
        DannVerweigertKanbanEDenStart(2, "Konfiguration: ", "port");

        var verweigerung = LiesStartverweigerung();
        Assert.That(verweigerung.Hat("quelle"), Is.False);
        Assert.That(verweigerung.Hat("socketfehler"), Is.False);
        Assert.That(verweigerung.Hat("fehlernummer"), Is.False);
    }

    public void DannBleibtGeheim(string geheimnis)
    {
        var ausgabe = string.Join('\n', stderr.Concat(protokoll));
        var istVerraten = ausgabe.Contains(geheimnis, StringComparison.Ordinal);
        Assert.That(istVerraten, Is.False, "Die Ausgabe verrät ein Datenbankgeheimnis.");
    }

    private Protokollzeile LiesStartverweigerung()
    {
        return Protokollleser.AusKonsole(protokoll).Single(zeile => zeile.Ereignis == "start.verweigert");
    }
}
