using KanbanE.AcceptanceTests.Testsprache.Personen;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Personen;

// R00095 (Kriterien „Sicht des Superadmin“, „Andere Zugänge“), Angriffsmatrix-I0233 Abschnitt O: die Zeile der gelöschten Person nennt dem Superadmin mit Sitzung
// die Boards, die ihr Löschen verwaist hat und die noch immer keinen Administrator haben; für jeden anderen Zugang fehlt das Feld samt Wert und Titel ganz.
[TestFixture]
[Category("Akzeptanz")]
public class VerwaisteBoardsInDerListeApiTests
{
    private static readonly string[] AlleBoardsTitel = [Personenverzeichnis.Altsystem, Personenverzeichnis.Archiv, Personenverzeichnis.Entwicklung];

    // Kriterium 1 und Kontrolle K6, O6, O8, O16: nur `al` trägt das Feld; es nennt Kurzname und Titel, in Titelreihenfolge, ohne „Entwicklung“.
    [TestCase("")]
    [TestCase("?filter=stillgelegte")]
    [TestCase("?filter=alle")]
    [TestCase("?q=lind")]
    [TestCase("?q=alind")]
    public async Task Wenn_der_superadmin_mit_sitzung_liest_dann_nennt_nur_die_zeile_von_al_ihre_verwaisten_boards_in_titelreihenfolge(string abfrage)
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenMitVerwaistenBoardsAsync();

        var antwort = await verzeichnis.WennDerSuperadminDieListeLiestAsync(abfrage);

        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        var anmeldung = Anmeldeangaben.Eintrag(antwort, "al")["anmeldung"];
        Assert.That(anmeldung.EnumerateObject().Select(feld => feld.Name),
            Is.EquivalentTo(new[] { "anmeldename", "zustand", "angelegtAm", "istSuperadmin", "verwaisteBoards" }), "genau fünf Schlüssel an der gelöschten Person");
        var boards = anmeldung.GetProperty("verwaisteBoards").EnumerateArray().ToList();
        Assert.That(boards.Select(board => board.GetProperty("titel").GetString()), Is.EqualTo(new[] { Personenverzeichnis.Altsystem, Personenverzeichnis.Archiv }),
            "nach Titel geordnet, der Titel wörtlich, „Entwicklung“ nicht");
        Assert.That(boards.Select(board => board.GetProperty("slug").GetString()),
            Is.EqualTo(new[] { verzeichnis.BoardKurznamen[Personenverzeichnis.Altsystem], verzeichnis.BoardKurznamen[Personenverzeichnis.Archiv] }));
        foreach (var board in boards)
        {
            Assert.That(board.EnumerateObject().Select(feld => feld.Name), Is.EquivalentTo(new[] { "slug", "titel" }), "keine innere Kennung");
        }

        foreach (var kuerzel in new[] { "sa", "mi", "jb" }.Where(kuerzel => Anmeldeangaben.Kuerzel(antwort).Contains(kuerzel)))
        {
            Assert.That(Anmeldeangaben.Eintrag(antwort, kuerzel)["anmeldung"].EnumerateObject().Select(feld => feld.Name),
                Is.EquivalentTo(new[] { "anmeldename", "zustand", "angelegtAm", "istSuperadmin" }), kuerzel + ": nicht gelöscht, das Feld fehlt, es ist nicht leer");
        }

