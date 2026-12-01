using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Anmelden;
using KanbanE.BL.Benutzer.Notweg;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Benutzer.Notweg;

[TestFixture]
public sealed class SuperadminNotwegTests
{
    private static readonly DateTimeOffset Jetzt = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    [TestCase(12)]
    [TestCase(128)]
    public async Task Wenn_die_Eingabe_an_der_Passwortgrenze_liegt_dann_wird_genau_einmal_gehasht_und_ersetzt(int laenge)
    {
        await using var db = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var fall = await NotwegRepositoryTests.LegeSuperadminAnAsync(db);
        var verfahren = new ZaehlendesVerfahren();
        var passwort = new string('n', laenge);
        var eingabe = new GestelltePassworteingabe(new Passwortpaar(passwort, passwort));
        var notweg = new SuperadminNotweg(fall.Repository, verfahren, new GestellteUhr(Jetzt));

        var ausgang = await notweg.SetzeNeuAsync(eingabe, "betrieb");

        Assert.That(ausgang, Is.EqualTo(new Notwegausgang(Notwegstatus.Gesetzt, 2)));
        Assert.That(verfahren.AnzahlHashes, Is.EqualTo(1));
        var gespeichert = await fall.Repository.LiesPasswortHashAsync(fall.Id, default);
        Assert.That(gespeichert, Is.Not.Null);
        Assert.That(verfahren.Stimmt(gespeichert!, passwort), Is.True);
        Assert.That(verfahren.Stimmt(gespeichert!, NotwegRepositoryTests.Alt), Is.False);
    }

    [TestCase("ungleich", Notwegstatus.EingabenVerschieden)]
    [TestCase("kurz", Notwegstatus.PasswortZuKurz)]
    [TestCase("lang", Notwegstatus.PasswortZuLang)]
    [TestCase("fehlend", Notwegstatus.KeineEingabe)]
    [TestCase("Zeilengrenze", Notwegstatus.ZeileZuLang)]
    public async Task Wenn_die_Eingabe_nicht_gueltig_ist_dann_wird_weder_gehasht_noch_geschrieben(string variante, Notwegstatus erwartet)
    {
        await using var db = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var fall = await NotwegRepositoryTests.LegeSuperadminAnAsync(db);
        var verfahren = new ZaehlendesVerfahren();
        var notweg = new SuperadminNotweg(fall.Repository, verfahren, new GestellteUhr(Jetzt));
        var eingabe = new GestelltePassworteingabe(variante switch
        {
            "ungleich" => new Passwortpaar("neues-passwort-2026", "neues-passwort-2027"),
            "kurz" => new Passwortpaar(new string('n', 11), new string('n', 11)),
            "lang" => new Passwortpaar(new string('n', 129), new string('n', 129)),
            "fehlend" => new Passwortpaar("neues-passwort-2026", null),
            "Zeilengrenze" => new Passwortpaar(null, null, istZeileZuLang: true),
            _ => throw new ArgumentOutOfRangeException(nameof(variante))
        });

        var ausgang = await notweg.SetzeNeuAsync(eingabe, "betrieb");

        Assert.That(ausgang.Status, Is.EqualTo(erwartet));
        Assert.That(verfahren.AnzahlHashes, Is.Zero);
        Assert.That(await fall.Repository.LiesPasswortHashAsync(fall.Id, default), Is.EqualTo(fall.AlterHash));
        Assert.That(await Datenbank.ZaehleAsync(db.Verbindungszeichenfolge, "SELECT COUNT(*) FROM dbo.BenutzerEreignis;"), Is.Zero);
        Assert.That(await Datenbank.ZaehleAsync(db.Verbindungszeichenfolge, "SELECT COUNT(*) FROM dbo.Sitzung;"), Is.EqualTo(2));
    }

    private sealed class GestelltePassworteingabe(Passwortpaar eingabe) : IPassworteingabe
    {
        public int MaximaleVersuche => 1;
        public Passwortpaar Lies() => eingabe;
        public void MeldeFehlversuch(Notwegstatus status) =>
            throw new InvalidOperationException("Umgeleitete Eingabe hat keinen weiteren Versuch.");
    }

    private sealed class ZaehlendesVerfahren : IPasswortverfahren
    {
        private readonly Passwort _passwort = new(new Zufall());

        public int AnzahlHashes { get; private set; }

        public Passworthash Hashe(string passwort)
        {
            AnzahlHashes++;
            return _passwort.Hashe(passwort);
        }

        public bool Stimmt(Passworthash hash, string passwort) => _passwort.Stimmt(hash, passwort);

        public bool BrauchtNeuHash(Passworthash hash) => _passwort.BrauchtNeuHash(hash);
    }
}
