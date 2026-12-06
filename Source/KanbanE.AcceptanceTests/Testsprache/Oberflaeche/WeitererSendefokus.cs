using KanbanE.AcceptanceTests.Testsprache.Ablage;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Testsprache.Boards.Rechte;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Oberflaeche;

internal static class WeitererSendefokus
{
    private const string Entwurf = "Mein Entwurf bleibt stehen.";

    internal static IEnumerable<TestCaseData> Sendefaelle() => Sendemaske.WeitereSendefaelle();
    internal static IEnumerable<TestCaseData> InfoTabfaelle() => Sendemaske.InfoTabfaelle();
    internal static IEnumerable<TestCaseData> ErfolgsfokusFaelle() => Sendemaske.ErfolgsfokusFaelle();

    internal static Task PruefeSendenAsync(string weg, string ausloeser)
    {
        var nummer = weg.Split(' ', 2)[0];
        Func<Sendemaske, Task> pruefe = maske => maske.PruefeWeiterenSendewegAsync(weg, ausloeser);
        return nummer switch
        {
            "19" => InDerEinrichtungAsync(pruefe),
            "20" => BeimErstenAblageordnerAsync(pruefe),
            "21" => BeiDerAnmeldungAsync(pruefe),
            "22" => BeimOrdnerwechselAsync(pruefe),
            "23" => BeimInfoentwurfAsync(false, pruefe),
            "23b" or "23c" => BeimInfoentwurfAsync(true, pruefe),
            "24" => BeimEigenenRechteentzugAsync(pruefe),
            "25" => BeimErneutenAbmeldenAsync(pruefe),
            "26" => BeiDerPasswortpflichtAsync(pruefe),
            _ => throw new ArgumentOutOfRangeException(nameof(weg), weg, "Unbekannter Sendeweg")
        };
    }

    internal static Task PruefeVerlassenDesInfoeditorsAsync(string weg, string tabtaste)
    {
        var hatKonflikt = !weg.StartsWith("23 ", StringComparison.Ordinal);
        return BeimInfoentwurfAsync(hatKonflikt, maske => maske.PruefeVerlassenDesInfoeditorsAsync(weg, tabtaste));
    }

    internal static Task PruefeFokusNachErfolgAsync(string weg, int breite)
    {
        var nummer = weg.Split(' ', 2)[0];
        Func<Sendemaske, Task> pruefe = maske => maske.PruefeFokusNachErfolgAsync(weg);
        return nummer switch
        {
            "19" => InDerEinrichtungAsync(pruefe, new Seitenbreite(breite, 900, true)),
            "24" => BeimEigenenRechteentzugAsync(pruefe, breite),
            "25" => BeimErneutenAbmeldenAsync(pruefe, Touch, breite),
            "26" => BeiDerPasswortpflichtAsync(pruefe, Touch, breite),
            _ => throw new ArgumentOutOfRangeException(nameof(weg), weg, "Kein Sendeweg mit Ansichtswechsel nach Erfolg")
        };
    }

    private static readonly Darstellung Touch = new(true, false);

    private static async Task InDerEinrichtungAsync(Func<Sendemaske, Task> pruefe, Seitenbreite? breite = null)
    {
        await using var welt = await SuperadminFestlegen.GegebenEineLeereDatenbankAsync();
        await using var seite = await welt.WennEinMenschDieStartseiteOeffnetAsync(breite ?? Seitenbreite.Breit);
        await seite.OeffneAsync();
        var passwort = SuperadminFestlegen.Beispielpasswort;
        await seite.GibPasswoerterEinAsync(passwort, passwort);
        await pruefe(seite.Sendemaske);
    }

    private static async Task BeimErstenAblageordnerAsync(Func<Sendemaske, Task> pruefe)
    {
        await using var welt = await SuperadminFestlegen.GegebenEinSuperadminMitBeispielpasswortAsync();
        await using var seite = await welt.WennEinMenschDieStartseiteOeffnetAsync(Seitenbreite.Breit);
        await seite.OeffneAsync();
        await seite.MeldeSuperadminAnAsync(SuperadminFestlegen.Beispielpasswort);
        await seite.WarteAufZustandAsync("ablage");
        await seite.Sendemaske.TippeErstenAblageordnerAsync(welt.Instanz.NeuerAblageordner());
        await pruefe(seite.Sendemaske);
    }

