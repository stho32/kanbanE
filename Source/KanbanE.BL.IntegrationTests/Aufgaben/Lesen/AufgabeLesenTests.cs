using KanbanE.BL.Nummernkreise;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.IntegrationTests.Boards;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Lesen;

[TestFixture]
public sealed class AufgabeLesenTests
{
    [Test]
    public async Task Wenn_mi_eine_Aufgabe_auf_Entwicklung_und_Personal_liest_dann_nennt_das_Bild_nur_Entwicklung_und_der_Superadmin_beide()
    {
        await using var welt = await Aufgabenlesewelt.AnlegenAsync();
        var login = await welt.LegeAnAsync(welt.Entwicklung, "Login reparieren", "In Arbeit", "mi");
        var rechnung = await welt.LegeAnAsync(welt.Entwicklung, "Rechnung prüfen", "Zu erledigen");
        await welt.LegeAuchAufAsync(welt.Personal, "In Arbeit", rechnung);

        var eins = Aufgabenlesewelt.Gelesen(await welt.LiestAsync(welt.Welt.Mi, login.ToString()));
        var zwei = Aufgabenlesewelt.Gelesen(await welt.LiestAsync(welt.Welt.Mi, rechnung.ToString()));
        var zweiAlsSuperadmin = Aufgabenlesewelt.Gelesen(await welt.LiestAsync(welt.Welt.Superadmin, rechnung.ToString()));

        Assert.That(eins.Kopf, Is.EqualTo(new Aufgabenkopf(new Aufgabenkennung(login), new Aufgabennummer(Nummernkreisart.Eigen, "entwicklung", 1), "Login reparieren", "", 1)));
        Assert.That(Aufgabenlesewelt.Zustaendige(eins), Is.EqualTo(new[] { "mi|Mira Imhof" }));
        Assert.That(Aufgabenlesewelt.Boards(eins), Is.EqualTo(new[] { "entwicklung|Entwicklung|In Arbeit" }));
        Assert.That(Namen(eins.Ansichten), Is.EqualTo(new[] { "inhalt", "zeiten", "details", "verlauf" }));
        Assert.That(Aufgabenlesewelt.Boards(zwei), Is.EqualTo(new[] { "entwicklung|Entwicklung|Zu erledigen" }));
        Assert.That(Aufgabenlesewelt.Zustaendige(zwei), Is.Empty);
        Assert.That(Aufgabenlesewelt.Boards(zweiAlsSuperadmin),
            Is.EqualTo(new[] { "entwicklung|Entwicklung|Zu erledigen", "personal|Personal|In Arbeit" }));
    }

    [Test]
    public async Task Wenn_eine_Aufgabe_unbekannt_fremd_auf_geloeschtem_Board_oder_ohne_Platz_ist_dann_ist_sie_fuer_mi_und_jb_gleich_nicht_gefunden()
    {
        await using var welt = await Aufgabenlesewelt.AnlegenAsync();
        var gehalt = await welt.LegeAnAsync(welt.Personal, "Gehalt prüfen", "Zu erledigen");
        var archiv = await Aufgabenlesewelt.LegeBoardAnAsync(welt.Welt, "Archiv");
        await welt.Welt.GewaehreAsync(archiv, welt.Welt.Mi, 2);
        await welt.Welt.GewaehreAsync(archiv, welt.Welt.Jb, 1);
        var imArchiv = await welt.LegeAnAsync(archiv, "Archiviert", "Zu erledigen");
        await welt.Welt.LoescheBoardAsync(archiv);
        var ohnePlatz = await welt.LegeOhnePlatzAnAsync("Ohne Platz");
        await welt.Welt.GewaehreAsync(welt.Entwicklung, welt.Welt.Jb, 1);
        string[] kennungen =
        [
            gehalt.ToString(), Guid.NewGuid().ToString(), imArchiv.ToString(), ohnePlatz.ToString(),
            gehalt.ToString().ToUpperInvariant(), Guid.NewGuid().ToString().ToUpperInvariant()
        ];

        foreach (var leser in new[] { welt.Welt.Mi, welt.Welt.Jb })
        {
            foreach (var kennung in kennungen)
            {
                var ergebnis = await welt.LiestAsync(leser, kennung);

                Assert.That(ergebnis, Is.TypeOf<Aufgabenleseergebnis.KeineSichtbareAufgabe>(), $"{leser.Kuerzel} {kennung}");
                Assert.That(Aufgabenlesewelt.Mass(ergebnis).Abfragen, Is.EqualTo(2),
                    $"zwei Abfragen, die Plätze und die Frage nach der eigenen Aufgabe ohne Board — gleich viele für Verborgenes und Unbekanntes: {leser.Kuerzel} {kennung}");
            }
        }
    }

