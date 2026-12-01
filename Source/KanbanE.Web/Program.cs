using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Migrationen;
using KanbanE.BL.Protokoll;
using KanbanE.BL.Start;
using KanbanE.BL.Zertifikate;
using KanbanE.Web.Start;
using KanbanE.Web.Zertifikate;
using Serilog;

Log.Logger = Protokollaufbau.BaueStartlogger();

IReadOnlyList<string> geheimnisse = [];
try
{
    var sonderlauf = Sonderlauf.Ermittle(args);
    if (sonderlauf.Stammzertifikatziel is { } stammzertifikatziel)
    {
        var ausgabe = StammzertifikatAusgebenInteractor.GibAus(sonderlauf.Startargumente, stammzertifikatziel);
        await Console.Out.WriteLineAsync(FormattableString.Invariant(
            $"Stammzertifikat: {ausgabe.Pfad} · SHA-256: {ausgabe.Fingerabdruck} · Ablauf: {ausgabe.Ablauf:yyyy-MM-ddTHH:mm:ssZ}"));
        return (int)Startcode.Erfolg;
    }

    var startkonfiguration = Startkonfiguration.Lies(sonderlauf.Startargumente);
    var konfiguration = startkonfiguration.Werte;
    geheimnisse = Verbindungsgeheimnisse.Aus(konfiguration.Datenbank);
    if (sonderlauf.IstSuperadminNotweg)
    {
        return await SuperadminNotwegStart.FahreAsync(konfiguration.Datenbank);
    }

    await WechsleZumVollenLoggerAsync(konfiguration.Protokoll);
    var zertifikatsablage = Zertifikatsablage.NebenDerKonfiguration(startkonfiguration.Pfad);
    var jetzt = DateTimeOffset.UtcNow;
    var zertifikate = new ZertifikateSicherstellen(zertifikatsablage, new Netzwerkschnittstellen())
        .Sicherstellen(Environment.MachineName, konfiguration.Adresse, jetzt);
    using var serverzertifikat = HttpsEndpunkt.Lade(zertifikate.Server, zertifikatsablage.Ordner);
    Zertifikatsstartprotokoll.Schreibe(zertifikatsablage.Ordner, zertifikate.Ausgestellt, Zertifikatsprotokoll.Aus(zertifikate, jetzt));

    new Startvoraussetzungen(new Portprobe()).Pruefe(konfiguration.Adresse, konfiguration.Port);
    var einspielbericht = await new MigrationenEinspielen().EinspielenAsync(konfiguration.Datenbank, DateTimeOffset.Now);
    if (einspielbericht.EinstellungGesetzt)
    {
        Log.Information("datenbank.einstellung gesetzt=read_committed_snapshot");
    }

    Log.Information("migration.eingespielt anzahl={Anzahl}", einspielbericht.AnzahlEingespielt);

    await Webanwendung.StarteUndWarteAsync(startkonfiguration, zertifikatsablage.Ordner, serverzertifikat);
    return (int)Startcode.Erfolg;
}
catch (Exception fehler)
{
    var ausgang = Startausgang.Abbilden(fehler, geheimnisse);
    Log.Error("start.verweigert code={Code} ursache={Ursache}", (int)ausgang.Code, ausgang.Ursache);
    await Console.Error.WriteLineAsync(ausgang.Zeile);
    return (int)ausgang.Code;
}
finally
{
    await Log.CloseAndFlushAsync();
}

static async Task WechsleZumVollenLoggerAsync(KanbanE.BL.Konfiguration.Protokolleinstellungen einstellungen)
{
    var startlogger = Log.Logger;
    Log.Logger = Protokollaufbau.Baue(einstellungen);
    if (startlogger is IAsyncDisposable ablage)
    {
        await ablage.DisposeAsync();
    }
}
