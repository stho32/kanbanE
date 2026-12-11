using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Ansicht;
using KanbanE.BL.Boards.Rechte;

namespace KanbanE.BL.IntegrationTests.Boards;

[TestFixture]
public sealed class BoardAnsehenTests
{
    private static readonly Guid A = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001");
    private static readonly Guid B = Guid.Parse("bbbbbbbb-0000-0000-0000-000000000002");
    private static readonly Guid C = Guid.Parse("cccccccc-0000-0000-0000-000000000003");

    [Test]
    public async Task Wenn_mi_ein_Board_mit_A_30_B_10_C_20_liest_dann_kommen_drei_Spalten_mit_Zahl_und_Karten_in_Board_Reihenfolge()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var board = await welt.MiLegtAnAsync("Entwicklung");
        await welt.PlatziereAsync(board, "Zu erledigen", 30, A);
        await welt.PlatziereAsync(board, "Zu erledigen", 10, B);
        await welt.PlatziereAsync(board, "Zu erledigen", 20, C);

        var ergebnis = await new BoardAnsehen(welt.Verbindung).AusfuehrenAsync(welt.Mi, "entwicklung", new(null, false));

        var sicht = GefundeneSicht(ergebnis);
        Assert.That(sicht.Slug, Is.EqualTo("entwicklung"));
        Assert.That(sicht.Titel, Is.EqualTo("Entwicklung"));
        Assert.That(sicht.Recht, Is.EqualTo(Boardstufe.Administrator));
        Assert.That(Namen(sicht), Is.EqualTo(new[] { "Zu erledigen", "In Arbeit", "Erledigt" }));
        Assert.That(Anzahlen(sicht), Is.EqualTo(new[] { 3, 0, 0 }));
        Assert.That(Abschluesse(sicht), Is.EqualTo(new[] { false, false, true }));
        Assert.That(Aufgaben(sicht, 0), Is.EqualTo(new[] { B, C, A }));
        Assert.That(Fortsetzungen(sicht), Is.EqualTo(new Kartencursor?[] { null, null, null }));
        Assert.That(((Boardleseergebnis.Gefunden)ergebnis).GelieferteZeilen, Is.EqualTo(5), "3 Karten und je eine Zeile der leeren Spalten");
    }

    [Test]
    public async Task Wenn_mi_2_Karten_je_Spalte_liest_dann_kommen_B_und_C_mit_Cursor_die_Zahl_bleibt_3_und_die_Folgeseite_bringt_A()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var board = await welt.MiLegtAnAsync("Entwicklung");
        await welt.PlatziereAsync(board, "Zu erledigen", 30, A);
        await welt.PlatziereAsync(board, "Zu erledigen", 10, B);
        await welt.PlatziereAsync(board, "Zu erledigen", 20, C);

        var ergebnis = await new BoardAnsehen(welt.Verbindung).AusfuehrenAsync(welt.Mi, "entwicklung", new("2", false));
        var sicht = GefundeneSicht(ergebnis);
        var weiter = sicht.Spalten.Erste.Seite.Weiter;
        var spalteId = Boardwelt.Spalte(board, "Zu erledigen").Id;
        var folge = await new KartenSeiteLesen(welt.Verbindung).AusfuehrenAsync(welt.Mi, "entwicklung", $"{spalteId}",
            new(weiter!.AlsText(), false), new("2", false));

        Assert.That(Aufgaben(sicht, 0), Is.EqualTo(new[] { B, C }));
        Assert.That(Anzahlen(sicht), Is.EqualTo(new[] { 3, 0, 0 }));
        Assert.That(weiter, Is.EqualTo(new Kartencursor(spalteId, 20)));
        Assert.That(((Boardleseergebnis.Gefunden)ergebnis).GelieferteZeilen, Is.LessThanOrEqualTo(3 * (2 + 1)));
        var seite = GefundeneSeite(folge);
        Assert.That(AufgabenDer(seite), Is.EqualTo(new[] { A }));
        Assert.That(seite.Anzahl, Is.EqualTo(3));
        Assert.That(seite.Weiter, Is.Null);
    }

    [Test]
    public async Task Wenn_mi_0_Karten_je_Spalte_liest_dann_kommen_nur_Koepfe_mit_Zahl_und_keine_Fortsetzung()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var board = await welt.MiLegtAnAsync("Entwicklung");
        await welt.PlatziereAsync(board, "Zu erledigen", 30, A);
        await welt.PlatziereAsync(board, "Erledigt", 10, B);

        var ergebnis = await new BoardAnsehen(welt.Verbindung).AusfuehrenAsync(welt.Mi, "entwicklung", new("0", false));

        var sicht = GefundeneSicht(ergebnis);
        Assert.That(Anzahlen(sicht), Is.EqualTo(new[] { 1, 0, 1 }));
        Assert.That(AlleSpalten(sicht).Select(spalte => spalte.Seite.Karten.Kartenanzahl), Is.EqualTo(new[] { 0, 0, 0 }));
        Assert.That(Fortsetzungen(sicht), Is.EqualTo(new Kartencursor?[] { null, null, null }));
        Assert.That(((Boardleseergebnis.Gefunden)ergebnis).GelieferteZeilen, Is.EqualTo(3));
    }

    [Test]
    public async Task Wenn_eine_Spalte_entfernt_ist_dann_fehlt_sie_und_die_letzte_verbleibende_ist_Abschluss()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var board = await welt.MiLegtAnAsync("Entwicklung");
        await welt.EntferneSpalteAsync(board, "In Arbeit");

        var mitte = GefundeneSicht(await new BoardAnsehen(welt.Verbindung).AusfuehrenAsync(welt.Mi, "entwicklung", new(null, false)));
        await welt.EntferneSpalteAsync(board, "Erledigt");
        var ende = GefundeneSicht(await new BoardAnsehen(welt.Verbindung).AusfuehrenAsync(welt.Mi, "entwicklung", new(null, false)));

        Assert.That(Namen(mitte), Is.EqualTo(new[] { "Zu erledigen", "Erledigt" }));
        Assert.That(Abschluesse(mitte), Is.EqualTo(new[] { false, true }));
        Assert.That(Namen(ende), Is.EqualTo(new[] { "Zu erledigen" }));
        Assert.That(Abschluesse(ende), Is.EqualTo(new[] { true }));
    }

    [Test]
    public async Task Wenn_jb_ohne_Recht_ein_fremdes_ein_fehlendes_oder_ein_ungueltiges_Board_liest_dann_ist_es_gleich_nicht_gefunden()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var board = await welt.MiLegtAnAsync("Entwicklung");
        var ansehen = new BoardAnsehen(welt.Verbindung);

        var fremd = await ansehen.AusfuehrenAsync(welt.Jb, "entwicklung", new(null, false));
        var fehlt = await ansehen.AusfuehrenAsync(welt.Jb, "gibtsnicht", new(null, false));
        var ungueltig = await ansehen.AusfuehrenAsync(welt.Jb, "Ungültig!", new(null, false));
        var zuLang = await ansehen.AusfuehrenAsync(welt.Mi, "entwicklung" + new string('x', 40), new(null, false));

        Assert.That(new[] { fremd, fehlt, ungueltig, zuLang }, Is.All.EqualTo(new Boardleseergebnis.NichtGefunden()));
        await welt.GewaehreAsync(board, welt.Jb, (byte)Boardstufe.Eingeladen);
        var eingeladen = GefundeneSicht(await ansehen.AusfuehrenAsync(welt.Jb, "entwicklung", new(null, false)));
        Assert.That(eingeladen.Recht, Is.EqualTo(Boardstufe.Eingeladen), "Positivkontrolle: dasselbe Lesen mit Recht gelingt");
    }

    [Test]
    public async Task Wenn_der_Superadmin_ohne_Rechtezeile_liest_dann_ist_das_Board_gefunden_und_ein_geloeschtes_nicht()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var board = await welt.MiLegtAnAsync("Entwicklung");
        var ansehen = new BoardAnsehen(welt.Verbindung);

        var gefunden = GefundeneSicht(await ansehen.AusfuehrenAsync(welt.Superadmin, "entwicklung", new(null, false)));
        await welt.LoescheBoardAsync(board);
        var geloescht = await ansehen.AusfuehrenAsync(welt.Superadmin, "entwicklung", new(null, false));
        var geloeschtFuerMi = await ansehen.AusfuehrenAsync(welt.Mi, "entwicklung", new(null, false));

        Assert.That(gefunden.Recht, Is.EqualTo(Boardstufe.Administrator));
        Assert.That(geloescht, Is.EqualTo(new Boardleseergebnis.NichtGefunden()));
        Assert.That(geloeschtFuerMi, Is.EqualTo(new Boardleseergebnis.NichtGefunden()));
    }

    [Test]
    public async Task Wenn_die_Leseform_ungueltig_ist_dann_ist_das_Ergebnis_ungueltig_ohne_Datenbankzugriff()
    {
        const string unerreichbar = "Server=127.0.0.1,1;Database=x;User Id=x;Password=x;Connect Timeout=1;Encrypt=False";

        var mi = new AngemeldeterBenutzer(1, "mi", "mi", false, Sitzungswert.IdHashVon("sitzung"), false, null, Zugangsart.Sitzung);
        var board = await new BoardAnsehen(unerreichbar).AusfuehrenAsync(mi, "entwicklung", new("201", false));
        var seite = await new KartenSeiteLesen(unerreichbar).AusfuehrenAsync(mi, "entwicklung", "7", new("kaputt", false), new(null, false));
        var limit = await new KartenSeiteLesen(unerreichbar).AusfuehrenAsync(mi, "entwicklung", "7", new(null, false), new("0", false));

        Assert.That(board, Is.EqualTo(new Boardleseergebnis.FalscheLeseform(Leseformgrund.KartenProSpalte)));
        Assert.That(seite, Is.EqualTo(new Kartenseitenergebnis.FalscheLeseform(Leseformgrund.Cursor)));
        Assert.That(limit, Is.EqualTo(new Kartenseitenergebnis.FalscheLeseform(Leseformgrund.Limit)));
    }

    [TestCase("abc")]
    [TestCase("01")]
    [TestCase("2147483648")]
    public async Task Wenn_die_Spalte_keine_Zahl_ist_dann_geht_ihre_Form_allen_anderen_Pruefungen_und_dem_Datenzugriff_voraus(string spalte)
    {
        const string unerreichbar = "Server=127.0.0.1,1;Database=x;User Id=x;Password=x;Connect Timeout=1;Encrypt=False";
        var mi = new AngemeldeterBenutzer(1, "mi", "mi", false, Sitzungswert.IdHashVon("sitzung"), false, null, Zugangsart.Sitzung);

        var ergebnis = await new KartenSeiteLesen(unerreichbar).AusfuehrenAsync(mi, "entwicklung", spalte, new("kaputt", false), new("0", false));

        Assert.That(ergebnis, Is.EqualTo(new Kartenseitenergebnis.FalscheLeseform(Leseformgrund.Spalte)));
    }

    [Test]
    public async Task Wenn_die_Spalte_zu_einem_anderen_Board_gehoert_oder_entfernt_ist_dann_ist_sie_nicht_gefunden()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var entwicklung = await welt.MiLegtAnAsync("Entwicklung");
        var planung = await welt.MiLegtAnAsync("Planung");
        var lesen = new KartenSeiteLesen(welt.Verbindung);
        var fremdeSpalte = $"{Boardwelt.Spalte(planung, "Erledigt").Id}";

        var fremd = await lesen.AusfuehrenAsync(welt.Mi, "entwicklung", fremdeSpalte, new(null, false), new(null, false));
        await welt.EntferneSpalteAsync(entwicklung, "In Arbeit");
        var entfernt = await lesen.AusfuehrenAsync(welt.Mi, "entwicklung", $"{Boardwelt.Spalte(entwicklung, "In Arbeit").Id}",
            new(null, false), new(null, false));
        var eigene = await lesen.AusfuehrenAsync(welt.Mi, "planung", fremdeSpalte, new(null, false), new(null, false));
        var unsichtbar = await lesen.AusfuehrenAsync(welt.Jb, "planung", fremdeSpalte, new(null, false), new(null, false));

        Assert.That(fremd, Is.EqualTo(new Kartenseitenergebnis.NichtGefunden()));
        Assert.That(entfernt, Is.EqualTo(new Kartenseitenergebnis.NichtGefunden()));
        Assert.That(unsichtbar, Is.EqualTo(new Kartenseitenergebnis.NichtGefunden()));
        Assert.That(GefundeneSeite(eigene).Anzahl, Is.Zero, "Positivkontrolle: dieselbe Spalte auf ihrem Board");
    }

    [Test]
    public async Task Wenn_ein_Cursor_aus_In_Arbeit_fuer_Erledigt_kommt_dann_ist_das_Ergebnis_ungueltig()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var board = await welt.MiLegtAnAsync("Entwicklung");
        var ausInArbeit = new Kartencursor(Boardwelt.Spalte(board, "In Arbeit").Id, 10).AlsText();

        var ergebnis = await new KartenSeiteLesen(welt.Verbindung)
            .AusfuehrenAsync(welt.Mi, "entwicklung", $"{Boardwelt.Spalte(board, "Erledigt").Id}", new(ausInArbeit, false), new(null, false));

        Assert.That(ergebnis, Is.EqualTo(new Kartenseitenergebnis.FalscheLeseform(Leseformgrund.Cursor)));
    }

    [Test]
    public async Task Wenn_Erledigt_10000_Karten_hat_dann_liefert_die_Folge_aus_200_Seiten_jede_Karte_genau_einmal_mit_hoechstens_51_Zeilen()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var board = await welt.MiLegtAnAsync("Entwicklung");
        var aufgaben = await welt.PlatziereVieleAsync(board, "Erledigt", 10_000);
        var spalteId = Boardwelt.Spalte(board, "Erledigt").Id;
        var lesen = new KartenSeiteLesen(welt.Verbindung);

        var erste = (Boardleseergebnis.Gefunden)await new BoardAnsehen(welt.Verbindung).AusfuehrenAsync(welt.Mi, "entwicklung", new("50", false));
        var erledigt = erste.Sicht.Spalten.Letzte;
        var gelesen = AufgabenDer(erledigt.Seite).ToList();
        var zeilenJeAufruf = new List<long> { erste.GelieferteZeilen };
        var seiten = 1;
        var weiter = erledigt.Seite.Weiter;
        while (weiter is not null)
        {
            var folge = (Kartenseitenergebnis.Gefunden)await lesen.AusfuehrenAsync(welt.Mi, "entwicklung", $"{spalteId}",
                new(weiter.AlsText(), false), new("50", false));
            Assert.That(folge.Seite.Anzahl, Is.EqualTo(10_000));
            gelesen.AddRange(AufgabenDer(folge.Seite));
            zeilenJeAufruf.Add(folge.GelieferteZeilen);
            seiten++;
            weiter = folge.Seite.Weiter;
        }

        Assert.That(erledigt.Anzahl, Is.EqualTo(10_000));
        Assert.That(seiten, Is.EqualTo(200));
        Assert.That(gelesen, Is.EqualTo(aufgaben));
        Assert.That(zeilenJeAufruf.Skip(1), Is.All.LessThanOrEqualTo(51));
        Assert.That(zeilenJeAufruf[0], Is.LessThanOrEqualTo(3 * 51));
        Assert.That(zeilenJeAufruf.Max(), Is.GreaterThanOrEqualTo(51), "Positivkontrolle: der Zähler zählt die Karten mit");
    }

    [Test]
    public async Task Wenn_nach_der_ersten_Seite_eine_Karte_aus_der_Spalte_genommen_wird_dann_kommt_keine_doppelt_und_die_Folge_bricht_nicht_ab()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var board = await welt.MiLegtAnAsync("Entwicklung");
        var aufgaben = await welt.PlatziereVieleAsync(board, "Erledigt", 120);
        var spalteId = Boardwelt.Spalte(board, "Erledigt").Id;
        var lesen = new KartenSeiteLesen(welt.Verbindung);

        var erste = GefundeneSeite(await lesen.AusfuehrenAsync(welt.Mi, "entwicklung", $"{spalteId}", new(null, false), new("50", false)));
        await welt.EntferneAsync(aufgaben[49]);
        await welt.EntferneAsync(aufgaben[60]);
        var gelesen = AufgabenDer(erste).ToList();
        var weiter = erste.Weiter;
        while (weiter is not null)
        {
            var folge = GefundeneSeite(await lesen.AusfuehrenAsync(welt.Mi, "entwicklung", $"{spalteId}", new(weiter.AlsText(), false), new("50", false)));
            gelesen.AddRange(AufgabenDer(folge));
            weiter = folge.Weiter;
        }

        Assert.That(gelesen, Is.Unique);
        Assert.That(gelesen, Is.EqualTo(aufgaben.Where(aufgabe => aufgabe != aufgaben[60])));
    }

    private static Boardsicht GefundeneSicht(Boardleseergebnis ergebnis)
    {
        Assert.That(ergebnis, Is.TypeOf<Boardleseergebnis.Gefunden>());
        return ((Boardleseergebnis.Gefunden)ergebnis).Sicht;
    }

    private static Kartenseite GefundeneSeite(Kartenseitenergebnis ergebnis)
    {
        Assert.That(ergebnis, Is.TypeOf<Kartenseitenergebnis.Gefunden>());
        return ((Kartenseitenergebnis.Gefunden)ergebnis).Seite;
    }

    private static string[] Namen(Boardsicht sicht) => AlleSpalten(sicht).Select(spalte => spalte.Name).ToArray();

    private static int[] Anzahlen(Boardsicht sicht) => AlleSpalten(sicht).Select(spalte => spalte.Anzahl).ToArray();

    private static bool[] Abschluesse(Boardsicht sicht) => AlleSpalten(sicht).Select(spalte => spalte.IstAbschluss).ToArray();

    private static Kartencursor?[] Fortsetzungen(Boardsicht sicht) => AlleSpalten(sicht).Select(spalte => spalte.Seite.Weiter).ToArray();

    private static Guid[] Aufgaben(Boardsicht sicht, int spalte) =>
        AufgabenDer(sicht.Spalten[spalte].Seite).ToArray();

    private static List<Spaltensicht> AlleSpalten(Boardsicht sicht)
    {
        var spalten = new List<Spaltensicht>();
        foreach (var spalte in sicht.Spalten)
        {
            spalten.Add(spalte);
        }

        return spalten;
    }

    private static List<Guid> AufgabenDer(Kartenseite seite)
    {
        var aufgaben = new List<Guid>();
        foreach (var karte in seite.Karten)
        {
            aufgaben.Add(karte.Aufgabe);
        }

        return aufgaben;
    }
}
