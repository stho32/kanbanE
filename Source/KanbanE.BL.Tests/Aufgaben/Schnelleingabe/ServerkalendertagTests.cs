using KanbanE.BL.Aufgaben.Schnelleingabe;

namespace KanbanE.BL.Tests.Aufgaben.Schnelleingabe;

[TestFixture]
public sealed class ServerkalendertagTests
{
    [Test]
    public void Wenn_es_in_UTC_23_30_ist_und_die_Zone_Europe_Berlin_dann_ist_heute_der_naechste_Kalendertag()
    {
        var uhr = new Zonenuhr(new DateTimeOffset(2026, 12, 15, 23, 30, 0, TimeSpan.Zero), TimeZoneInfo.FindSystemTimeZoneById("Europe/Berlin"));

        Assert.That(new Serverkalendertag(uhr).Heute(), Is.EqualTo(new DateOnly(2026, 12, 16)));
    }

    [Test]
    public void Wenn_es_in_UTC_23_30_ist_und_die_Zone_UTC_dann_ist_heute_derselbe_Tag()
    {
        var uhr = new Zonenuhr(new DateTimeOffset(2026, 12, 15, 23, 30, 0, TimeSpan.Zero), TimeZoneInfo.Utc);

        Assert.That(new Serverkalendertag(uhr).Heute(), Is.EqualTo(new DateOnly(2026, 12, 15)));
    }

    [Test]
    public void Wenn_die_Zeit_umgestellt_wird_dann_zaehlt_der_Kalendertag_und_nicht_die_Stunde()
    {
        var berlin = TimeZoneInfo.FindSystemTimeZoneById("Europe/Berlin");
        var uhr = new Zonenuhr(new DateTimeOffset(2027, 3, 27, 23, 30, 0, TimeSpan.Zero), berlin);

        Assert.That(new Serverkalendertag(uhr).Heute(), Is.EqualTo(new DateOnly(2027, 3, 28)));
    }

    private sealed class Zonenuhr(DateTimeOffset jetzt, TimeZoneInfo zone) : TimeProvider
    {
        public override TimeZoneInfo LocalTimeZone => zone;

        public override DateTimeOffset GetUtcNow() => jetzt;
    }
}