    [Test]
    public async Task Wenn_der_Superadmin_eine_Aufgabe_ohne_nicht_geloeschtes_Board_liest_dann_bekommt_er_sie_mit_leerer_Boardliste_und_mi_als_Dritter_nicht_gefunden()
    {
        // ADR-0123 Nachtrag (PO #128, Zeilen 591 bis 593; löst PO #93 Zeile 517 ab): „ohne Board“ heißt auf keinem nicht gelöschten Board. Die Aufgabe nur auf einem gelöschten Board
        // liest der Superadmin deshalb mit leerer Boardliste; ein Dritter (mi hat sie nicht angelegt) bekommt sie wie jede unbekannte nicht gefunden.
        await using var welt = await Aufgabenlesewelt.AnlegenAsync();
        var archiv = await Aufgabenlesewelt.LegeBoardAnAsync(welt.Welt, "Archiv");
        var imArchiv = await welt.LegeAnAsync(archiv, "Archiviert", "Zu erledigen");
        await welt.Welt.LoescheBoardAsync(archiv);
        var ohnePlatz = await welt.LegeOhnePlatzAnAsync("Ohne Platz");

        var geloeschtFuerSuperadmin = Aufgabenlesewelt.Gelesen(await welt.LiestAsync(welt.Welt.Superadmin, imArchiv.ToString()));
        var geloeschtFuerMi = await welt.LiestAsync(welt.Welt.Mi, imArchiv.ToString());
        var ohne = Aufgabenlesewelt.Gelesen(await welt.LiestAsync(welt.Welt.Superadmin, ohnePlatz.ToString()));
        var unbekannt = await welt.LiestAsync(welt.Welt.Superadmin, Guid.NewGuid().ToString());

        Assert.That(geloeschtFuerMi, Is.TypeOf<Aufgabenleseergebnis.KeineSichtbareAufgabe>());
        Assert.That(geloeschtFuerSuperadmin.Kopf.Titel, Is.EqualTo("Archiviert"));
        Assert.That(Aufgabenlesewelt.Boards(geloeschtFuerSuperadmin), Is.Empty, "die Antwort nennt das gelöschte Board nicht");
        Assert.That(Aufgabenlesewelt.Boards(ohne), Is.Empty);
        Assert.That(ohne.Kopf.Titel, Is.EqualTo("Ohne Platz"));
        Assert.That(unbekannt, Is.TypeOf<Aufgabenleseergebnis.KeineSichtbareAufgabe>());
    }

    [Test]
    public async Task Wenn_die_Kennung_in_Grossbuchstaben_kommt_dann_ist_das_Bild_dasselbe_und_eine_andere_Form_liest_nichts()
    {
        await using var welt = await Aufgabenlesewelt.AnlegenAsync();
        var login = await welt.LegeAnAsync(welt.Entwicklung, "Login reparieren", "In Arbeit", "mi");

        var klein = Aufgabenlesewelt.Gelesen(await welt.LiestAsync(welt.Welt.Mi, login.ToString()));
        var gross = Aufgabenlesewelt.Gelesen(await welt.LiestAsync(welt.Welt.Mi, login.ToString().ToUpperInvariant()));
        var ohneBindestriche = await welt.LiestAsync(welt.Welt.Mi, login.ToString("N"));
        var mitKlammern = await welt.LiestAsync(welt.Welt.Mi, login.ToString("B"));

        Assert.That(gross.Kopf, Is.EqualTo(klein.Kopf));
        Assert.That(gross.Kopf.Kennung.Text, Is.EqualTo(login.ToString()));
        Assert.That(ohneBindestriche, Is.TypeOf<Aufgabenleseergebnis.UngueltigeAufgabenkennung>());
        Assert.That(mitKlammern, Is.TypeOf<Aufgabenleseergebnis.UngueltigeAufgabenkennung>());
    }

