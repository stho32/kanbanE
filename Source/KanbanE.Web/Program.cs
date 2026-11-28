using KanbanE.BL.Benutzer;
using KanbanE.BL.Instanz;
using KanbanE.BL.Konfiguration;
using KanbanE.BL.Migrationen;
using KanbanE.BL.Zertifikate;
using KanbanE.Web;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Einrichtung;
using KanbanE.Web.Zertifikate;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Serilog;

var konfigurationsdatei = new Konfigurationsdatei().Ermittle(args);
var quelle = new ConfigurationBuilder()
    .AddJsonFile(konfigurationsdatei, optional: false)
    .AddEnvironmentVariables("KANBANE_")
    .AddCommandLine(args)
    .Build();
var konfiguration = new KonfigurationLeser().Lies(quelle);
var version = Programmversion.Lies();
var interactor = new InstanzInteractor(konfiguration.Adresse, konfiguration.Port, version);
var adresse = interactor.Adresse();

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .WriteTo.Console(outputTemplate: "{Timestamp:HH:mm:ss} [{Level:u3}] {Message:lj}{NewLine}{Exception}")
    .CreateLogger();

try
{
    var zertifikatsablage = Zertifikatsablage.NebenDerKonfiguration(konfigurationsdatei);
    SichergestellteZertifikate zertifikate;
    try
    {
        zertifikate = new ZertifikateSicherstellen(zertifikatsablage, new Netzwerkschnittstellen())
            .Sicherstellen(Environment.MachineName, konfiguration.Adresse, DateTimeOffset.UtcNow);
    }
    catch (ZertifikateNichtVerfuegbarException fehler)
    {
        await Console.Error.WriteLineAsync(fehler.Message);
        return 2;
    }

    Log.Information("zertifikate.bereit ordner={Ordner} ausgestellt={Ausgestellt}", zertifikatsablage.Ordner, zertifikate.Ausgestellt);

    var einspielbericht = await new MigrationenEinspielen().EinspielenAsync(konfiguration.Datenbank, DateTimeOffset.Now);
    Log.Information("migration.eingespielt anzahl={Anzahl}", einspielbericht.AnzahlEingespielt);

    var builder = WebApplication.CreateBuilder([]);
    builder.Logging.ClearProviders();
    builder.WebHost.PreferHostingUrls(false);
    builder.WebHost.ConfigureKestrel(kestrel => HttpsEndpunkt.Richte(kestrel, konfiguration.Adresse, konfiguration.Port, zertifikate.Server));
    var app = builder.Build();

    var benutzerRepository = new BenutzerRepository(konfiguration.Datenbank);
    var einrichtung = new Einrichtung(benutzerRepository, new Zufall(), TimeProvider.System);
    var sitzung = new Sitzung(benutzerRepository, TimeProvider.System);
    Fehlerprotokoll.Setze(app);
    Einrichtungssperre.Setze(app, einrichtung);
    Herkunftspruefung.Setze(app);

    var dateien = new ManifestEmbeddedFileProvider(typeof(Program).Assembly, "wwwroot");
    var statischeDateien = new StaticFileOptions
    {
        FileProvider = dateien,
        OnPrepareResponse = antwort =>
        {
            var istStartseite = antwort.File.Name == "index.html";
            antwort.Context.Response.Headers.CacheControl = istStartseite ? "no-cache" : "public, max-age=3600";
        }
    };
    app.UseStaticFiles(statischeDateien);
    app.UseRouting();

    app.MapGet("/api/instanz", async (CancellationToken ct) => Results.Ok(interactor.Auskunft(await einrichtung.ZustandAsync(ct))));
    Einrichtungsendpunkt.Bilde(app, einrichtung);
    Anmeldeendpunkt.Bilde(app, sitzung);
    app.MapFallback("/api/{**rest}", () => Results.NotFound());
    app.MapFallbackToFile("index.html", statischeDateien);

    app.Lifetime.ApplicationStarted.Register(() =>
    {
        ApiWege.Protokolliere(app);
        Log.Information("start.bereit adresse={Adresse} port={Port} version={Version}", adresse, konfiguration.Port, version);
    });

    await app.RunAsync();
    return 0;
}
finally
{
    await Log.CloseAndFlushAsync();
}
