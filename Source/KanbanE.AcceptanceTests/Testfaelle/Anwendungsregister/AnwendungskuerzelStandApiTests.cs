using KanbanE.AcceptanceTests.Treiber;
using static KanbanE.AcceptanceTests.Testsprache.Anwendungsregister.Registerpflege;

namespace KanbanE.AcceptanceTests.Testfaelle.Anwendungsregister;

// Nacharbeit zu B0779 (Code-Review #212, M1): die Bestätigung gilt der Anwendung aus der Warnung, nie dem Kürzel, das beim Senden
// zufällig dort steht. Die Folgenantwort nennt den Stand (ETag), der PUT bindet daran („If-Match“); Abweichung: 412, nichts geschrieben.
[TestFixture, Category("Akzeptanz")]
public sealed class AnwendungskuerzelStandApiTests
{
    private const string Ausgetauscht = "anwendung.ausgetauscht";
    private static readonly Anwendungszeile Andere = new("kd", "Andere Anwendung", null);

    [Test]
    public async Task M1_Wenn_das_Kuerzel_nach_der_Warnung_einer_anderen_Anwendung_gehoert_dann_wird_nichts_umbenannt()
    {
        await using var register = await GegebenEingerichteteInstanzAsync();
        await register.TrageEinAsync(KanbanD);
        await register.TrageEinAsync(Gitreview);
        var stand = await register.LiesStandDerWarnungAsync("kd", "kx");
        await register.EntferneAsync("kd");
        await register.TrageEinAsync(Andere);
        var vorher = await register.StandAsync();

        await register.ErwarteWechselMitStandAsync("kd", "kx", stand, 412, Ausgetauscht);

        await register.ErwarteStandUnveraendertAsync(vorher);
        await register.ErwarteRegisterAsync(Gitreview, Andere);
        await register.ErwarteAnzahlAbgeloesterKuerzelAsync(0);
    }

    [Test]
    public async Task M1_Kontrolle_Wenn_nichts_ausgetauscht_wurde_dann_gelingt_der_Wechsel_mit_dem_Stand_der_Warnung()
    {
        await using var register = await GegebenEingerichteteInstanzAsync();
        await register.TrageEinAsync(KanbanD);
        var stand = await register.LiesStandDerWarnungAsync("kd", "kx");

        await register.ErwarteWechselMitStandAsync("kd", "kx", stand, 200, null);

        await register.ErwarteRegisterAsync(KanbanD with { Kuerzel = "kx" });
        await register.ErwarteAnzahlAbgeloesterKuerzelAsync(1);
    }

    [Test]
    public async Task M1_Wenn_zwei_Warnungen_nacheinander_geholt_werden_dann_nennt_nur_der_Stand_derselben_Anwendung_den_Wechsel_frei()
    {
        await using var register = await GegebenEingerichteteInstanzAsync();
        await register.TrageEinAsync(KanbanD);
        await register.TrageEinAsync(Gitreview);
        var standKd = await register.LiesStandDerWarnungAsync("kd", "kx");
        var standGw = await register.LiesStandDerWarnungAsync("gw", "gx");
        var vorher = await register.StandAsync();

        Assert.That(standKd, Is.Not.EqualTo(standGw), "jede Anwendung hat ihren eigenen Stand");
        await register.ErwarteWechselMitStandAsync("kd", "kx", standGw, 412, Ausgetauscht);
        await register.ErwarteStandUnveraendertAsync(vorher);
        await register.ErwarteWechselMitStandAsync("kd", "kx", standKd, 200, null);
    }

    [TestCase("*")]
    [TestCase("")]
    [TestCase("\"anwendung-0\"")]
    [TestCase("\"anwendung-x\"")]
    [TestCase("anwendung-1")]
    [TestCase("W/\"anwendung-1\"")]
    public async Task M1_Wenn_der_Stand_unlesbar_oder_fremd_ist_dann_412_und_nichts_geschrieben(string stand)
    {
        await using var register = await GegebenEingerichteteInstanzAsync();
        await register.TrageEinAsync(KanbanD);
        var vorher = await register.StandAsync();

        await register.ErwarteWechselMitStandAsync("kd", "kx", stand, 412, Ausgetauscht);

        await register.ErwarteStandUnveraendertAsync(vorher);
    }

    [Test]
    public async Task M1_Wenn_der_Stand_fehlt_dann_gilt_wie_bisher_das_Kuerzel_im_Pfad()
    {
        await using var register = await GegebenEingerichteteInstanzAsync();
        await register.TrageEinAsync(KanbanD);

        await register.ErwarteWechselMitStandAsync("kd", "kx", null, 200, null);

        await register.ErwarteRegisterAsync(KanbanD with { Kuerzel = "kx" });
    }

    [Test]
    public async Task M1_Wenn_die_Anwendung_unbekannt_ist_dann_bleibt_es_bei_404_auch_mit_Stand()
    {
        await using var register = await GegebenEingerichteteInstanzAsync();
        await register.TrageEinAsync(KanbanD);
        var stand = await register.LiesStandDerWarnungAsync("kd", "kx");

        await register.ErwarteWechselMitStandAsync("zz", "kx", stand, 404, "anwendung.unbekannt");
    }
}