    [TestCase(1)]
    [TestCase(10)]
    [TestCase(30)]
    public async Task Wenn_die_Aufgabe_viele_Zustaendige_Labels_und_Boards_hat_dann_kostet_das_Lesen_immer_fuenf_Abfragen(int anzahl)
    {
        await using var welt = await Aufgabenlesewelt.AnlegenAsync();
        var aufgabe = await welt.LegeAnAsync(welt.Entwicklung, "Viele", "In Arbeit");
        await welt.GibZustaendigeAsync(aufgabe, anzahl);
        await welt.GibLabelsAsync(aufgabe, Math.Min(anzahl, 20));
        var sichtbare = 1;
        for (var nummer = 2; nummer <= anzahl; nummer++)
        {
            var board = await Aufgabenlesewelt.LegeBoardAnAsync(welt.Welt, $"Board {nummer:00}");
            await welt.LegeAuchAufAsync(board, "Zu erledigen", aufgabe);
            var istSichtbar = nummer % 2 == 0;
            if (istSichtbar)
            {
                await welt.Welt.GewaehreAsync(board, welt.Welt.Mi, 1);
                sichtbare++;
            }
        }

        var ergebnis = await welt.LiestAsync(welt.Welt.Mi, aufgabe.ToString());

        var bild = Aufgabenlesewelt.Gelesen(ergebnis);
        Assert.That(bild.Zustaendige.Zustaendigenanzahl, Is.EqualTo(anzahl));
        Assert.That(bild.Boards.Platzanzahl, Is.EqualTo(sichtbare));
        Assert.That(Aufgabenlesewelt.Boards(bild), Is.Ordered, "nach Titel");
        Assert.That(bild.Felder.Labels.Labelanzahl, Is.EqualTo(Math.Min(anzahl, 20)));
        Assert.That(Aufgabenlesewelt.Mass(ergebnis).Abfragen, Is.EqualTo(9), "Sichtbarkeit, Kopf, Zuständige, Felder (R00045), Herkunft (B0538), Signale (B0588), Commits (B1405), Teilaufgaben (R00051), Abhängigkeiten (I0109, eine Anweisung für alle drei Sichten)");
    }

    // B0941 (R00096 K3, Angriffsmatrix I0106 W2): die Leseantwort nennt je Zuständige, ob sie stillgelegt ist; die Zahl der Abfragen bleibt gleich.
    [TestCase(0, 0)]
    [TestCase(1, 0)]
    [TestCase(1, 1)]
    [TestCase(20, 0)]
    [TestCase(20, 20)]
    public async Task W2_Wenn_die_Aufgabe_0_1_oder_20_Zustaendige_hat_davon_stillgelegte_dann_nennt_das_Lesen_stillgelegt_und_kostet_immer_sieben_Abfragen(
        int anzahl, int stillgelegte)
    {
        await using var welt = await Aufgabenlesewelt.AnlegenAsync();
        var aufgabe = await welt.LegeAnAsync(welt.Entwicklung, "Viele", "In Arbeit");
        await welt.GibZustaendigeAsync(aufgabe, anzahl);
        await Datenbank.FuehreAusAsync(welt.Welt.Verbindung, $"""
            UPDATE TOP ({stillgelegte}) dbo.Person
               SET StillgelegtAm = SYSDATETIMEOFFSET()
             WHERE Kuerzel LIKE N'z[0-9][0-9][0-9]';
            """);

        var ergebnis = await welt.LiestAsync(welt.Welt.Mi, aufgabe.ToString());

        var zustaendige = Aufgabenlesewelt.ZustaendigeMitStatus(Aufgabenlesewelt.Gelesen(ergebnis));
        Assert.That(zustaendige, Has.Length.EqualTo(anzahl));
        Assert.That(zustaendige.Count(zeile => zeile.EndsWith("|True", StringComparison.Ordinal)), Is.EqualTo(stillgelegte));
        Assert.That(zustaendige.Count(zeile => zeile.EndsWith("|False", StringComparison.Ordinal)), Is.EqualTo(anzahl - stillgelegte));
        Assert.That(Aufgabenlesewelt.Mass(ergebnis).Abfragen, Is.EqualTo(9), "keine Abfrage je Zuständige");
    }

