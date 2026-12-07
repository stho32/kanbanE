using KanbanE.BL.Abfragen;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Bremse;
using KanbanE.BL.Benutzerverwaltung;
using KanbanE.BL.Benutzerverwaltung.Anmeldungen;
using KanbanE.BL.Benutzerverwaltung.Loeschen;
using KanbanE.BL.Boards;
using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.IntegrationTests.Boards.Rechte;
using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Personen;
using KanbanE.BL.Personen.Verzeichnis;

namespace KanbanE.BL.IntegrationTests.Benutzerverwaltung;

// R00095, Angriffsmatrix I0233 O6 bis O10 gegen SQL Server: die Liste nennt dem Superadmin an jeder gelöschten Person die Boards, die ihr Löschen verwaist hat
// und die noch immer keinen Administrator haben — mit dem Titel von heute, nach Titel geordnet, in einer Abfrage je Seite.
[TestFixture]
public sealed class PersonenlisteMitVerwaistenBoardsTests
{
    private const string MarkupTitel = "Archiv <b>2019</b>";

    // O6, O7 (a): tk verwaist Altsystem und das Archiv (Entwicklung nicht, mi verwaltet es mit), jb verwaist Zweitboard; „Spaeter“ verlor seinen Administrator
    // erst nach dem Löschen von tk und ohne Ereignis — es steht nirgends.
    [Test]
    public async Task Wenn_tk_und_jb_geloescht_sind_dann_traegt_jede_zeile_nur_die_boards_die_ihr_loeschen_verwaist_hat_und_noch_verwaist_sind()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        await LegeBoardsAnUndLoescheAsync(welt);

        var antwort = await LiesAsync(welt, welt.Sa);

        Assert.That(antwort.Titel("tk"), Is.EqualTo(new[] { "Altsystem", MarkupTitel }), "nach Titel geordnet, die Boards von tk");
        Assert.That(antwort.Titel("jb"), Is.EqualTo(new[] { "Zweitboard" }), "kein Board einer anderen Zeile");
        foreach (var kuerzel in new[] { "sa", "mi", "ab", "jk", "fr", "xa" })
        {
            Assert.That(antwort.HatFeld(kuerzel), Is.False, kuerzel + ": nicht gelöscht, das Feld fehlt (nicht leer)");
        }

