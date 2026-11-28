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
        var verweigerungen = protokoll.Where(zeile => zeile.Contains("start.verweigert", StringComparison.Ordinal)).ToArray();
        Assert.That(verweigerungen, Has.Length.EqualTo(1));
        Assert.That(verweigerungen[0], Does.EndWith($"start.verweigert code={erwarteterCode} ursache={ursache}"));
        Assert.That(protokoll, Has.None.Contains("start.bereit"));
    }

    public void DannBleibtGeheim(string geheimnis)
    {
        var ausgabe = string.Join('\n', stderr.Concat(protokoll));
        var istVerraten = ausgabe.Contains(geheimnis, StringComparison.Ordinal);
        Assert.That(istVerraten, Is.False, "Die Ausgabe verrät ein Datenbankgeheimnis.");
    }
}