    // B0538 (R00047, Angriffsmatrix I0108 E8, E9): Herkunft per Id mit dem heutigen Kürzel, binär nach Kürzel, dann Verweis.
    [TestCase(0)]
    [TestCase(1)]
    [TestCase(20)]
    public async Task Wenn_die_Aufgabe_0_1_oder_20_Herkuenfte_hat_dann_kostet_das_Lesen_sechs_Abfragen(int anzahl)
    {
        await using var welt = await Aufgabenlesewelt.AnlegenAsync();
        var aufgabe = await welt.LegeAnAsync(welt.Entwicklung, "Herkunft", "In Arbeit");
        var kd = await welt.RegistriereAsync("kd", "kanbanD");
        await welt.GibHerkunftAsync(aufgabe, kd, Enumerable.Range(1, anzahl).Select(nummer => $"h{nummer:00}").ToArray());

        var ergebnis = await welt.LiestAsync(welt.Welt.Mi, aufgabe.ToString());

        Assert.That(Aufgabenlesewelt.Herkunft(Aufgabenlesewelt.Gelesen(ergebnis)), Has.Length.EqualTo(anzahl));
        Assert.That(Aufgabenlesewelt.Mass(ergebnis).Abfragen, Is.EqualTo(9));
    }

    [Test]
    public async Task Wenn_Herkuenfte_gelesen_werden_dann_binaer_nach_Kuerzel_dann_Verweis_und_mit_dem_heutigen_Kuerzel()
    {
        await using var welt = await Aufgabenlesewelt.AnlegenAsync();
        var aufgabe = await welt.LegeAnAsync(welt.Entwicklung, "Herkunft", "In Arbeit");
        var kd = await welt.RegistriereAsync("kd", "kanbanD");
        var gw = await welt.RegistriereAsync("gw", "gitreviewA");
        await welt.GibHerkunftAsync(aufgabe, kd, "i0007", "R00014", "I0007", "Straße", "STRASSE");
        await welt.GibHerkunftAsync(aufgabe, gw, "9");

        var vorher = Aufgabenlesewelt.Herkunft(Aufgabenlesewelt.Gelesen(await welt.LiestAsync(welt.Welt.Mi, aufgabe.ToString())));
        await Datenbank.FuehreAusAsync(welt.Welt.Verbindung, "UPDATE dbo.Anwendung SET Kuerzel = 'kdx' WHERE Kuerzel = 'kd';");
        var nachher = Aufgabenlesewelt.Herkunft(Aufgabenlesewelt.Gelesen(await welt.LiestAsync(welt.Welt.Mi, aufgabe.ToString())));

        Assert.That(vorher, Is.EqualTo(new[] { "gw:9", "kd:I0007", "kd:R00014", "kd:STRASSE", "kd:Straße", "kd:i0007" }));
        Assert.That(nachher, Is.EqualTo(new[] { "gw:9", "kdx:I0007", "kdx:R00014", "kdx:STRASSE", "kdx:Straße", "kdx:i0007" }),
            "Verweis per Id: das Kürzel ist das heutige, die Aufgabe blieb unverändert");
    }

