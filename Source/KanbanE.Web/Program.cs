using KanbanE.BL.Migrationen;
using KanbanE.BL.Start;
using KanbanE.BL.Zertifikate;
using KanbanE.Web.Start;
using KanbanE.Web.Zertifikate;
using Serilog;

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .WriteTo.Console(outputTemplate: "{Timestamp:HH:mm:ss} [{Level:u3}] {Message:lj}{NewLine}{Exception}")
    .CreateLogger();

try
{
    var startkonfiguration = Startkonfiguration.Lies(args);
    var konfiguration = startkonfiguration.Werte;
    var zertifikatsablage = Zertifikatsablage.NebenDerKonfiguration(startkonfiguration.Pfad);
    var zertifikate = new ZertifikateSicherstellen(zertifikatsablage, new Netzwerkschnittstellen())
        .Sicherstellen(Environment.MachineName, konfiguration.Adresse, DateTimeOffset.UtcNow);
    using var serverzertifikat = HttpsEndpunkt.Lade(zertifikate.Server, zertifikatsablage.Ordner);
    Log.Information("zertifikate.bereit ordner={Ordner} ausgestellt={Ausgestellt}", zertifikatsablage.Ordner, zertifikate.Ausgestellt);

    new Startvoraussetzungen(new Portprobe()).Pruefe(konfiguration.Adresse, konfiguration.Port);
    var einspielbericht = await new MigrationenEinspielen().EinspielenAsync(konfiguration.Datenbank, DateTimeOffset.Now);
    Log.Information("migration.eingespielt anzahl={Anzahl}", einspielbericht.AnzahlEingespielt);

    await Webanwendung.StarteUndWarteAsync(konfiguration, serverzertifikat);
    return (int)Startcode.Erfolg;
}
catch (Exception fehler)
{
    var ausgang = Startausgang.Abbilden(fehler);
    Log.Error("start.verweigert code={Code}", (int)ausgang.Code);
    await Console.Error.WriteLineAsync(ausgang.Zeile);
    return (int)ausgang.Code;
}
finally
{
    await Log.CloseAndFlushAsync();
}