        var andereEintraege = PersonenApi.Eintraege(antwort).Where(eintrag => eintrag["kuerzel"].GetString() != "al").Select(eintrag => eintrag.ToString()).ToList();
        Assert.That(string.Concat(andereEintraege), Does.Not.Contain("Altsystem").And.Not.Contain("Archiv"), "keine andere Zeile nennt ein verwaistes Board");
    }

    // Kriterium 2 und O7 (a), (b): ein Administrator beim Neuladen nimmt den Satz; ohne verwaiste Boards bleibt `[]` stehen (vorhanden, leer).
    [Test]
    public async Task Wenn_jb_administrator_von_altsystem_und_dann_auch_des_archivs_wird_dann_verschwinden_die_boards_aus_der_zeile_von_al_und_die_liste_bleibt_leer_statt_zu_fehlen()
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenMitVerwaistenBoardsAsync();
        await verzeichnis.GegebenJbAlsAdministratorAsync(Personenverzeichnis.Altsystem);

        var nachAltsystem = await verzeichnis.WennDerSuperadminDieListeLiestAsync("?q=lind");
        await verzeichnis.GegebenJbAlsAdministratorAsync(Personenverzeichnis.Archiv);
        var nachArchiv = await verzeichnis.WennDerSuperadminDieListeLiestAsync("?q=lind");

        Assert.That(TitelVonAl(nachAltsystem), Is.EqualTo(new[] { Personenverzeichnis.Archiv }));
        Assert.That(Anmeldeangaben.Eintrag(nachArchiv, "al")["anmeldung"].GetProperty("verwaisteBoards").GetRawText(), Is.EqualTo("[]"), "leer, nicht fehlend und nicht null");
    }

    // O7 (c): ein gelöschtes Board bleibt nicht stehen, auch nicht als Rest.
    [Test]
    public async Task Wenn_ein_verwaistes_board_geloescht_wird_dann_steht_es_nicht_mehr_in_der_zeile_von_al()
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenMitVerwaistenBoardsAsync();
        Assert.That(TitelVonAl(await verzeichnis.WennDerSuperadminDieListeLiestAsync("?q=lind")), Has.Length.EqualTo(2), "Positivkontrolle");

        await verzeichnis.GegebenGeloeschtAsync(Personenverzeichnis.Archiv);

        var antwort = await verzeichnis.WennDerSuperadminDieListeLiestAsync("?q=lind");
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        Assert.That(TitelVonAl(antwort), Is.EqualTo(new[] { Personenverzeichnis.Altsystem }));
    }

    // Kriterium „Andere Zugänge“, O1, O2: jeder andere Zugang bekommt dieselbe Antwort wie `mi` — ohne das Feld, ohne Titel, ohne Kurzname —, auch mit einer zweiten Sitzung oder
    // einem Key dazu; ein kaputter Bearer fällt nicht auf das Cookie zurück.
    [Test]
    public async Task Wenn_ein_anderer_zugang_als_der_superadmin_mit_sitzung_liest_dann_fehlt_das_feld_und_jeder_titel_in_jeder_zeile()
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenMitVerwaistenBoardsAsync();
        var (keyVonMi, keyDesSuperadmins) = await verzeichnis.GegebenKeysVonMiUndDemSuperadminAsync();
        var positivkontrolle = await verzeichnis.WennDerSuperadminDieListeLiestAsync();
        Assert.That(Anmeldeangaben.Lecks(positivkontrolle), Has.Some.Contains("verwaisteBoards"), "Positivkontrolle: die Abtastung sieht die Boards beim Superadmin");
        var oeffentlich = await verzeichnis.WennMiDieListeLiestAsync();

        var zugaenge = new List<(string Zugang, Apiantwort Antwort)>
        {
            ("mi mit Sitzung", oeffentlich),
            ("mi mit Key", await verzeichnis.WennMitKeyDieListeGelesenWirdAsync(keyVonMi)),
            ("Key des Superadmin", await verzeichnis.WennMitKeyDieListeGelesenWirdAsync(keyDesSuperadmins)),
            ("Sitzung des Superadmin und Key von mi", await verzeichnis.WennMitKeyDieListeGelesenWirdAsync(keyVonMi, "", verzeichnis.CookieDesSuperadmins)),
            ("Sitzung des Superadmin und Key des Superadmin", await verzeichnis.WennMitKeyDieListeGelesenWirdAsync(keyDesSuperadmins, "", verzeichnis.CookieDesSuperadmins)),
            ("Key des Superadmin mit Suche nach al", await verzeichnis.WennMitKeyDieListeGelesenWirdAsync(keyDesSuperadmins, "?q=alind"))
        };
        foreach (var (zugang, antwort) in zugaenge)
        {
            Assert.That(antwort.Status, Is.EqualTo(200), zugang + ": " + antwort.Inhalt);
            Assert.That(Anmeldeangaben.Lecks(antwort), Is.Empty, zugang);
        }

        foreach (var (zugang, antwort) in zugaenge.Take(5))
        {
            Assert.That(antwort.Inhalt, Is.EqualTo(oeffentlich.Inhalt), zugang + ": byte-gleich zur Antwort von mi");
        }

        var ohneAusweis = await verzeichnis.WennMitCookieDieListeGelesenWirdAsync(null);
        var kaputterBearerMitSitzung = await verzeichnis.WennMitKeyDieListeGelesenWirdAsync("Bearer kaputt", "", verzeichnis.CookieDesSuperadmins);
        var widerrufenerBearerMitSitzung = await verzeichnis.WennMitKeyDieListeGelesenWirdAsync(Personenverzeichnis.ErfundenerKey(keyDesSuperadmins), "", verzeichnis.CookieDesSuperadmins);
        foreach (var antwort in new[] { ohneAusweis, kaputterBearerMitSitzung, widerrufenerBearerMitSitzung })
        {
            Assert.That(antwort.Status, Is.EqualTo(401), antwort.Inhalt);
            Assert.That(Anmeldeangaben.Lecks(antwort), Is.Empty);
        }
    }

    // O1 (Passwortpflicht): vor jedem Lesen 403, auch mit vorhandenen verwaisten Boards.
    [Test]
    public async Task Wenn_ein_benutzer_unter_der_passwortpflicht_liest_dann_403_und_kein_titel()
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenMitVerwaistenBoardsAsync();
        var cookieVonJb = await KanbanE.AcceptanceTests.Testsprache.Benutzer.EingerichteteInstanz.MeldeAnAsync(verzeichnis.Instanz, "jbauer",
            KanbanE.AcceptanceTests.Testsprache.Benutzer.BenutzerAnlegen.PasswortVonJb);

        var antwort = await verzeichnis.WennMitCookieDieListeGelesenWirdAsync(cookieVonJb, "?q=lind");

        Assert.That(antwort.Status, Is.EqualTo(403), antwort.Inhalt);
        Assert.That(Anmeldeangaben.Lecks(antwort), Is.Empty);
    }

    // O3: nichts am Antwortverhalten zeigt, ob ein Board verwaist ist, existiert oder wie es heißt — Bytes, Köpfe und Abfragezahl gleich in drei Ständen.
    [Test]
    public async Task Wenn_mi_oder_ein_key_liest_dann_ist_die_antwort_in_jedem_stand_der_boards_byte_gleich_und_kostet_zwei_abfragen()
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenMitVerwaistenBoardsAsync();
        var (keyVonMi, keyDesSuperadmins) = await verzeichnis.GegebenKeysVonMiUndDemSuperadminAsync();

        async Task<List<Apiantwort>> LeseAllesAsync()
        {
            var antworten = new List<Apiantwort>();
            foreach (var abfrage in new[] { "", "?q=lind", "?filter=stillgelegte" })
            {
                antworten.Add(await verzeichnis.WennMiDieListeLiestAsync(abfrage));
                antworten.Add(await verzeichnis.WennMitKeyDieListeGelesenWirdAsync(keyVonMi, abfrage));
                antworten.Add(await verzeichnis.WennMitKeyDieListeGelesenWirdAsync(keyDesSuperadmins, abfrage));
            }

            return antworten;
        }

        var verwaist = await LeseAllesAsync();
        await verzeichnis.GegebenJbAlsAdministratorAsync(Personenverzeichnis.Altsystem);
        await verzeichnis.GegebenJbAlsAdministratorAsync(Personenverzeichnis.Archiv);
        var verwaltet = await LeseAllesAsync();
        await verzeichnis.GegebenGeloeschtAsync(Personenverzeichnis.Altsystem);
        await verzeichnis.GegebenGeloeschtAsync(Personenverzeichnis.Archiv);
        var geloescht = await LeseAllesAsync();

        for (var index = 0; index < verwaist.Count; index++)
        {
            foreach (var (stand, antworten) in new[] { ("alle Boards ohne Administrator", verwaist), ("beide mit Administrator", verwaltet), ("beide gelöscht", geloescht) })
            {
                Assert.That(antworten[index].Status, Is.EqualTo(200));
                Assert.That(antworten[index].Inhalt, Is.EqualTo(verwaist[index].Inhalt), stand + ", Antwort " + index);
                Assert.That(antworten[index].Kopfzeilen.Where(kopf => !kopf.StartsWith("date:", StringComparison.OrdinalIgnoreCase)),
                    Is.EqualTo(verwaist[index].Kopfzeilen.Where(kopf => !kopf.StartsWith("date:", StringComparison.OrdinalIgnoreCase))), stand + ": die Köpfe");
            }
        }

        var protokoll = await verzeichnis.ProtokollNachAsync("personen.gelesen", verwaist.Count * 3);
        var gelesen = protokoll.Where(zeile => zeile.Ereignis == "personen.gelesen").ToList();
        Assert.That(gelesen, Has.Count.EqualTo(verwaist.Count * 3));
        Assert.That(gelesen.Select(zeile => zeile.Text("abfragen")), Is.All.EqualTo("2"), "genau zwei Abfragen, in jedem Stand");
    }

    // O4: die Suche läuft über Name und Kürzel, beim Superadmin zusätzlich über den Anmeldenamen — nie über Titel oder Kurznamen der Boards.
    [TestCase("Altsystem")]
    [TestCase("altsystem")]
    [TestCase("Archiv")]
    [TestCase("2019")]
    [TestCase("<b>")]
    [TestCase("Entwicklung")]
    public async Task Wenn_nach_einem_boardtitel_gesucht_wird_dann_findet_ihn_kein_zugang_und_die_antwort_gleicht_einem_suchtext_ohne_treffer(string suchtext)
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenMitVerwaistenBoardsAsync();
        var (keyVonMi, keyDesSuperadmins) = await verzeichnis.GegebenKeysVonMiUndDemSuperadminAsync();
        var gesucht = "?q=" + Uri.EscapeDataString(suchtext);
        var ohneTreffer = "?q=" + new string('q', suchtext.Length);

        foreach (var (zugang, treffer, leer) in new (string, Apiantwort, Apiantwort)[]
        {
            ("mi mit Sitzung", await verzeichnis.WennMiDieListeLiestAsync(gesucht), await verzeichnis.WennMiDieListeLiestAsync(ohneTreffer)),
            ("mi mit Key", await verzeichnis.WennMitKeyDieListeGelesenWirdAsync(keyVonMi, gesucht), await verzeichnis.WennMitKeyDieListeGelesenWirdAsync(keyVonMi, ohneTreffer)),
            ("Key des Superadmin", await verzeichnis.WennMitKeyDieListeGelesenWirdAsync(keyDesSuperadmins, gesucht),
                await verzeichnis.WennMitKeyDieListeGelesenWirdAsync(keyDesSuperadmins, ohneTreffer)),
            ("Superadmin mit Sitzung", await verzeichnis.WennDerSuperadminDieListeLiestAsync(gesucht), await verzeichnis.WennDerSuperadminDieListeLiestAsync(ohneTreffer))
        })
        {
            Assert.That(treffer.Status, Is.EqualTo(200), zugang + ": " + treffer.Inhalt);
            Assert.That(PersonenApi.Zahl(treffer, "gesamt"), Is.Zero, zugang);
            Assert.That(treffer.Inhalt, Is.EqualTo(leer.Inhalt), zugang);
        }

        var positivkontrolle = await verzeichnis.WennDerSuperadminDieListeLiestAsync("?q=lind");
        Assert.That(Anmeldeangaben.Kuerzel(positivkontrolle), Is.EqualTo(new[] { "al" }), "Positivkontrolle: die Suche nach dem Namen trifft");
    }

    // O5: unbekannte Abfrageschlüssel öffnen nichts und verändern nichts.
    [TestCase("?include=verwaisteBoards")]
    [TestCase("?boards=1")]
    [TestCase("?fields=anmeldung.verwaisteBoards")]
    [TestCase("?expand=boards")]
    [TestCase("?verwaist=true")]
    public async Task Wenn_ein_unbekannter_abfrageschluessel_mitkommt_dann_aendert_sich_die_antwort_fuer_keinen_zugang(string zusatz)
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenMitVerwaistenBoardsAsync();
        var (keyVonMi, keyDesSuperadmins) = await verzeichnis.GegebenKeysVonMiUndDemSuperadminAsync();

        foreach (var (zugang, mit, ohne) in new (string, Apiantwort, Apiantwort)[]
        {
            ("mi", await verzeichnis.WennMiDieListeLiestAsync(zusatz), await verzeichnis.WennMiDieListeLiestAsync()),
            ("Key des Superadmin", await verzeichnis.WennMitKeyDieListeGelesenWirdAsync(keyDesSuperadmins, zusatz), await verzeichnis.WennMitKeyDieListeGelesenWirdAsync(keyDesSuperadmins)),
            ("Key von mi", await verzeichnis.WennMitKeyDieListeGelesenWirdAsync(keyVonMi, zusatz), await verzeichnis.WennMitKeyDieListeGelesenWirdAsync(keyVonMi)),
            ("Superadmin", await verzeichnis.WennDerSuperadminDieListeLiestAsync(zusatz), await verzeichnis.WennDerSuperadminDieListeLiestAsync())
        })
        {
            Assert.That(mit.Status, Is.EqualTo(200), zugang);
            Assert.That(mit.Inhalt, Is.EqualTo(ohne.Inhalt), zugang);
        }
    }

    // O14: das Protokoll nennt weder Titel noch Kurzname noch Kennung eines Boards; die Zahl der Abfragen ist die einzige Spur (4 beim Superadmin).
    [Test]
    public async Task Wenn_der_superadmin_die_liste_mit_verwaisten_boards_liest_dann_steht_kein_board_im_protokoll()
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenMitVerwaistenBoardsAsync();
        var (keyVonMi, _) = await verzeichnis.GegebenKeysVonMiUndDemSuperadminAsync();

        var antwort = await verzeichnis.WennDerSuperadminDieListeLiestAsync("?q=Altsystem%0A");
        await verzeichnis.WennDerSuperadminDieListeLiestAsync("?q=lind");
        await verzeichnis.WennMiDieListeLiestAsync("?q=lind");
        var protokoll = await verzeichnis.ProtokollNachAsync("personen.gelesen", 2);

        Assert.That(antwort.Status, Is.EqualTo(400), "ein Zeilenumbruch im Suchtext ist ungültig");
        var gelesen = protokoll.Where(zeile => zeile.Ereignis == "personen.gelesen").ToList();
        Assert.That(gelesen.Select(zeile => zeile.Text("abfragen")), Is.EqualTo(new[] { "4", "2" }), "Superadmin 4 (zwei der Seite, Anmeldungen, Boards), mi 2");
        foreach (var zeile in gelesen)
        {
            Assert.That(zeile.Roh, Does.Not.Contain("Altsystem").IgnoreCase.And.Not.Contain("Archiv").IgnoreCase.And.Not.Contain("2019")
                .And.Not.Contain(verzeichnis.BoardKurznamen[Personenverzeichnis.Archiv]));
        }

        Assert.That(keyVonMi, Is.Not.Empty);
        var alleZeilen = string.Join('\n', verzeichnis.RoheProtokollzeilen().Where(zeile => zeile.Contains("personen.gelesen", StringComparison.Ordinal)
            || zeile.Contains("lesen.suche-ungueltig", StringComparison.Ordinal)));
        Assert.That(alleZeilen, Does.Not.Contain("Altsystem").IgnoreCase.And.Not.Contain("Archiv").IgnoreCase);
    }

    // O15: es gibt keinen neuen Weg zu den Boards einer gelöschten Person; die Auswahlwege und die bestehende Verwaltungsliste bleiben wie sie sind.
    [Test]
    public async Task Wenn_ein_weg_zu_den_boards_einer_person_erraten_wird_dann_gibt_es_ihn_nicht_und_die_auswahlwege_kennen_keine_boards()
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenMitVerwaistenBoardsAsync();
        var (keyVonMi, keyDesSuperadmins) = await verzeichnis.GegebenKeysVonMiUndDemSuperadminAsync();

        foreach (var pfad in new[] { "/api/personen/al/boards", "/api/benutzer/al/boards", "/api/personen/al/verwaiste-boards", "/api/verwaiste-boards" })
        {
            var antwort = await verzeichnis.SendeAsync(new Apianfrage(HttpMethod.Get, pfad, Cookie: verzeichnis.CookieDesSuperadmins));
            Assert.That(antwort.Status, Is.EqualTo(404).Or.EqualTo(405), pfad);
            Assert.That(Anmeldeangaben.Lecks(antwort), Is.Empty, pfad);
        }

        foreach (var antwort in new[]
        {
            await verzeichnis.WennMiSuchtAsync("?q=al"), await verzeichnis.WennDerSuperadminSuchtAsync("?q=al"), await verzeichnis.WennMitKeyGesuchtWirdAsync(keyDesSuperadmins, "?q=al"),
            await verzeichnis.WennMitKeyGesuchtWirdAsync(keyVonMi, "?q=al"), await verzeichnis.SendeAsync(new Apianfrage(HttpMethod.Get, "/api/benutzer-suche?q=al", Cookie: verzeichnis.CookieDesSuperadmins))
        })
        {
            Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
            Assert.That(Anmeldeangaben.Lecks(antwort), Is.Empty, "die Auswahlsuche kennt weder Anmeldung noch Boards");
        }

        var verwaltung = await verzeichnis.SendeAsync(new Apianfrage(HttpMethod.Get, "/api/benutzer?q=alind", Cookie: verzeichnis.CookieDesSuperadmins));
        Assert.That(verwaltung.Status, Is.EqualTo(200), "Positivkontrolle: die bestehende Verwaltungsliste des Superadmin");
        Assert.That(verwaltung.Inhalt, Does.Contain("Altsystem"), "sie nennt die Boards weiter, unverändert");
    }

    // O11 (Umkehrung der Schreibrichtung): ein Titel mit U+202E ist gar nicht anlegbar — die Zeichenregel der Titel weist ihn ab, die Liste bekommt ihn nie zu sehen;
    // `bdi` im Satz bleibt trotzdem, weil die Regel nicht jedes Steuerzeichen der Zukunft kennt.
    [TestCase("\u202Eevil")]
    [TestCase("evil\u2067")]
    public async Task Wenn_ein_boardtitel_ein_zeichen_zur_umkehr_der_schreibrichtung_traegt_dann_wird_das_board_nicht_angelegt(string titel)
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenAsync();

        var antwort = await verzeichnis.SendeAsync(new Apianfrage(HttpMethod.Post, "/api/boards", System.Text.Json.JsonSerializer.Serialize(new { titel }), "application/json",
            verzeichnis.CookieVonMi));

        Assert.That(antwort.Status, Is.EqualTo(400), antwort.Inhalt);
    }

    private static string[] TitelVonAl(Apiantwort antwort) =>
        Anmeldeangaben.Eintrag(antwort, "al")["anmeldung"].GetProperty("verwaisteBoards").EnumerateArray()
            .Select(board => board.GetProperty("titel").GetString() ?? "").ToArray();
}
