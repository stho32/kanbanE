using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Instanz;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Instanz;

// R00097 „Zustand von Datenbank und Ablageordner melden“ über den API-Treiber gegen das echte Programm auf eigener Test-Datenbank.
public sealed class InstanzZustandTests
{
    private const string PfadMarke = "MARKE-PFAD-7";

    [Test]
    public async Task Wenn_beide_teile_benutzbar_sind_dann_nennt_jede_anfrage_genau_fuenf_felder_ok_ok_und_no_store_auch_mit_ungueltigem_ausweis_und_gefaelschtem_host()
    {
        await using var zustand = await Instanzzustand.GegebenEineEingerichteteInstanzAsync();
        var key = await zustand.Verwaltung!.KeyVonAsync(zustand.Sa!);

        var ohne = await zustand.LiesAsync();
        var anfragen = new[]
        {
            ("Sitzung des Superadmins", await zustand.LiesAsync(cookie: zustand.Sa)),
            ("abgelaufenes Cookie", await zustand.LiesAsync(cookie: "__Host-kanbanE-sitzung=abgelaufen-und-erfunden")),
            ("ungültiger Key", await zustand.LiesAsync(autorisierung: "Bearer ungueltig-und-erfunden")),
            ("gültiger Key", await zustand.LiesAsync(autorisierung: key)),
            ("gefälschter Host", await zustand.LiesAsync(host: "marke-host-7")),
            ("gefälschte Weiterleitung", await zustand.LiesAsync(koepfe: [new("X-Forwarded-Host", "marke-host-7"), new("X-Forwarded-For", "203.0.113.9"), new("X-Forwarded-Proto", "http")]))
        };

        Assert.That((ohne.Status, ohne.Zustand), Is.EqualTo((200, ("abgeschlossen", "ok", "ok"))), ohne.Antwort.Inhalt);
        Assert.That(ohne.Schluessel, Is.EquivalentTo(Instanzzustand.Schluessel));
        Assert.That(ohne.VerbietetZwischenspeicher, Is.True);
        foreach (var (name, antwort) in anfragen)
        {
            Assert.That(antwort.Antwort.Inhalt, Is.EqualTo(ohne.Antwort.Inhalt), $"{name}: byte-gleich zur Antwort ohne Ausweis");
            Assert.That(antwort.VerbietetZwischenspeicher, Is.True, name);
            Assert.That(antwort.Antwort.Inhalt, Does.Not.Contain("marke-host-7"), name);
            Assert.That(antwort.Antwort.Kopfzeilen, Has.None.StartWith("etag:").And.None.StartWith("last-modified:").And.None.StartWith("expires:"), name);
        }
    }

