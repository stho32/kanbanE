using System.Collections.Immutable;
using System.Text.RegularExpressions;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Api;

internal sealed partial class FalscheMethode
{
    private static readonly ImmutableArray<string> AllowReihenfolge = ["GET", "POST", "PUT", "PATCH", "DELETE"];

    // Allquantor über die Routentabelle (Zeilen api.endpunkt des Startprotokolls), nicht über eine feste Liste.
    public async Task DannAntwortetJedesPfadmusterJederMethodeOhneWegMit405Async()
    {
        var muster = Routentabelle();
        Assert.That(muster, Has.Count.GreaterThanOrEqualTo(20), "Positivkontrolle: die Routentabelle wurde gelesen");
        var befunde = new List<string>();
        var anzahl405 = 0;
        var anzahlMitWeg = 0;
        var cookie = await MiAsync();
        foreach (var eintrag in muster)
        {
            var pfad = Beispielpfad(eintrag.Muster);
            var erwartet = MethodenDerTreffer(muster, pfad);
            var beispielTrifftEigenesMuster = Trifft(eintrag.Muster, pfad);
            if (!beispielTrifftEigenesMuster)
            {
                befunde.Add($"Das Beispiel {pfad} trifft sein eigenes Muster {eintrag.Muster} nicht.");
                continue;
            }

            foreach (var methode in AlleMethoden)
            {
                var hatWeg = erwartet.Contains(methode);
                var antwort = await RufeAsync(methode, pfad, cookie);
                if (hatWeg)
                {
                    anzahlMitWeg++;
                    var ist405 = antwort.Status == 405 && antwort.Inhalt == NichtErlaubt;
                    cookie = await ErneuereDieSitzungNachDemAbmeldenAsync(cookie, methode, eintrag.Muster);
                    if (ist405)
                    {
                        befunde.Add($"{methode} {eintrag.Muster}: hat einen Weg und bekam 405");
                    }
                    continue;
                }

                anzahl405++;
                var erwarteterAllow = Allow(AllowReihenfolge.Where(erwartet.Contains).ToArray());
                var stimmt = antwort.Status == 405 && AllowVon(antwort) == erwarteterAllow
                    && antwort.Inhalt == (methode == "HEAD" ? "" : NichtErlaubt);
                if (!stimmt)
                {
                    befunde.Add($"{methode} {eintrag.Muster} ({pfad}): erwartet 405 mit Allow {erwarteterAllow}, war {antwort.Status} {AllowVon(antwort)} {antwort.Inhalt}");
                }
            }
        }

        Assert.That(befunde, Is.Empty, string.Join('\n', befunde));
        Assert.That(anzahlMitWeg, Is.GreaterThanOrEqualTo(muster.Count), "Positivkontrolle: Methoden mit Weg wurden gerufen");
        Assert.That(anzahl405, Is.GreaterThanOrEqualTo(muster.Count * 4), $"Positivkontrolle: viele 405 gesehen ({anzahl405})");
        Assert.That((await RufeAsync("GET", "/api/wer", cookie)).Status, Is.EqualTo(200), "die Sitzung lebt noch");
    }

    public void DannKenntDieAbtastungDieBekanntenMusterUndTrenntSieVonDerFangregel()
    {
        var muster = Routentabelle().Select(eintrag => eintrag.Muster).ToList();
        Assert.That(muster, Does.Contain("/api/boards"));
        Assert.That(muster, Does.Contain("/api/benutzer-suche"));
        Assert.That(muster, Does.Contain(BeschreibungApi.Loeschfolgenweg));
        Assert.That(muster, Does.Contain("/api/boards/{slug}/spalten/{id}/karten"));
        Assert.That(muster, Has.None.Contain("{**rest}"));
        Assert.That(Wege().Count(zeile => zeile.Text("methode") == "*"), Is.EqualTo(1), "genau eine Zeile mit Methode *");
    }

    public record Routenzeile(string Muster, IReadOnlyList<string> Methoden);

    private IReadOnlyList<Routenzeile> Routentabelle()
    {
        var wege = Wege().Where(zeile => zeile.Text("methode") != "*");
        return wege.GroupBy(zeile => zeile.Text("pfad")!)
            .Select(gruppe => new Routenzeile(gruppe.Key, gruppe.Select(zeile => zeile.Text("methode")!).ToList())).ToList();
    }

    public static string Beispielpfad(string muster)
    {
        var pfad = muster.Replace("{slug}", "probe-195").Replace("{guid}", Guid.NewGuid().ToString())
            .Replace("{element}", "kd:probe").Replace("/spalten/{id}/", "/spalten/1/");
        pfad = Regex.Replace(pfad, @"\{[a-z]+\}", "probe");
        Assert.That(pfad, Does.Not.Contain("{"), $"Beispielwert fehlt für {muster}");
        return pfad;
    }

    private static HashSet<string> MethodenDerTreffer(IReadOnlyList<Routenzeile> muster, string pfad)
    {
        var treffer = muster.Where(eintrag => Trifft(eintrag.Muster, pfad));
        return treffer.SelectMany(eintrag => eintrag.Methoden).ToHashSet();
    }

    // Unabhängige Gegenprobe zum Routing: Muster als regulärer Ausdruck, int-Einschränkung als Ziffern.
    private static bool Trifft(string muster, string pfad)
    {
        var ausdruck = Regex.Replace(Regex.Escape(muster).Replace(@"\{", "{"), @"\{[a-z]+:int\}", "-?[0-9]{1,9}");
        ausdruck = Regex.Replace(ausdruck, @"\{[a-z]+\}", "[^/]+");
        return Regex.IsMatch(pfad, $"^{ausdruck}$", RegexOptions.IgnoreCase);
    }

    private async Task<string> ErneuereDieSitzungNachDemAbmeldenAsync(string cookie, string methode, string muster)
    {
        var meldetAb = methode == "DELETE" && muster == "/api/sitzung";
        if (meldetAb)
        {
            return await MiAsync();
        }

        return cookie;
    }
}
