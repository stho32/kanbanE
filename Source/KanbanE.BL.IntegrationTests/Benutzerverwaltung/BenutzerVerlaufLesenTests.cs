using KanbanE.BL.Abfragen;
using KanbanE.BL.Benutzer.Bremse;
using KanbanE.BL.Benutzerverwaltung;
using KanbanE.BL.Benutzerverwaltung.Verlauf;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.IntegrationTests.Benutzer;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Benutzerverwaltung;

// B0404: Verlauf eines Benutzers gegen SQL Server (R00036, Angriffsmatrix I0019–I0021 H12, H14).
[TestFixture]
public class BenutzerVerlaufLesenTests
{
    private const string UnerreichbareDatenbank = "Server=127.0.0.1,1;Database=keine;User Id=niemand;Password=x;Connect Timeout=1;TrustServerCertificate=true";

    [Test]
    public async Task Wenn_jb_angelegt_neu_gesetzt_und_ersetzt_wurde_dann_stehen_drei_eintraege_neueste_zuerst_mit_handelndem_und_nur_zahlen()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var fall = await Passwortsetzfall.GegebenAsync(datenbank);
        await SchreibeEreignisAsync(fall, fall.Jb, fall.Sa.ToString(), "benutzer.angelegt", "2026-12-01T09:10:00+00:00", """{"kuerzel":"jb"}""");
        fall.Uhr.Jetzt = new DateTimeOffset(2026, 12, 1, 10, 14, 0, TimeSpan.Zero);
        await fall.PasswortSetzen(fall.Verfahren, new Fehlversuchsbremse(fall.Uhr)).SetzeAsync(fall.AlsSuperadmin, "jb", "Marke-7f3a-Passwort");
        await SchreibeEreignisAsync(fall, fall.Jb, fall.Jb.ToString(), "benutzer.passwort-ersetzt", "2026-12-01T10:27:00+00:00", "{}");

        var ergebnis = await Lesen(datenbank).LiesAsync(fall.AlsSuperadmin, "jb", new Abfragewert(null, false));