    [Test]
    public async Task Wenn_der_ordner_entfernt_wird_dann_nennt_die_antwort_ablage_fehler_ohne_pfad_und_nur_der_superadmin_sieht_ihn()
    {
        await using var zustand = await Instanzzustand.GegebenEineEingerichteteInstanzAsync(PfadMarke);
        await zustand.WarteAufAsync(antwort => antwort.IstZustand("abgeschlossen", "ok", "ok"), "beide ok");

        Directory.Delete(zustand.OrdnerA!);
        var antwort = await zustand.WarteAufAsync(antwort => antwort.IstZustand("abgeschlossen", "ok", "fehler"), "Ablage fehler");
        var ablage = await zustand.Verwaltung!.WennDerSuperadminDenAblageordnerAnsiehtAsync();
        Directory.CreateDirectory(zustand.OrdnerA!);
        await zustand.WarteAufAsync(antwort => antwort.IstZustand("abgeschlossen", "ok", "ok"), "wieder ok");

        Assert.That(antwort.Status, Is.EqualTo(200));
        Assert.That(antwort.Schluessel, Is.EquivalentTo(Instanzzustand.Schluessel));
        Assert.That(antwort.VerbietetZwischenspeicher, Is.True);
        var nachrichtUndKoepfe = antwort.Antwort.Inhalt + string.Join('\n', antwort.Antwort.Kopfzeilen);
        Assert.That(nachrichtUndKoepfe, Does.Not.Contain(PfadMarke).And.Not.Contain(zustand.Wegwerfordner!).And.Not.Contain("Exception").And.Not.Contain(" at "));
        Assert.That(ablage.Inhalt, Does.Contain(PfadMarke), "Positivkontrolle: derselbe Pfad steht in GET /api/ablage des Superadmins.");
        var zeilenImProtokoll = zustand.Instanz.Konsolenprotokoll();
        Assert.That(zeilenImProtokoll.Count(zeile => zeile.Ereignis == "ablage.nicht-erreichbar"), Is.EqualTo(1), "Abfragen über beide Wege schreiben eine Zeile je Wechsel.");
        Assert.That(zeilenImProtokoll.Count(zeile => zeile.Ereignis == "ablage.wieder-erreichbar"), Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_der_ordner_schreibgeschuetzt_ist_dann_nennt_die_antwort_ablage_fehler_ohne_pfad()
    {
        Assume.That(Environment.IsPrivilegedProcess, Is.False, "Mit Wurzelrechten ist kein Ordner schreibgeschützt.");
        await using var zustand = await Instanzzustand.GegebenEineEingerichteteInstanzAsync(PfadMarke);
        var schreibbar = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;

        // Die Schreibprobe gilt je Ordner bis zu 60 s (R00041): der Schutz wird vor der ersten Abfrage gesetzt.
        File.SetUnixFileMode(zustand.OrdnerA!, UnixFileMode.UserRead | UnixFileMode.UserExecute);
        try
        {
            var antwort = await zustand.WarteAufAsync(antwort => antwort.IstZustand("abgeschlossen", "ok", "fehler"), "Ablage fehler");
            var ablage = await zustand.Verwaltung!.WennDerSuperadminDenAblageordnerAnsiehtAsync();

            Assert.That(antwort.Antwort.Inhalt, Does.Not.Contain(PfadMarke).And.Not.Contain(zustand.Wegwerfordner!));
            Assert.That(ablage.Inhalt, Does.Contain(PfadMarke), "Positivkontrolle: der Superadmin sieht den Pfad und den Unterschied „nicht beschreibbar“.");
        }
        finally
        {
            File.SetUnixFileMode(zustand.OrdnerA!, schreibbar);
        }
    }

    [Test]
    public async Task Wenn_die_datenbank_ausgeschaltet_und_wieder_eingeschaltet_wird_dann_folgen_fehler_und_ok_ohne_serverdetail_und_das_protokoll_hat_je_richtung_eine_zeile()
    {
        await using var zustand = await Instanzzustand.GegebenEineEingerichteteInstanzAsync(logStufe: "Debug");
        await zustand.WarteAufAsync(antwort => antwort.IstZustand("abgeschlossen", "ok", "ok"), "beide ok");

        await zustand.SchalteDatenbankAusAsync();
        var aus = await zustand.WarteAufAsync(antwort => antwort.IstZustand("abgeschlossen", "fehler", "fehler"), "Datenbank fehler");
        var nochmal = await zustand.LiesAsync();
        await zustand.SchalteDatenbankEinAsync();
        await zustand.WarteAufAsync(antwort => antwort.IstZustand("abgeschlossen", "ok", "ok"), "wieder ok");

        var konfiguration = zustand.Einrichtung.Konfiguration.LiesDatei();
        var datenbankname = zustand.Einrichtung.Datenbankname;
        Assert.That(konfiguration, Does.Contain(datenbankname), "Positivkontrolle: die Marke steht in der Verbindungszeichenfolge der Instanz.");
        foreach (var antwort in new[] { aus, nochmal })
        {
            Assert.That(antwort.Status, Is.EqualTo(200));
            Assert.That(antwort.Schluessel, Is.EquivalentTo(Instanzzustand.Schluessel));
            Assert.That(antwort.VerbietetZwischenspeicher, Is.True);
            var text = antwort.Antwort.Inhalt + string.Join('\n', antwort.Antwort.Kopfzeilen);
            Assert.That(text, Does.Not.Contain(datenbankname).And.Not.Contain("127.0.0.1,").And.Not.Contain("Exception").And.Not.Contain("Cannot open"));
        }

        var protokollzeilen = zustand.Instanz.Konsolenprotokoll().Concat(zustand.Instanz.Dateiprotokoll()).ToArray();
        var rohProtokoll = string.Join('\n', zustand.Instanz.RoheDateizeilen().Concat(zustand.Instanz.Konsolenausgabe()));
        var weg = zustand.Instanz.Konsolenprotokoll().Where(zeile => zeile.Ereignis == "datenbank.nicht-erreichbar").ToArray();
        Assert.That(weg, Has.Length.EqualTo(1));
        Assert.That(weg[0].Stufe, Is.EqualTo("Warning"));
        Assert.That(weg[0].Roh, Does.Contain("SqlException"), "Positivkontrolle: der Typname steht in der Zeile.");
        Assert.That(zustand.Instanz.Konsolenprotokoll().Count(zeile => zeile.Ereignis == "datenbank.wieder-erreichbar"), Is.EqualTo(1));
        Assert.That(rohProtokoll, Does.Not.Contain("Cannot open database").And.Not.Contain("requested by the login"));
        Assert.That(protokollzeilen, Is.Not.Empty);
    }

    [Test]
    public async Task Wenn_die_datenbank_waehrend_der_einrichtung_ausfaellt_dann_ist_die_einrichtung_unbekannt_und_danach_wieder_offen()
    {
        await using var zustand = await Instanzzustand.GegebenEineInstanzMitOffenerEinrichtungAsync();
        var anfang = await zustand.WarteAufAsync(antwort => antwort.IstZustand("offen", "ok", "offen"), "Einrichtung offen");

        await zustand.SchalteDatenbankAusAsync();
        var aus = await zustand.WarteAufAsync(antwort => antwort.IstZustand("unbekannt", "fehler", "fehler"), "Einrichtung unbekannt");
        await zustand.SchalteDatenbankEinAsync();
        var wieder = await zustand.WarteAufAsync(antwort => antwort.IstZustand("offen", "ok", "offen"), "wieder offen");

        foreach (var antwort in new[] { anfang, aus, wieder })
        {
            Assert.That(antwort.Status, Is.EqualTo(200), "Kein 500 bei toter Datenbank vor dem Abschluss.");
            Assert.That(antwort.Schluessel, Is.EquivalentTo(Instanzzustand.Schluessel));
            Assert.That(antwort.VerbietetZwischenspeicher, Is.True);
        }
    }

    [Test]
    public async Task Wenn_die_einrichtung_im_schritt_ablage_steht_dann_ist_die_ablage_offen_und_nach_dem_festlegen_ok_und_nie_wieder_offen()
    {
        await using var zustand = await Instanzzustand.GegebenEineInstanzImEinrichtungsschrittAblageAsync();
        var vorher = await zustand.WarteAufAsync(antwort => antwort.IstZustand("ablage", "ok", "offen"), "Schritt ablage");
        var ordner = zustand.Instanz.NeuerAblageordner();
        Directory.CreateDirectory(ordner);

        var festgelegt = await EingerichteteInstanz.SendeAblageAsync(zustand.Instanz, ordner, zustand.Sa);
        var danach = await zustand.WarteAufAsync(antwort => antwort.IstZustand("abgeschlossen", "ok", "ok"), "Ablage ok");
        var spaeter = new List<Instanzzustand.Zustandsantwort>();
        for (var abruf = 0; abruf < 5; abruf++)
        {
            spaeter.Add(await zustand.LiesAsync());
        }

        Assert.That(festgelegt.Status, Is.EqualTo(200), festgelegt.Inhalt);
        Assert.That(vorher.Status, Is.EqualTo(200));
        Assert.That(danach.Zustand.Ablage, Is.EqualTo("ok"));
        Assert.That(spaeter.Select(antwort => antwort.Zustand.Ablage), Is.All.EqualTo("ok"));
        Assert.That(Directory.GetFileSystemEntries(ordner), Is.Empty, "Die Abfrage schreibt nichts in den Ordner.");
    }

    [Test]
    public async Task Wenn_der_schritt_der_einrichtung_wechselt_dann_nennt_die_naechste_abfrage_ihn_sofort_ohne_das_gedaechtnis_abzuwarten()
    {
        await using var zustand = await Instanzzustand.GegebenEineInstanzMitOffenerEinrichtungAsync();
        var offen = await zustand.LiesAsync();

        var sa = await EingerichteteInstanz.LegeNurSuperadminFestAsync(zustand.Instanz);
        var ablage = await zustand.LiesAsync();
        var ordner = zustand.Instanz.NeuerAblageordner();
        Directory.CreateDirectory(ordner);
        await EingerichteteInstanz.SendeAblageAsync(zustand.Instanz, ordner, sa);
        var fertig = await zustand.LiesAsync();

        Assert.That(offen.Zustand, Is.EqualTo(("offen", "ok", "offen")));
        Assert.That(ablage.Zustand, Is.EqualTo(("ablage", "ok", "offen")));
        Assert.That(fertig.Zustand, Is.EqualTo(("abgeschlossen", "ok", "ok")));
    }
}