        Assert.That(antwort.Alle(), Does.Not.Contain("Entwicklung").And.Not.Contain("Spaeter"));
        Assert.That(antwort.Lesezaehlung.Abfragen, Is.EqualTo(4), "zwei der Seite, eine der Anmeldungen, eine gebündelte der Boards für beide Gelöschten");
    }

    // O7 (a) bis (d): der Zustand des Boards folgt der Datenbank beim Lesen.
    [Test]
    public async Task Wenn_sich_die_boards_nach_dem_loeschen_aendern_dann_folgt_die_liste_dem_stand_der_datenbank()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var boards = await LegeBoardsAnUndLoescheAsync(welt);

        await welt.GibAsync(boards["Altsystem"], welt.Ab, Boardstufe.Administrator);
        Assert.That((await LiesAsync(welt, welt.Sa)).Titel("tk"), Is.EqualTo(new[] { MarkupTitel }), "(a) ein Administrator benannt: nur noch das Archiv");

        await Datenbank.FuehreAusAsync(welt.Verbindung, "UPDATE dbo.Board SET Titel = N'Archiv neu' WHERE Id = " + boards[MarkupTitel].Id + ";");
        Assert.That((await LiesAsync(welt, welt.Sa)).Titel("tk"), Is.EqualTo(new[] { "Archiv neu" }), "(d) der Titel von heute, nie der aus dem Ereignis");

        await Datenbank.FuehreAusAsync(welt.Verbindung, "UPDATE dbo.Board SET GeloeschtAm = SYSDATETIMEOFFSET() WHERE Id = " + boards[MarkupTitel].Id + ";");
        var ohneArchiv = await LiesAsync(welt, welt.Sa);
        Assert.That(ohneArchiv.Titel("tk"), Is.Empty, "(c) ein gelöschtes Board bleibt nicht stehen");
        Assert.That(ohneArchiv.HatFeld("tk"), Is.True, "(b) leer, nicht fehlend");
    }

    // O9 (a) bis (d): Ereignisse aus früheren Fassungen und mehrere Ereignisse zum selben Benutzer führen nie zu einem Fehler; das letzte zählt.
    [Test]
    public async Task Wenn_das_ereignis_kein_feld_eine_leere_liste_oder_ein_unbekanntes_board_traegt_dann_ist_die_zeile_leer_und_nichts_bricht()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var boards = await LegeBoardsAnUndLoescheAsync(welt);

        foreach (var (wert, erwartet) in new (string Wert, string[] Titel)[]
        {
            ("""{"kuerzel":"tk"}""", []), ("""{"kuerzel":"tk","verwaisteBoardIds":[]}""", []), ("""{"verwaisteBoardIds":[999999]}""", []),
            ($$"""{"verwaisteBoardIds":[{{boards["Altsystem"].Id}}]}""", ["Altsystem"])
        })
        {
            await FuegeGeloeschtEreignisAnAsync(welt, welt.Tk, wert);
            var titel = (await LiesAsync(welt, welt.Sa)).Titel("tk");
            Assert.That(titel, Is.EqualTo(erwartet), "das letzte Ereignis zählt: " + wert);
        }
    }

    // O10 und R00095 „Arbeit“: die Kennungen kommen aus den Zeilen der Seite, eine Abfrage für alle Gelöschten; ohne Gelöschte auf der Seite keine.
    [TestCase("Gone 01", "1", 1, 4)]
    [TestCase("Gone", "40", 30, 4)]
    [TestCase("Gone", "100", 30, 4)]
    [TestCase("Viel", "1", 1, 4)]
    [TestCase("Imhof", "1", 0, 3)]
    [TestCase("Imhof", "100", 0, 3)]
    public async Task Wenn_seiten_mit_0_1_oder_30_geloeschten_gelesen_werden_dann_kostet_der_superadmin_hoechstens_vier_und_ohne_geloeschte_drei_abfragen(string suchtext,
        string proSeite, int erwarteteGeloeschte, int erwarteteAbfragen)
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        await LegeDreissigGeloeschteMitJeEinemBoardAnAsync(welt);
        await LegeEinenGeloeschtenMitDreissigBoardsAnAsync(welt);

        var antwort = await LiesAsync(welt, welt.Sa, suchtext, proSeite);

        Assert.That(antwort.GeloeschteMitFeld, Is.EqualTo(erwarteteGeloeschte));
        Assert.That(antwort.Lesezaehlung.Abfragen, Is.EqualTo(erwarteteAbfragen));
        if (suchtext == "Viel")
        {
            Assert.That(antwort.Titel("vi"), Has.Count.EqualTo(30), "ein Gelöschter mit 30 Boards, weiter eine Abfrage");
        }
    }

    // O10: wer die Anmeldungen nicht sehen darf, löst keine Berührung von Ereignis oder Board aus, auch wenn die Seite Gelöschte trägt.
    [Test]
    public async Task Wenn_mi_oder_ein_key_die_liste_liest_dann_gibt_es_zwei_abfragen_und_keine_beruehrung_der_ereignisse()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        await LegeBoardsAnUndLoescheAsync(welt);
        using var zaehler = new Abfragezaehler(welt.Verbindung);

        var superadmin = await LiesAsync(welt, welt.Sa);
        var vorher = zaehler.Messe();
        var alsMi = await LiesAsync(welt, welt.Mi);
        var alsKeyDesSuperadmins = await LiesAsync(welt, welt.Sa with { Zugang = Zugangsart.Key });
        var alsKeyVonMi = await LiesAsync(welt, welt.Mi with { Zugang = Zugangsart.Key });
        var unterschied = Abfragezaehler.Unterschied(vorher, zaehler.Messe());

        Assert.That(superadmin.Lesezaehlung.Abfragen, Is.EqualTo(4));
        Assert.That(new[] { alsMi.Lesezaehlung.Abfragen, alsKeyDesSuperadmins.Lesezaehlung.Abfragen, alsKeyVonMi.Lesezaehlung.Abfragen }, Is.All.EqualTo(2));
        Assert.That(unterschied[Abfragezaehler.VerwaisteBoards], Is.Zero, "nichts gelesen, was nicht gesendet wird");
        Assert.That(vorher[Abfragezaehler.VerwaisteBoards], Is.EqualTo(1), "Positivkontrolle: der Zähler sieht die Abfrage der Boards beim Superadmin");
        Assert.That(new[] { alsMi.GeloeschteMitFeld, alsKeyDesSuperadmins.GeloeschteMitFeld, alsKeyVonMi.GeloeschteMitFeld }, Is.All.Zero);
    }

    private static async Task<Dictionary<string, Board>> LegeBoardsAnUndLoescheAsync(Rechtewelt welt)
    {
        var boards = new Dictionary<string, Board>
        {
            ["Altsystem"] = await welt.LegeBoardAnAsync(welt.Tk, "Altsystem"), [MarkupTitel] = await welt.LegeBoardAnAsync(welt.Tk, MarkupTitel),
            ["Entwicklung"] = await welt.LegeBoardAnAsync(welt.Tk, "Entwicklung"), ["Zweitboard"] = await welt.LegeBoardAnAsync(welt.Jb, "Zweitboard"),
            ["Spaeter"] = await welt.LegeBoardAnAsync(welt.Ab, "Spaeter")
        };
        await welt.GibAsync(boards["Entwicklung"], welt.Mi, Boardstufe.Administrator);
        await welt.GibAsync(boards["Spaeter"], welt.Tk, Boardstufe.Bearbeiten);
        await LoescheAsync(welt, "tk");
        await LoescheAsync(welt, "jb");
        await Datenbank.FuehreAusAsync(welt.Verbindung, "DELETE FROM dbo.BoardRecht WHERE BoardId = " + boards["Spaeter"].Id + " AND Stufe = 3;");
        return boards;
    }

    private static async Task LegeDreissigGeloeschteMitJeEinemBoardAnAsync(Rechtewelt welt)
    {
        for (var nummer = 1; nummer <= 30; nummer++)
        {
            var person = await welt.LegeBenutzerAnAsync($"g{nummer}", $"Gone {nummer:00}");
            await welt.LegeBoardAnAsync(person, $"Gone-Board {nummer:00}");
            await LoescheAsync(welt, $"g{nummer}");
        }
    }

    private static async Task LegeEinenGeloeschtenMitDreissigBoardsAnAsync(Rechtewelt welt)
    {
        var person = await welt.LegeBenutzerAnAsync("vi", "Viel Boards");
        for (var nummer = 1; nummer <= 30; nummer++)
        {
            await welt.LegeBoardAnAsync(person, $"Viel-Board {nummer:00}");
        }

        await LoescheAsync(welt, "vi");
    }

    private static async Task LoescheAsync(Rechtewelt welt, string kuerzel)
    {
        var ergebnis = await new BenutzerLoeschen(welt.Verbindung, welt.Uhr, new LeererEreignisverteiler(), new Fehlversuchsbremse(welt.Uhr)).LoescheAsync(welt.Sa, kuerzel, default);
        Assert.That(ergebnis, Is.TypeOf<Loeschergebnis.Geloescht>(), kuerzel);
    }

    private static Task FuegeGeloeschtEreignisAnAsync(Rechtewelt welt, AngemeldeterBenutzer benutzer, string neuerWert) => Datenbank.FuehreAusAsync(welt.Verbindung, $"""
        INSERT INTO dbo.BenutzerEreignis (BetroffenerBenutzerId, Zeitpunkt, GeschriebenAm, Nachgetragen, Art, NeuerWert)
             VALUES ({benutzer.Id}, SYSDATETIMEOFFSET(), SYSDATETIMEOFFSET(), 0, 'benutzer.geloescht', N'{neuerWert.Replace("'", "''")}');
        """);

    private static async Task<Gelesen> LiesAsync(Rechtewelt welt, AngemeldeterBenutzer aufrufer, string suchtext = "", string proSeite = "100")
    {
        var lesen = new PersonenlisteLesen(new PersonenLesen(new PersonenverzeichnisRepository(welt.Verbindung)), new AnmeldungsverzeichnisRepository(welt.Verbindung),
            new VerwaisteBoardsRepository(welt.Verbindung));
        var ergebnis = await lesen.AusfuehrenAsync(aufrufer, Abfragewert.Aus([suchtext]), Abfragewert.Aus([]), Abfragewert.Aus([]),
            Abfragewert.Aus([]), Abfragewert.Aus([proSeite]), default);
        return Gelesen.Aus(ergebnis);
    }

    // Je Zeile das Kürzel und, falls die Anmeldung das Feld trägt, die Titel der verwaisten Boards.
    private sealed record Gelesen(Dictionary<string, List<string>?> TitelJeKuerzel, Lesezaehlung Lesezaehlung)
    {
        public int GeloeschteMitFeld => TitelJeKuerzel.Values.Count(titel => titel is not null);

        public static Gelesen Aus(Personenlistenergebnis ergebnis)
        {
            var titelJeKuerzel = new Dictionary<string, List<string>?>();
            switch (ergebnis)
            {
                case Personenlistenergebnis.MitAnmeldungen mit:
                    var index = 0;
                    foreach (var zeile in mit.Seite)
                    {
                        titelJeKuerzel[zeile.Kuerzel] = TitelAus(mit.Anmeldungen[index]);
                        index++;
                    }

                    return new Gelesen(titelJeKuerzel, mit.Lesezaehlung);
                case Personenlistenergebnis.Oeffentlich oeffentlich:
                    foreach (var zeile in oeffentlich.Seite)
                    {
                        titelJeKuerzel[zeile.Kuerzel] = null;
                    }

                    return new Gelesen(titelJeKuerzel, oeffentlich.Lesezaehlung);
                default:
                    throw new AssertionException("Die Liste wurde abgewiesen: " + ergebnis);
            }
        }

        public bool HatFeld(string kuerzel) => TitelJeKuerzel[kuerzel] is not null;

        public List<string> Titel(string kuerzel) => TitelJeKuerzel[kuerzel] ?? [];

        public IEnumerable<string> Alle() => TitelJeKuerzel.Values.SelectMany(titel => titel ?? []);

        private static List<string>? TitelAus(Anmeldedaten? anmeldung)
        {
            if (anmeldung?.VerwaisteBoards is null)
            {
                return null;
            }

            var titel = new List<string>();
            foreach (var board in anmeldung.VerwaisteBoards)
            {
                titel.Add(board.Titel);
            }

            return titel;
        }
    }
}
