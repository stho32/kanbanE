using KanbanE.BL.Wege;

namespace KanbanE.BL.Tests.Wege;

[TestFixture]
public class HandlersignaturenTests
{
    private static readonly Type[] Erlaubt = [typeof(Kontextattrappe), typeof(string)];

    [Test]
    public void Wenn_ein_weg_nur_kontext_und_text_nimmt_dann_gibt_es_keinen_verstoss()
    {
        var wege = new[]
        {
            Weg("GET", "/api/boards/{slug}", Parameter<Kontextattrappe>("kontext"), Parameter<string>("slug")),
            Weg("GET", "/api/wer", Parameter<Kontextattrappe>("kontext")),
            Weg("GET", "/api/instanz")
        };

        var verstoesse = Handlersignaturen.Verstoesse(wege, Erlaubt);

        Assert.That(verstoesse, Is.Empty);
    }

    [TestCase(typeof(int), "seite")]
    [TestCase(typeof(Guid), "kennung")]
    [TestCase(typeof(long), "zahl")]
    [TestCase(typeof(bool), "an")]
    [TestCase(typeof(DateTime), "wann")]
    [TestCase(typeof(CancellationToken), "abbruch")]
    [TestCase(typeof(Datensatz), "koerper")]
    public void Wenn_ein_parameter_einen_anderen_typ_hat_dann_nennt_der_verstoss_methode_muster_und_parameter(Type typ, string name)
    {
        var wege = new[] { Weg("GET", "/api/probe/{seite}", new Handlerparameter(name, typ, false)) };

        var verstoesse = Handlersignaturen.Verstoesse(wege, Erlaubt);

        Assert.That(verstoesse, Has.Count.EqualTo(1));
        Assert.That(verstoesse[0], Does.Contain("GET /api/probe/{seite}").And.Contain(name).And.Contain(typ.Name));
    }

    [Test]
    public void Wenn_ein_text_parameter_eine_bindungsangabe_traegt_dann_ist_es_ein_verstoss()
    {
        var wege = new[] { Weg("POST", "/api/probe", new Handlerparameter("koerper", typeof(string), true)) };

        var verstoesse = Handlersignaturen.Verstoesse(wege, Erlaubt);

        Assert.That(verstoesse, Has.Count.EqualTo(1));
        Assert.That(verstoesse[0], Does.Contain("POST /api/probe").And.Contain("koerper").And.Contain("Bindungsangabe"));
    }

    [Test]
    public void Wenn_die_signatur_nicht_lesbar_ist_dann_ist_es_ein_verstoss_und_nie_ein_freibrief()
    {
        var wege = new[] { Wegsignatur.Unlesbar("GET", "/api/verborgen") };

        var verstoesse = Handlersignaturen.Verstoesse(wege, Erlaubt);

        Assert.That(verstoesse, Has.Count.EqualTo(1));
        Assert.That(verstoesse[0], Does.Contain("GET /api/verborgen").And.Contain("nicht lesbar"));
    }

    [Test]
    public void Wenn_mehrere_wege_verstossen_dann_meldet_jeder_weg_einen_eigenen_verstoss()
    {
        var wege = new[]
        {
            Weg("GET", "/api/a/{id}", Parameter<Kontextattrappe>("kontext"), Parameter<int>("id")),
            Weg("GET", "/api/b", Parameter<Kontextattrappe>("kontext")),
            Weg("PUT", "/api/c", Parameter<Guid>("kennung"), Parameter<long>("zahl"))
        };

        var verstoesse = Handlersignaturen.Verstoesse(wege, Erlaubt);

        Assert.That(verstoesse, Has.Count.EqualTo(3));
        Assert.That(verstoesse.Count(verstoss => verstoss.Contains("/api/b", StringComparison.Ordinal)), Is.Zero);
    }

    private static Wegsignatur Weg(string methode, string muster, params Handlerparameter[] parameter) =>
        new(methode, muster, parameter, true);

    private static Handlerparameter Parameter<T>(string name) => new(name, typeof(T), false);

    private sealed class Kontextattrappe;

    private sealed record Datensatz(string Wert);
}
