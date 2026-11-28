using KanbanE.Datenzugriff.Migrationen;
using KanbanE.Host.Instanz;
using KanbanE.Host.Konfiguration;
using KanbanE.Kern.Instanz;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Serilog;

var konfigurationsdatei = Konfigurationsdatei.Ermittle(args);
var quelle = new ConfigurationBuilder()
    .AddJsonFile(konfigurationsdatei, optional: false)
    .AddEnvironmentVariables("KANBANE_")
    .AddCommandLine(args)
    .Build();
var konfiguration = new KonfigurationLeser().Lies(quelle);
var version = Programmversion.Lies();
var adresse = $"http://{konfiguration.Adresse}:{konfiguration.Port}";

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .WriteTo.Console(outputTemplate: "{Timestamp:HH:mm:ss} [{Level:u3}] {Message:lj}{NewLine}{Exception}")
    .CreateLogger();

try
{
    var einspielbericht = await new MigrationenEinspielen().EinspielenAsync(konfiguration.Datenbank, DateTimeOffset.Now);
    Log.Information("migration.eingespielt anzahl={Anzahl}", einspielbericht.AnzahlEingespielt);

    var builder = WebApplication.CreateBuilder([]);
    builder.Logging.ClearProviders();
    var app = builder.Build();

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

    var interactor = new InstanzInteractor(konfiguration.Adresse, konfiguration.Port, version);
    app.MapGet("/api/instanz", () => Results.Ok(interactor.Auskunft()));
    app.MapFallback("/api/{**rest}", () => Results.NotFound());
    app.MapFallbackToFile("index.html", statischeDateien);

    app.Lifetime.ApplicationStarted.Register(() =>
        Log.Information("start.bereit adresse={Adresse} port={Port} version={Version}", adresse, konfiguration.Port, version));

    await app.RunAsync(adresse);
}
finally
{
    await Log.CloseAndFlushAsync();
}