    [Test]
    public async Task Wenn_die_Titel_anders_geordnet_sind_als_die_Adressen_dann_kommen_die_Boards_nach_Titel()
    {
        await using var welt = await Aufgabenlesewelt.AnlegenAsync();
        var aufgabe = await welt.LegeAnAsync(welt.Entwicklung, "Quer", "In Arbeit");
        var zebra = await Aufgabenlesewelt.LegeBoardAnAsync(welt.Welt, "Zebra");
        var mitte = await Aufgabenlesewelt.LegeBoardAnAsync(welt.Welt, "Mitte");
        await Datenbank.FuehreAusAsync(welt.Welt.Verbindung, $"""
            UPDATE dbo.Board SET Slug = N'alpha' WHERE Id = {zebra.Id};
            UPDATE dbo.Board SET Slug = N'beta' WHERE Id = {mitte.Id};
            """);
        foreach (var board in new[] { zebra, mitte })
        {
            await welt.LegeAuchAufAsync(board, "Zu erledigen", aufgabe);
            await welt.Welt.GewaehreAsync(board, welt.Welt.Mi, 1);
        }

        var bild = Aufgabenlesewelt.Gelesen(await welt.LiestAsync(welt.Welt.Mi, aufgabe.ToString()));

        Assert.That(Aufgabenlesewelt.Boardtitel(bild), Is.EqualTo(new[] { "Entwicklung", "Mitte", "Zebra" }),
            "Zebra liegt unter dem Slug alpha, Mitte unter beta: nach Titel, nicht nach Slug");
    }

    [Test]
    public async Task Wenn_mi_das_Recht_verliert_oder_jb_es_bekommt_dann_gilt_das_beim_naechsten_Lesen_sofort()
    {
        await using var welt = await Aufgabenlesewelt.AnlegenAsync();
        var rechnung = await welt.LegeAnAsync(welt.Entwicklung, "Rechnung prüfen", "In Arbeit");
        await welt.LegeAuchAufAsync(welt.Personal, "In Arbeit", rechnung);
        var gehalt = await welt.LegeAnAsync(welt.Personal, "Gehalt prüfen", "Zu erledigen");

        var vorher = await welt.LiestAsync(welt.Welt.Mi, rechnung.ToString());
        await welt.Welt.EntziehAsync(welt.Entwicklung, welt.Welt.Mi);
        var nachEntzug = await welt.LiestAsync(welt.Welt.Mi, rechnung.ToString());
        var jbVorher = await welt.LiestAsync(welt.Welt.Jb, gehalt.ToString());
        await welt.Welt.GewaehreAsync(welt.Personal, welt.Welt.Jb, 1);
        var jbEingeladen = await welt.LiestAsync(welt.Welt.Jb, gehalt.ToString());

        Assert.That(vorher, Is.TypeOf<Aufgabenleseergebnis.AufgabeGelesen>());
        Assert.That(nachEntzug, Is.TypeOf<Aufgabenleseergebnis.KeineSichtbareAufgabe>());
        Assert.That(jbVorher, Is.TypeOf<Aufgabenleseergebnis.KeineSichtbareAufgabe>());
        Assert.That(Aufgabenlesewelt.Boards(Aufgabenlesewelt.Gelesen(jbEingeladen)), Is.EqualTo(new[] { "personal|Personal|Zu erledigen" }));
    }

    [Test]
    public async Task Wenn_die_einzige_sichtbare_Platzierung_auf_einem_geloeschten_Board_liegt_dann_ist_die_Aufgabe_nicht_gefunden()
    {
        await using var welt = await Aufgabenlesewelt.AnlegenAsync();
        var rechnung = await welt.LegeAnAsync(welt.Entwicklung, "Rechnung prüfen", "In Arbeit");
        await welt.LegeAuchAufAsync(welt.Personal, "In Arbeit", rechnung);

        await welt.Welt.LoescheBoardAsync(welt.Entwicklung);
        var mi = await welt.LiestAsync(welt.Welt.Mi, rechnung.ToString());
        var superadmin = Aufgabenlesewelt.Gelesen(await welt.LiestAsync(welt.Welt.Superadmin, rechnung.ToString()));

        Assert.That(mi, Is.TypeOf<Aufgabenleseergebnis.KeineSichtbareAufgabe>());
        Assert.That(Aufgabenlesewelt.Boards(superadmin), Is.EqualTo(new[] { "personal|Personal|In Arbeit" }));
    }