    private static async Task BeiDerAnmeldungAsync(Func<Sendemaske, Task> pruefe)
    {
        await using var welt = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync();
        await using var seite = await welt.WennEinMenschDieOberflaecheOeffnetAsync("/");
        await seite.Sendemaske.TippeAnmeldedatenAsync(AnmeldenUndAbmelden.Mi, AnmeldenUndAbmelden.PasswortVonMi);
        await pruefe(seite.Sendemaske);
    }

    private static async Task BeimOrdnerwechselAsync(Func<Sendemaske, Task> pruefe)
    {
        await using var welt = await Ablageverwaltung.GegebenEineEingerichteteInstanzAsync();
        await using var seite = await welt.MeldeSuperadminImBrowserAnAsync(false, 1120);
        await seite.Sendemaske.BereiteOrdnerwechselVorAsync(welt.Einrichtung.Instanz.NeuerAblageordner());
        await pruefe(seite.Sendemaske);
    }

    private static async Task BeimInfoentwurfAsync(bool hatKonflikt, Func<Sendemaske, Task> pruefe)
    {
        await using var welt = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        await using var seite = await welt.MeldeImBrowserAnAsync("mi");
        await seite.Sendemaske.OeffneEntwicklungAsync();
        await seite.Boardinfo.BlendeEinAsync();
        await seite.Boardinfo.BeginneEntwurfAsync(Entwurf);
        if (hatKonflikt)
        {
            await seite.Sendemaske.ErzeugeInfokonfliktAsync(anfrage => welt.SendeAsync(anfrage with { Cookie = welt.Cookie("sa") }));
        }
        await pruefe(seite.Sendemaske);
    }

    private static async Task BeimEigenenRechteentzugAsync(Func<Sendemaske, Task> pruefe, int? touchBreite = null)
    {
        await using var welt = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        await welt.GegebenHatAsync("ab", "administrator");
        await using var seite = touchBreite is { } breite
            ? await welt.MeldeImBrowserAnAsync("mi", false, breite, true)
            : await welt.MeldeImBrowserAnAsync("mi");
        await seite.Sendemaske.OeffneEntwicklungsrechteAsync();
        await seite.Sendemaske.OeffneEigenenRechteentzugAsync();
        await pruefe(seite.Sendemaske);
    }

    private static async Task BeimErneutenAbmeldenAsync(Func<Sendemaske, Task> pruefe, Darstellung? darstellung = null, int? breite = null)
    {
        await using var welt = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync();
        await using var seite = await welt.WennEinMenschDieOberflaecheOeffnetAsync("/", darstellung);
        if (breite is { } weite)
        {
            await seite.Sendemaske.StelleBreiteEinAsync(weite);
        }
        await seite.MeldeAnAsync(AnmeldenUndAbmelden.Mi, AnmeldenUndAbmelden.PasswortVonMi);
        await seite.LasseAbmeldenScheiternAsync(Ausfall.Serverfehler);
        await seite.MeldeAbAsync();
        await pruefe(seite.Sendemaske);
    }

    private static async Task BeiDerPasswortpflichtAsync(Func<Sendemaske, Task> pruefe, Darstellung? darstellung = null, int? breite = null)
    {
        await using var welt = await VergebenesPasswort.GegebenEingerichtetMitMiUndBoardAsync();
        await welt.DerSuperadminLegtJbMitDemVergebenenPasswortAnAsync();
        await using var seite = await welt.OeffneDieOberflaecheAsync(darstellung);
        if (breite is { } weite)
        {
            await seite.Sendemaske.StelleBreiteEinAsync(weite);
        }
        await VergebenesPasswort.JbMeldetSichImBrowserAnAsync(seite, "#/");
        await seite.PruefePflichtseiteAsync(VergebenesPasswort.Jb);
        await pruefe(seite.Sendemaske);
    }
}
