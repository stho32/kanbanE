using System.Security.Cryptography.X509Certificates;
using KanbanE.BL.Ablage;
using KanbanE.BL.Aufgaben;
using KanbanE.BL.Aufgaben.Aendern;
using KanbanE.BL.Aufgaben.Aufgabenherkunft;
using KanbanE.BL.Aufgaben.Schnelleingabe;
using KanbanE.BL.Aufgaben.Commits;
using KanbanE.BL.Aufgaben.Aufgabensignale;
using KanbanE.BL.Aufgaben.Abhaengigkeiten;
using KanbanE.BL.Aufgaben.Fortschritt;
using KanbanE.BL.Aufgaben.Reservierung;
using KanbanE.BL.Aufgaben.Ziehen;
using KanbanE.BL.Aufgaben.Zustaendige;
using KanbanE.BL.Aufgaben.Kommentare;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Aufgaben.Liste;
using KanbanE.BL.Aufgaben.Ausgliedern;
using KanbanE.BL.Aufgaben.Teilaufgaben;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Verzeichnis;
using KanbanE.BL.Benutzerverwaltung;
using KanbanE.BL.Benutzerverwaltung.Anmeldungen;
using KanbanE.BL.Benutzerverwaltung.Anmeldungseinrichten;
using KanbanE.BL.Benutzerverwaltung.Passwortsetzen;
using KanbanE.BL.Benutzerverwaltung.Verlauf;
using KanbanE.BL.Benutzerverwaltung.Kuerzelwechsel;
using KanbanE.BL.Benutzerverwaltung.Loeschen;
using KanbanE.BL.Benutzer.Bremse;
using KanbanE.BL.Benutzer.Handelnde;
using KanbanE.BL.Boards;
using KanbanE.BL.Boards.Archivierung;
using KanbanE.BL.Boards.Ansicht;
using KanbanE.BL.Boards.Anwendungen;
using KanbanE.BL.Boards.Uebersicht;
using KanbanE.BL.Boards.Bewegen;
using KanbanE.BL.Boards.Info;
using KanbanE.BL.Boards.Loeschung;
using KanbanE.BL.Boards.Rechte.Verwaltung;
using KanbanE.BL.Boards.Spalten;
using KanbanE.BL.Boards.Strom;
using KanbanE.BL.Boards.Termine;
using KanbanE.BL.Boards.Nutzung;
using KanbanE.BL.Boards.Umbenennen;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.Spaltenwechsel;
using KanbanE.BL.Benutzer.Anlegen;
using KanbanE.BL.Benutzer.Aendern;
using KanbanE.BL.Benutzer.Keys;
using KanbanE.BL.Instanz;
using KanbanE.BL.Klassenvorgabe;
using KanbanE.BL.Boardklassen;
using KanbanE.BL.Boards.Berichtsbasis;
using KanbanE.BL.Boards.Fever;
using KanbanE.BL.Klassenvorgabe.Boardklassen;
using KanbanE.BL.Anwendungsregister;
using KanbanE.BL.Anwendungsregister.Kuerzelwechsel;
using KanbanE.BL.Anwendungsregister.Remotes;
using KanbanE.BL.Flut;
using KanbanE.BL.Konfiguration;
using KanbanE.BL.Signale;
using KanbanE.BL.Personen;
using KanbanE.BL.Personen.Verzeichnis;
using KanbanE.BL.Benutzerverwaltung.Zustandswechsel;
using KanbanE.BL.Personen.Zustand;
using KanbanE.BL.Start;
using KanbanE.BL.Nummernkreise;
using KanbanE.BL.Boards.Nummernkreiszuordnung;
using KanbanE.BL.Transkripterfassung;
using KanbanE.BL.Vorlieben;
using KanbanE.BL.Zertifikate;
using KanbanE.Web.Ablage;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Api;
using KanbanE.Web.Aufgaben;
using KanbanE.Web.Boards;
using KanbanE.Web.Benutzer;
using KanbanE.Web.Benutzerverwaltung;
using KanbanE.Web.Wege;
using KanbanE.Web.Einrichtung;
using KanbanE.Web.Instanz;
using KanbanE.Web.Pfad;
using KanbanE.Web.Personen;
using KanbanE.Web.Klassenvorgabe;
using KanbanE.Web.Anwendungsregister;
using KanbanE.Web.Protokoll;
using KanbanE.Web.Signale;
using KanbanE.Web.Strom;
using KanbanE.Web.Nummernkreise;
using KanbanE.Web.Transkripterfassung;
using KanbanE.Web.Vorlieben;
using KanbanE.Web.Zertifikate;
using Microsoft.AspNetCore.Connections;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.FileProviders;
using Serilog;