    [Test]
    public async Task Wenn_mi_die_geteilte_Aufgabe_liest_dann_sieht_sie_die_Nummer_erst_nach_der_Einladung_zu_Personal()
    {
        await using var welt = await Aufgabenlesewelt.AnlegenAsync();
        var fremd = await welt.LegeAnAsync(welt.Personal, "Fremder Kreis", "Zu erledigen");
        await welt.LegeAuchAufAsync(welt.Entwicklung, "In Arbeit", fremd);

        var vorher = Aufgabenlesewelt.Gelesen(await welt.LiestAsync(welt.Welt.Mi, fremd.ToString()));
        await welt.Welt.GewaehreAsync(welt.Personal, welt.Welt.Mi, 1);
        var eingeladen = Aufgabenlesewelt.Gelesen(await welt.LiestAsync(welt.Welt.Mi, fremd.ToString()));

        Assert.That(vorher.Kopf.Nummer, Is.Null);
        Assert.That(Aufgabenlesewelt.Boards(vorher), Is.EqualTo(new[] { "entwicklung|Entwicklung|In Arbeit" }));
        Assert.That(eingeladen.Kopf.Nummer, Is.EqualTo(new Aufgabennummer(Nummernkreisart.Eigen, "personal", 1)));
        Assert.That(Aufgabenlesewelt.Boards(eingeladen), Is.EqualTo(new[] { "entwicklung|Entwicklung|In Arbeit", "personal|Personal|Zu erledigen" }));
    }

    [Test]
    public async Task Wenn_das_Bearbeitungsrecht_je_Stufe_und_Board_gelesen_wird_dann_genuegt_Bearbeiten_auf_einem_Board_der_Aufgabe()
    {
        await using var welt = await Aufgabenlesewelt.AnlegenAsync();
        var rechnung = await welt.LegeAnAsync(welt.Entwicklung, "Rechnung prüfen", "In Arbeit");
        await welt.LegeAuchAufAsync(welt.Personal, "In Arbeit", rechnung);
        var ohnePlatz = await welt.LegeOhnePlatzAnAsync("Ohne Platz");
        await welt.Welt.EntziehAsync(welt.Entwicklung, welt.Welt.Mi);
        await welt.Welt.GewaehreAsync(welt.Entwicklung, welt.Welt.Mi, 2);
        await welt.Welt.GewaehreAsync(welt.Entwicklung, welt.Welt.Jb, 1);

        var miBearbeiten = await DarfBearbeitenAsync(welt, welt.Welt.Mi, rechnung);
        var jbEingeladen = await DarfBearbeitenAsync(welt, welt.Welt.Jb, rechnung);
        var superadmin = await DarfBearbeitenAsync(welt, welt.Welt.Superadmin, rechnung);
        var superadminOhnePlatz = await DarfBearbeitenAsync(welt, welt.Welt.Superadmin, ohnePlatz);
        await welt.Welt.GewaehreAsync(welt.Personal, welt.Welt.Jb, 3);
        var jbAdministratorAufPersonal = await DarfBearbeitenAsync(welt, welt.Welt.Jb, rechnung);
        await welt.Welt.EntziehAsync(welt.Entwicklung, welt.Welt.Mi);
        await welt.Welt.GewaehreAsync(welt.Entwicklung, welt.Welt.Mi, 1);
        var miEingeladen = await DarfBearbeitenAsync(welt, welt.Welt.Mi, rechnung);

        Assert.That(new[] { miBearbeiten, jbEingeladen, superadmin, superadminOhnePlatz, jbAdministratorAufPersonal, miEingeladen },
            Is.EqualTo(new[] { true, false, true, true, true, false }));
    }

    private static async Task<bool> DarfBearbeitenAsync(Aufgabenlesewelt welt, KanbanE.BL.Benutzer.AngemeldeterBenutzer benutzer, Guid aufgabe)
    {
        var bild = Aufgabenlesewelt.Gelesen(await welt.LiestAsync(benutzer, aufgabe.ToString()));
        return bild.DarfBearbeiten;
    }

    private static string[] Namen(Ansichtenliste ansichten)
    {
        var namen = new List<string>();
        foreach (var name in ansichten)
        {
            namen.Add(name);
        }

        return namen.ToArray();
    }
}
