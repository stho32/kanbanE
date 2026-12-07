using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Oberflaeche;

internal static class SpaltenlistenAbtastung
{
    public static async Task PruefeAufJederBreiteAsync(Anmeldeseite browser, Spaltenlistenart art, string[] erwarteteSpalten, string? beispielwert)
    {
        var liste = browser.Spaltenliste(art);
        using (Assert.EnterMultipleScope())
        {
            foreach (var thema in new[] { Feldthema.Hell, Feldthema.Systemdunkel })
            {
                foreach (var breite in new[] { 1280, 320, 360, 599, 600, 1120 })
                {
                    await browser.Feldkontrast.StelleDarstellungEinAsync(thema, breite);
                    var ort = $"{art} · {breite}px · {thema}";
                    await PruefeSpaltenstrukturAsync(liste, erwarteteSpalten, ort);
                    if (breite < 600 && beispielwert is not null)
                    {
                        await PruefeKartenansichtAsync(liste, beispielwert, ort);
                    }
                    else
                    {
                        await PruefeSichtbarenKopfAsync(liste, ort);
                    }
                }
            }
        }
    }

    private static async Task PruefeSpaltenstrukturAsync(SpaltenlisteImBrowser liste, string[] erwarteteSpalten, string ort)
    {
        var koepfe = await liste.LiesSpaltenueberschriftenAsync();
        var zellzahlen = await liste.LiesZellzahlenAsync();
        Assert.That(koepfe, Is.EqualTo(erwarteteSpalten), ort + " · Spalten im Zugänglichkeitsbaum");
        Assert.That(zellzahlen, Has.Some.GreaterThan(0), ort + " · gefüllte Tabelle");
        Assert.That(zellzahlen, Has.All.LessThanOrEqualTo(koepfe.Length), ort + " · keine Zelle ohne Spaltenkopf");
    }

    private static async Task PruefeKartenansichtAsync(SpaltenlisteImBrowser liste, string beispielwert, string ort)
    {
        var kopf = await liste.MissKopfzeileAsync();
        Assert.That(kopf.Breite, Is.EqualTo(1), ort + " · Breite des optisch verborgenen Spaltenkopfs");
        Assert.That(kopf.Hoehe, Is.EqualTo(1), ort + " · Höhe des optisch verborgenen Spaltenkopfs");
        Assert.That(kopf.IstGeclippt, Is.True, ort);
        Assert.That(kopf.IstAbsolutPositioniert, Is.True, ort + " · Kopf belegt keinen Platz im Layout");
        Assert.That(kopf.HatUeberbreite, Is.False, ort);
        var feldnamen = await liste.MissFeldnamenAsync();
        Assert.That(feldnamen, Is.Not.Empty, ort + " · Feldnamen in der Kartenansicht");
        foreach (var feldname in feldnamen)
        {
            Assert.That(feldname.IstSichtbar, Is.True, $"{ort} · {feldname.Text}");
            Assert.That(feldname.Kontrast, Is.GreaterThanOrEqualTo(4.5), $"{ort} · {feldname.Text}");
        }

        var zelle = await liste.LiesZelleMitWertAsync(beispielwert);
        Assert.That(zelle.Split('\n')[0].TrimEnd(':'), Is.EqualTo($"- cell \"{beispielwert}\""), ort);
    }

    private static async Task PruefeSichtbarenKopfAsync(SpaltenlisteImBrowser liste, string ort)
    {
        var kopf = await liste.MissKopfzeileAsync();
        Assert.That(kopf.Breite, Is.GreaterThan(1), ort);
        Assert.That(kopf.Hoehe, Is.GreaterThan(1), ort);
        Assert.That(kopf.IstGeclippt, Is.False, ort);
        Assert.That(kopf.IstAbsolutPositioniert, Is.False, ort);
    }
}