namespace KanbanE.Web.Start;

internal static class Webanwendung
{
    public static async Task StarteUndWarteAsync(Startkonfiguration startkonfiguration, string zertifikatsordner, X509Certificate2 zertifikat)
    {
        await using var app = Baue(startkonfiguration, zertifikatsordner, zertifikat);
        await StarteAsync(app, startkonfiguration.Werte);
        await app.WaitForShutdownAsync();
    }

    private static WebApplication Baue(Startkonfiguration startkonfiguration, string zertifikatsordner, X509Certificate2 zertifikat)
    {
        var konfiguration = startkonfiguration.Werte;
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { Args = [], EnvironmentName = Environments.Production });
        builder.Logging.ClearProviders();
        builder.WebHost.PreferHostingUrls(false);
        builder.WebHost.ConfigureKestrel(kestrel => HttpsEndpunkt.Richte(kestrel, konfiguration.Adresse, konfiguration.Port, zertifikat));
        ApiBeschreibung.Registriere(builder.Services);
        var app = builder.Build();
        var ablage = new Ablageordner(konfiguration.Datenbank, startkonfiguration.Pfad, zertifikatsordner, konfiguration.Protokoll.Ordner);
        BindeEndpunkteAn(app, konfiguration, ablage, new Zertifikatsablage(zertifikatsordner));
        Wegmetadaten.PruefeEindeutigeFehlerstatus(app);
        Wegmetadaten.PruefeHandlersignaturen(app);
        Wegmetadaten.PruefeWirkungen(app);
        return app;
    }

    private static void BindeEndpunkteAn(WebApplication app, Konfiguration konfiguration, Ablageordner ablage, Zertifikatsablage zertifikatsablage)
    {
        var benutzerRepository = new BenutzerRepository(konfiguration.Datenbank);
        var zufall = new Zufall();
        var passwort = new Passwort(zufall);
        var einrichtung = new BL.Benutzer.Einrichtung(benutzerRepository, zufall, TimeProvider.System);
        var einrichtungsstand = new Einrichtungsstand(einrichtung, ablage);
        var gesundheit = new Instanzgesundheit(konfiguration.Datenbank, einrichtungsstand, ablage);
        var sitzung = new Sitzung(benutzerRepository, TimeProvider.System);
        var bremse = new Fehlversuchsbremse(TimeProvider.System);
        var pruefplatz = new BL.Benutzer.Pruefplatz.Pruefplatz(Environment.ProcessorCount, TimeProvider.System);
        var anmeldung = new BL.Benutzer.Anmelden.Anmeldung(benutzerRepository, passwort, passwort.ErzeugeScheinhash(), zufall, TimeProvider.System, bremse, pruefplatz);
        var verteiler = new Ereignisverteiler();
        var boardAnlegen = new BoardAnlegen(konfiguration.Datenbank, TimeProvider.System, verteiler);
        Anfragekontext.Setze(app);
        app.Use(async (kontext, weiter) =>
        {
            kontext.Response.Headers.ContentSecurityPolicy =
                "default-src 'self'; script-src 'self'; object-src 'none'; base-uri 'none'; frame-ancestors 'none'; img-src 'self'";
            kontext.Response.Headers.XContentTypeOptions = "nosniff";
            var liegtUnterApi = kontext.Request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase);
            if (liegtUnterApi)
            {
                kontext.Response.Headers.CacheControl = "no-store";
            }

            await weiter(kontext);
        });
        var benutzerAnlegen = new BenutzerAnlegen(benutzerRepository, passwort, TimeProvider.System);
        Fehlerprotokoll.Setze(app);
        Punktsegmentsperre.Setze(app);
        Ablageendpunkt.ProtokolliereAbweisung(app);
        Ablageverwaltungsendpunkt.ProtokolliereAbweisung(app);
        Einrichtungsfortschritt.Setze(app, gesundheit);
        Transkriptvorgabeendpunkt.ProtokolliereAbweisung(app);
        Nummernkreisendpunkt.ProtokolliereAbweisung(app);
        Einrichtungssperre.Setze(app, einrichtungsstand);
        Herkunftspruefung.Setze(app);

        var dateien = new ManifestEmbeddedFileProvider(typeof(Program).Assembly, "wwwroot");
        var startseite = Startseite.Lade(dateien);
        var dateitypen = new FileExtensionContentTypeProvider();
        dateitypen.Mappings[".md"] = "text/plain; charset=utf-8";
        dateitypen.Mappings[".txt"] = "text/plain; charset=utf-8";
        var statischeDateien = new StaticFileOptions
        {
            FileProvider = new DateienOhneStartseite(dateien),
            ContentTypeProvider = dateitypen,
            OnPrepareResponse = antwort => antwort.Context.Response.Headers.CacheControl = "public, max-age=3600"
        };
        app.UseStaticFiles(statischeDateien);
        app.UseRouting();
        var keys = new ApiKeyRepository(konfiguration.Datenbank);
        var schluesselaufloesung = new Schluesselaufloesung(keys, TimeProvider.System, Log.Logger);
        var handelndenaufloesung = new Handelndenaufloesung(new PersonenkuerzelRepository(konfiguration.Datenbank));
        Log.Information("flut.grenzen key_anfragen_je_sekunde={KeyAnfragenJeSekunde} benutzer_stroeme={BenutzerStroeme} benutzer_key_stroeme={BenutzerKeyStroeme}",
            konfiguration.KeyAnfragenJeSekunde, konfiguration.BenutzerStroeme, konfiguration.BenutzerKeyStroeme);
        var takt = new Taktpruefung(new Taktgrenze<Guid>(konfiguration.KeyAnfragenJeSekunde, TimeProvider.System));
        Anmeldepflicht.Setze(app, einrichtung, sitzung, schluesselaufloesung, handelndenaufloesung, takt);

        var version = Programmversion.Lies();
        var interactor = new InstanzInteractor(konfiguration.Adresse, konfiguration.Port, version);
        Instanzendpunkt.Bilde(app, interactor, gesundheit);
        Stammzertifikatendpunkt.Bilde(app, zertifikatsablage);
        ApiBeschreibung.Bilde(app);
        Einrichtungsendpunkt.Bilde(app, einrichtung);
        Ablageendpunkt.Bilde(app, ablage);
        Ablageverwaltungsendpunkt.Bilde(app, ablage);
        var vorliebenzugriff = new VorliebenRepository(konfiguration.Datenbank);
        Anmeldeendpunkt.Bilde(app, new VorliebenAuskunft(vorliebenzugriff), handelndenaufloesung);
        new Vorliebenendpunkt(new VorliebenSetzen(vorliebenzugriff, TimeProvider.System)).Bilde(app);
        Keyendpunkt.Bilde(app, new ApiKeyAnlegen(keys, zufall, TimeProvider.System, Log.Logger),
            new ApiKeyWiderrufen(keys, TimeProvider.System, Log.Logger));
        Passwortendpunkt.Bilde(app, new Passwortaenderung(benutzerRepository, passwort, bremse, pruefplatz, TimeProvider.System));
        Sitzungsendpunkt.Bilde(app, anmeldung, sitzung);
        Boardendpunkt.Bilde(app, boardAnlegen);
        Boardkopieendpunkt.Bilde(app, new KanbanE.BL.Boardkopie.BoardDuplizieren(konfiguration.Datenbank, TimeProvider.System, verteiler));
        var info = new BoardInfoLesen(konfiguration.Datenbank);
        BoardInfoEndpunkt.Bilde(app, info, new BoardInfoSetzen(konfiguration.Datenbank, TimeProvider.System, verteiler));
        Boardtitelendpunkt.Bilde(app, new BoardUmbenennen(konfiguration.Datenbank, TimeProvider.System, verteiler));
        Archivierungsendpunkt.Bilde(app, new Boardarchivierung(konfiguration.Datenbank, TimeProvider.System, verteiler),
            new ArchivierteBoardsLesen(konfiguration.Datenbank));
        var spaltenzugang = new Spaltenzugang(konfiguration.Datenbank);
        Spaltenendpunkt.Bilde(app, spaltenzugang, new SpalteAnlegen(spaltenzugang, TimeProvider.System, verteiler),
            new SpalteUmbenennen(spaltenzugang, TimeProvider.System, verteiler), new SpalteOrdnen(spaltenzugang, TimeProvider.System, verteiler),
            new SpalteEntfernen(spaltenzugang, TimeProvider.System, verteiler), new SpalteEinstellen(spaltenzugang, TimeProvider.System, verteiler));
        Loeschendpunkt.Bilde(app, new BoardLoeschen(konfiguration.Datenbank, TimeProvider.System, verteiler),
            new LoeschfolgenLesen(konfiguration.Datenbank));
        new Rechteendpunkt(new RechteLesen(konfiguration.Datenbank), new RechtSetzen(konfiguration.Datenbank, TimeProvider.System, verteiler),
            new RechtEntziehen(konfiguration.Datenbank, TimeProvider.System, verteiler)).Bilde(app);
        new EreignisstromEndpunkt(info, new Ausweispruefung(sitzung, schluesselaufloesung), new BoardstromAbonnieren(info, verteiler),
            new Stromplaetze(konfiguration.BenutzerStroeme, konfiguration.BenutzerKeyStroeme), app.Lifetime.ApplicationStopping,
            TimeSpan.FromSeconds(konfiguration.HerzschlagInSekunden)).Bilde(app);
        Aufgabenendpunkt.Bilde(app, new AufgabeAnlegen(konfiguration.Datenbank, TimeProvider.System, verteiler, Guid.NewGuid));
        Aufgabenohneboardendpunkt.Bilde(app, new KanbanE.BL.Aufgaben.OhneBoard.AufgabeOhneBoardAnlegen(konfiguration.Datenbank, TimeProvider.System, Guid.NewGuid));
        Schnelleingabeendpunkt.Bilde(app, new SchnelleingabeVorschau(konfiguration.Datenbank, TimeProvider.System));
        Aufgabenleseendpunkt.Bilde(app, new AufgabeLesen(konfiguration.Datenbank, TimeProvider.System));
        Aufgabenlisteendpunkt.Bilde(app, new AufgabenSeiteLesen(konfiguration.Datenbank));
        Aufgabennummerendpunkt.Bilde(app, new AufgabeLesen(konfiguration.Datenbank, TimeProvider.System));
        Aufgabenaenderungsendpunkt.Bilde(app, new AufgabeAendern(konfiguration.Datenbank, TimeProvider.System, verteiler));
        Aufgabensammelendpunkt.Bilde(app, new KanbanE.BL.Aufgaben.Sammeln.AufgabenGesammeltAendern(konfiguration.Datenbank, TimeProvider.System, verteiler));
        Aufgabenmehrfachendpunkt.Bilde(app, new KanbanE.BL.Aufgaben.Sammeln.AufgabenGesammeltAnlegen(konfiguration.Datenbank, TimeProvider.System, verteiler, Guid.NewGuid));
        Aufgabenherkunftsendpunkt.Bilde(app, new AufgabenherkunftAendern(konfiguration.Datenbank, TimeProvider.System, verteiler));
        Aufgabencommitsendpunkt.Bilde(app, new CommitsHinterlegen(konfiguration.Datenbank, TimeProvider.System, verteiler));
        Aufgabensignalendpunkt.Bilde(app, new AufgabensignalAendern(konfiguration.Datenbank, TimeProvider.System, verteiler));
        Abhaengigkeitsendpunkt.Bilde(app, new AbhaengigkeitAendern(konfiguration.Datenbank, TimeProvider.System, verteiler));
        Aufgabenfortschrittsendpunkt.Bilde(app, new AufgabeFortschrittSetzen(konfiguration.Datenbank, TimeProvider.System, verteiler),
            new AufgabeFortschrittLoeschen(konfiguration.Datenbank, TimeProvider.System, verteiler));
        Aufgabenreservierungsendpunkt.Bilde(app, new AufgabeReservieren(konfiguration.Datenbank, TimeProvider.System, verteiler),
            new AufgabeFreigeben(konfiguration.Datenbank, TimeProvider.System, verteiler));
        Zustaendigenendpunkt.Bilde(app, new AufgabeZustaendigeAendern(konfiguration.Datenbank, TimeProvider.System, verteiler));
        Kommentarendpunkt.Bilde(app, new Kommentieren(konfiguration.Datenbank, TimeProvider.System, verteiler),
            new KommentareLesen(konfiguration.Datenbank));
        Verlaufendpunkt.Bilde(app, new KanbanE.BL.Aufgaben.Verlauf.AufgabeVerlaufLesen(konfiguration.Datenbank));
        Teilaufgabenendpunkt.Bilde(app, new TeilaufgabeAnlegen(konfiguration.Datenbank, TimeProvider.System, verteiler),
            new TeilaufgabeAendern(konfiguration.Datenbank, TimeProvider.System, verteiler),
            new TeilaufgabenEntfernen(konfiguration.Datenbank, TimeProvider.System, verteiler),
            new TeilaufgabenWiederherstellen(konfiguration.Datenbank, TimeProvider.System, verteiler));
        Teilaufgabenausgliederungsendpunkt.Bilde(app, new TeilaufgabeAusgliedern(konfiguration.Datenbank, TimeProvider.System, verteiler, Guid.NewGuid));
        Bewegungsendpunkt.Bilde(app, new KarteBewegen(konfiguration.Datenbank, TimeProvider.System, verteiler));
        Ziehendpunkt.Bilde(app, new AufgabeZiehen(konfiguration.Datenbank, TimeProvider.System, verteiler));
        Benutzerendpunkt.Bilde(app, benutzerAnlegen);
        var verzeichnis = new BenutzerverzeichnisRepository(konfiguration.Datenbank);
        new Benutzerverwaltungsendpunkt(new BenutzerAuflisten(verzeichnis, new VerwaisteBoardsRepository(konfiguration.Datenbank)), new Benutzersuche(verzeichnis),
            new BenutzerLoeschen(konfiguration.Datenbank, TimeProvider.System, verteiler, bremse)).Bilde(app);
        new Benutzerpasswortendpunkt(new PasswortSetzen(benutzerRepository, passwort, bremse, TimeProvider.System)).Bilde(app);
        new Benutzerverlaufendpunkt(new BenutzerVerlaufLesen(new BenutzerverlaufRepository(konfiguration.Datenbank))).Bilde(app);
        var signale = new SignalRepository(konfiguration.Datenbank);
        var signalauskunft = new SignalAuskunft(signale);
        new Signaleendpunkt(signalauskunft, new SignalePflegen(signale, TimeProvider.System, Log.Logger)).Bilde(app);
        var personenverzeichnis = new PersonenverzeichnisRepository(konfiguration.Datenbank);
        Personenendpunkt.Bilde(app, new PersonAnlegen(konfiguration.Datenbank, TimeProvider.System), new PersonenlisteLesen(new PersonenLesen(personenverzeichnis), new AnmeldungsverzeichnisRepository(konfiguration.Datenbank), new VerwaisteBoardsRepository(konfiguration.Datenbank)),
            new Personensuche(personenverzeichnis));
        new Kuerzelendpunkt(new KuerzelAendern(konfiguration.Datenbank, TimeProvider.System)).Bilde(app);
        new Zustandsendpunkt(new PersonZustandSetzen(konfiguration.Datenbank, TimeProvider.System)).Bilde(app);
        new Anmeldungsendpunkt(new AnmeldungEinrichten(konfiguration.Datenbank, passwort, bremse, TimeProvider.System)).Bilde(app);
        var klassen = new KlassenRepository(konfiguration.Datenbank);
        var klassenauskunft = new KlassenAuskunft(klassen);
        var boardklassenzugang = new Boardklassenzugang(konfiguration.Datenbank);
        Boardklassenendpunkt.Bilde(app, boardklassenzugang, new KlassenquelleSetzen(boardklassenzugang, TimeProvider.System, verteiler),
            new BoardklasseAnlegen(boardklassenzugang, klassen, TimeProvider.System, verteiler), new BoardklasseAendern(boardklassenzugang, TimeProvider.System, verteiler),
            new BoardklasseEntfernen(boardklassenzugang, TimeProvider.System, verteiler));
        var berichtsbasiszugang = new Berichtsbasiszugang(konfiguration.Datenbank);
        Berichtsbasisendpunkt.Bilde(app, berichtsbasiszugang, new Boardberichtsbasis(konfiguration.Datenbank), new RechnenAbSetzen(berichtsbasiszugang, TimeProvider.System, verteiler),
            new ErledigtHeisstSetzen(berichtsbasiszugang, TimeProvider.System, verteiler));
        var terminzugang = new Terminzugang(konfiguration.Datenbank);
        Termineendpunkt.Bilde(app, terminzugang, new Boardtermine(konfiguration.Datenbank), new TerminAnlegen(terminzugang, TimeProvider.System, verteiler),
            new TerminAendern(terminzugang, TimeProvider.System, verteiler), new TerminEntfernen(terminzugang, TimeProvider.System, verteiler));
        var feverzugang = new Feverzugang(konfiguration.Datenbank);
        Feverendpunkt.Bilde(app, feverzugang, new Boardfever(konfiguration.Datenbank), new FeverSetzen(feverzugang, TimeProvider.System, verteiler));
        var bindungszugang = new Anwendungsbindungszugang(konfiguration.Datenbank);
        var bindungslesen = new Anwendungsbindungen(konfiguration.Datenbank);
        Anwendungsbindungsendpunkt.Bilde(app, bindungszugang, new AnwendungBinden(bindungszugang, TimeProvider.System, verteiler), new AnwendungLoesen(bindungszugang, TimeProvider.System, verteiler));
        new Klassenendpunkt(klassenauskunft, new KlassenvorgabePflegen(klassen, TimeProvider.System, Log.Logger)).Bilde(app);
        var anwendungen = new AnwendungRepository(konfiguration.Datenbank);
        var registerpflege = new AnwendungsregisterPflegen(anwendungen, TimeProvider.System, Log.Logger);
        var zuordnungen = new ZuordnungenSetzen(new ZuordnungRepository(konfiguration.Datenbank), Log.Logger);
        new Anwendungsendpunkt(new Anwendungsauskunft(anwendungen), registerpflege, zuordnungen).Bilde(app);
        var remotes = new GitRemoteRepository(konfiguration.Datenbank);
        new Remoteendpunkt(new Remoteauskunft(remotes), new RemoteregisterPflegen(remotes, TimeProvider.System, Log.Logger)).Bilde(app);
        new Anwendungskuerzelendpunkt(new AnwendungskuerzelAendern(konfiguration.Datenbank, TimeProvider.System, Log.Logger)).Bilde(app);
        new Transkriptvorgabeendpunkt(new TranskriptvorgabeLesen(konfiguration.Datenbank),
            new TranskriptvorgabeSetzen(konfiguration.Datenbank, TimeProvider.System, Log.Logger)).Bilde(app);
        new Nummernkreisendpunkt(new NummernkreisAnlegen(konfiguration.Datenbank, Log.Logger), new NummernkreisPraefixBestaetigen(konfiguration.Datenbank),
            new BoardNummernkreisSetzen(konfiguration.Datenbank, TimeProvider.System), new NummernkreisListeLesen(konfiguration.Datenbank)).Bilde(app);
        var transkriptzugang = new Transkriptzugang(konfiguration.Datenbank);
        new Boardtranskriptendpunkt(new BoardTranskriptLesen(konfiguration.Datenbank), transkriptzugang,
            new BoardTranskriptSetzen(konfiguration.Datenbank, transkriptzugang, TimeProvider.System, verteiler),
            new BoardTranskriptZuruecksetzen(konfiguration.Datenbank, transkriptzugang, TimeProvider.System, verteiler)).Bilde(app);
        new Uebersichtsendpunkt(new BoardUebersichtLesen(konfiguration.Datenbank)).Bilde(app);
        Boardleseendpunkt.Bilde(app, new SichtbareBoardsLesen(konfiguration.Datenbank), new BoardAnsehen(konfiguration.Datenbank, TimeProvider.System),
            new KartenSeiteLesen(konfiguration.Datenbank, TimeProvider.System), new BoardAlsBenutztMerken(konfiguration.Datenbank, TimeProvider.System),
            klassenauskunft, signalauskunft, bindungslesen);
        Boardreservierungsendpunkt.Bilde(app, new BoardReservierungenLesen(konfiguration.Datenbank, TimeProvider.System));
        Spaltenwechselendpunkt.Bilde(app, new SpaltenwechselLesen(konfiguration.Datenbank));
        Fangwegendpunkt.Bilde(app);
        startseite.Bilde(app);

        app.Lifetime.ApplicationStopped.Register(() => Log.Information("start.beendet"));
        app.Lifetime.ApplicationStarted.Register(() =>
        {
            ApiWege.Protokolliere(app);
            Log.Information("start.bereit adresse={Adresse} port={Port} version={Version} umgebung={Umgebung}", interactor.Adresse(), konfiguration.Port, version,
                app.Environment.EnvironmentName);
        });
    }

    private static async Task StarteAsync(WebApplication app, Konfiguration konfiguration)
    {
        try
        {
            await app.StartAsync();
        }
        catch (IOException fehler) when (fehler.InnerException is AddressInUseException)
        {
            throw StartVerweigertException.PortBelegt(konfiguration.Adresse, konfiguration.Port, Portquelle.Kestrel, fehler);
        }
    }
}