        var eintraege = Gelesen(ergebnis);
        Assert.That(Beschreibe(eintraege), Is.EqualTo(new[]
        {
            "2026-12-01T10:27:00.0000000+00:00 benutzer.passwort-ersetzt jb/Jonas Bauer {}",
            "2026-12-01T10:14:00.0000000+00:00 benutzer.passwort-gesetzt sa/Superadmin {beendeteSitzungen=2}",
            "2026-12-01T09:10:00.0000000+00:00 benutzer.angelegt sa/Superadmin {}"
        }));
        Assert.That(string.Join(" ", Beschreibe(eintraege)), Does.Not.Contain("Marke-7f3a").And.Not.Contain("pbkdf2"));
    }

    [Test]
    public async Task Wenn_der_notweg_das_passwort_des_superadmin_setzte_dann_ist_durch_leer()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var fall = await Passwortsetzfall.GegebenAsync(datenbank);
        await SchreibeEreignisAsync(fall, fall.Sa, "NULL", "benutzer.passwort-notweg", "2026-12-01T10:14:00+00:00", """{"osBenutzer":"root"}""");

        var ergebnis = await Lesen(datenbank).LiesAsync(fall.AlsSuperadmin, "SA", new Abfragewert(null, false));

        Assert.That(Beschreibe(Gelesen(ergebnis)), Is.EqualTo(new[] { "2026-12-01T10:14:00.0000000+00:00 benutzer.passwort-notweg null {}" }));
    }

    [Test]
    public async Task Wenn_drei_ereignisse_denselben_zeitpunkt_haben_dann_steht_das_zuletzt_geschriebene_zuerst()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var fall = await Passwortsetzfall.GegebenAsync(datenbank);
        for (var sitzungen = 1; sitzungen <= 3; sitzungen++)
        {
            await SchreibeEreignisAsync(fall, fall.Jb, fall.Sa.ToString(), "benutzer.passwort-gesetzt", "2026-12-01T10:14:00+00:00",
                $$"""{"beendeteSitzungen":{{sitzungen}}}""");
        }

        var ergebnis = await Lesen(datenbank).LiesAsync(fall.AlsSuperadmin, "jb", new Abfragewert(null, false));

        Assert.That(Beschreibe(Gelesen(ergebnis)), Is.EqualTo(new[]
        {
            "2026-12-01T10:14:00.0000000+00:00 benutzer.passwort-gesetzt sa/Superadmin {beendeteSitzungen=3}",
            "2026-12-01T10:14:00.0000000+00:00 benutzer.passwort-gesetzt sa/Superadmin {beendeteSitzungen=2}",
            "2026-12-01T10:14:00.0000000+00:00 benutzer.passwort-gesetzt sa/Superadmin {beendeteSitzungen=1}"
        }));
    }

    [TestCase(null, 20)]
    [TestCase("100", 25)]
    [TestCase("5", 5)]
    public async Task Wenn_jb_25_verlaufszeilen_hat_dann_liest_der_verlauf_hoechstens_limit_zeilen(string? limit, int erwartet)
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var fall = await Passwortsetzfall.GegebenAsync(datenbank);
        for (var nummer = 1; nummer <= 25; nummer++)
        {
            await SchreibeEreignisAsync(fall, fall.Jb, fall.Sa.ToString(), "benutzer.passwort-gesetzt", $"2026-12-01T10:{nummer:00}:00+00:00",
                $$"""{"beendeteSitzungen":{{nummer}}}""");
        }

        var ergebnis = await Lesen(datenbank).LiesAsync(fall.AlsSuperadmin, "jb", new Abfragewert(limit, false));

        var eintraege = Gelesen(ergebnis);
        Assert.That(eintraege.Eintragsanzahl, Is.EqualTo(erwartet));
        Assert.That(eintraege.Lesemass.GelieferteZeilen, Is.EqualTo(erwartet), "gezählt an der einen Lesestelle");
        Assert.That(eintraege.Lesemass.Abfragen, Is.EqualTo(1));
        Assert.That(Beschreibe(eintraege)[0], Does.Contain("10:25:00").And.Contain("beendeteSitzungen=25"), "die neueste zuerst");
    }

    [TestCase("0")]
    [TestCase("101")]
    public async Task Wenn_limit_ungueltig_ist_dann_wird_nichts_gelesen(string limit)
    {
        var ergebnis = await new BenutzerVerlaufLesen(new BenutzerverlaufRepository(UnerreichbareDatenbank))
            .LiesAsync(Superadmin(), "jb", new Abfragewert(limit, false));

        Assert.That(ergebnis, Is.TypeOf<Verlaufsergebnis.LimitUngueltig>());
    }

    [TestCase("mi")]
    [TestCase("jb")]
    public async Task Wenn_mi_einen_verlauf_lesen_will_dann_kein_recht_ohne_lesen(string kuerzel)
    {
        var mi = new BL.Benutzer.AngemeldeterBenutzer(3, "mi", "mi", false, "idhash-mi", false, null, BL.Benutzer.Zugangsart.Sitzung);

        var ergebnis = await new BenutzerVerlaufLesen(new BenutzerverlaufRepository(UnerreichbareDatenbank))
            .LiesAsync(mi, kuerzel, new Abfragewert(null, false));

        Assert.That(ergebnis, Is.TypeOf<Verlaufsergebnis.OhneVerwaltungsrecht>());
    }

    [TestCase("zz")]
    [TestCase("suche")]
    [TestCase("jb\0")]
    [TestCase("jb ")]
    public async Task Wenn_das_kuerzel_niemanden_trifft_dann_ist_der_benutzer_unbekannt(string kuerzel)
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var fall = await Passwortsetzfall.GegebenAsync(datenbank);

        var ergebnis = await Lesen(datenbank).LiesAsync(fall.AlsSuperadmin, kuerzel, new Abfragewert(null, false));

        Assert.That(ergebnis, Is.TypeOf<Verlaufsergebnis.Unbekannt>());
    }

    [Test]
    public async Task Wenn_jb_keinen_verlauf_hat_dann_ist_die_liste_leer()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var fall = await Passwortsetzfall.GegebenAsync(datenbank);

        var ergebnis = await Lesen(datenbank).LiesAsync(fall.AlsSuperadmin, "jb", new Abfragewert(null, false));

        Assert.That(Gelesen(ergebnis).Eintragsanzahl, Is.Zero);
    }

    private static BenutzerVerlaufLesen Lesen(Testdatenbank datenbank) =>
        new(new BenutzerverlaufRepository(datenbank.Verbindungszeichenfolge));

    private static BL.Benutzer.AngemeldeterBenutzer Superadmin() => new(1, "superadmin", "sa", true, "idhash-sa", false, null, BL.Benutzer.Zugangsart.Sitzung);

    private static Verlaufseintraege Gelesen(Verlaufsergebnis ergebnis)
    {
        Assert.That(ergebnis, Is.TypeOf<Verlaufsergebnis.VerlaufGeliefert>());
        return ((Verlaufsergebnis.VerlaufGeliefert)ergebnis).Eintraege;
    }

    private static List<string> Beschreibe(Verlaufseintraege eintraege)
    {
        var zeilen = new List<string>();
        foreach (var eintrag in eintraege)
        {
            var durch = "null";
            if (eintrag.Durch is not null)
            {
                durch = $"{eintrag.Durch.Kuerzel}/{eintrag.Durch.Name}";
            }

            var zahlen = new List<string>();
            foreach (var paar in eintrag.Zusatz)
            {
                zahlen.Add($"{paar.Key}={paar.Value}");
            }

            zeilen.Add($"{eintrag.Zeitpunkt.ToUniversalTime():O} {eintrag.Art} {durch} {{{string.Join(",", zahlen)}}}");
        }

        return zeilen;
    }

    private static Task SchreibeEreignisAsync(Passwortsetzfall fall, int betroffener, string handelnder, string art, string zeitpunkt, string neuerWert) =>
        Datenbank.FuehreAusAsync(fall.Datenbank.Verbindungszeichenfolge, $"""
            INSERT INTO dbo.BenutzerEreignis (BetroffenerBenutzerId, Zeitpunkt, GeschriebenAm, Nachgetragen, BenutzerId, Art, NeuerWert)
                 VALUES ({betroffener}, '{zeitpunkt}', '{zeitpunkt}', 0, {handelnder}, '{art}', N'{neuerWert}');
            """);
}
