using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Anmelden;
using KanbanE.BL.Benutzer.Bremse;
using KanbanE.BL.Benutzer.Keys;
using KanbanE.BL.Benutzer.Verzeichnis;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.IntegrationTests.Benutzer.Anmelden;
using KanbanE.BL.IntegrationTests.Testhilfen;
using Serilog.Core;

namespace KanbanE.BL.IntegrationTests.Benutzer;

// B0408: ein gelöschter Benutzer ist für Sitzung, Key, Anmeldung und Suche unbekannt (ADR-0043, Matrix I4, I5, I6, I9).
[TestFixture]
public sealed class GeloeschteOhneZugangTests
{
    private const string Passwortvonmi = "mi-passwort-2026-loeschen";
    private static readonly DateTimeOffset Beginn = new(2026, 12, 2, 10, 0, 0, TimeSpan.Zero);

    [Test]
    public async Task Wenn_mi_geloescht_ist_dann_loesen_weder_Sitzung_noch_Herzschlag_noch_Key_sie_auf()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var fall = await LegeMiMitSitzungUndKeyAnAsync(datenbank);
        var sitzung = new Sitzung(fall.Repository, new GestellteUhr(Beginn));
        var keys = new Schluesselaufloesung(new ApiKeyRepository(datenbank.Verbindungszeichenfolge),
            new GestellteUhr(Beginn), Logger.None);
        var vorherSitzung = await sitzung.AufloesenAsync(fall.Sitzung.Wert);
        var vorherHerzschlag = await sitzung.PruefeOhneVermerkAsync(fall.Sitzung.IdHash, default);
        var vorherKey = await keys.AufloesenAsync(fall.Key, default);

        await MarkiereGeloeschtAsync(fall);

        Assert.That((vorherSitzung?.Kuerzel, vorherHerzschlag?.Kuerzel, vorherKey.Benutzer?.Kuerzel), Is.EqualTo(("mi", "mi", "mi")),
            "Positivkontrolle: vor dem Löschen gelten Sitzung und Key");
        Assert.That(await sitzung.AufloesenAsync(fall.Sitzung.Wert), Is.Null);
        Assert.That(await sitzung.PruefeOhneVermerkAsync(fall.Sitzung.IdHash, default), Is.Null);
        Assert.That(await keys.AufloesenAsync(fall.Key, default), Is.EqualTo(new Keyaufloesung(null, Schluesselaufloesung.UnbekannterKey)));
    }

    [Test]
    public async Task Wenn_mi_geloescht_ist_dann_scheitert_ihre_Anmeldung_wie_die_eines_erfundenen_Namens_mit_genau_einem_Scheinhash()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var fall = await LegeMiMitSitzungUndKeyAnAsync(datenbank);
        await MarkiereGeloeschtAsync(fall);
        var scheinhash = new Passwort(new Zufall()).ErzeugeScheinhash();
        var verfahrenGeloescht = new ZaehlendesPasswortverfahren();
        var verfahrenErfunden = new ZaehlendesPasswortverfahren();

        var geloescht = await ErzeugeAnmeldung(fall.Repository, verfahrenGeloescht, scheinhash).AnmeldenAsync("mi", Passwortvonmi, null);
        var erfunden = await ErzeugeAnmeldung(fall.Repository, verfahrenErfunden, scheinhash).AnmeldenAsync("niemand", Passwortvonmi, null);

        Assert.That(geloescht, Is.EqualTo(erfunden));
        Assert.That(geloescht.Ausgang, Is.EqualTo(Anmeldeausgang.Fehlgeschlagen));
        Assert.That(verfahrenGeloescht.GepruefteHashes, Is.EqualTo(new[] { scheinhash }), "genau ein Scheinhash, nie der Hash von mi");
        Assert.That(verfahrenErfunden.GepruefteHashes, Is.EqualTo(new[] { scheinhash }));
        Assert.That(await AnmeldeRepositoryTests.IdHashesAsync(datenbank), Is.EqualTo(new[] { fall.Sitzung.IdHash }), "keine neue Sitzung");
    }

    [Test]
    public async Task Wenn_mi_zwischen_Passwortpruefung_und_Sitzungsanlage_geloescht_wird_dann_entsteht_keine_Sitzung()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var fall = await LegeMiMitSitzungUndKeyAnAsync(datenbank);
        var haken = new RepositoryMitHaken(fall.Repository, () => Task.CompletedTask, () => MarkiereGeloeschtAsync(fall));
        var scheinhash = new Passwort(new Zufall()).ErzeugeScheinhash();

        var ergebnis = await ErzeugeAnmeldung(haken, new ZaehlendesPasswortverfahren(), scheinhash).AnmeldenAsync("mi", Passwortvonmi, null);

        Assert.That(ergebnis.IstAngemeldet, Is.False);
        Assert.That(await AnmeldeRepositoryTests.IdHashesAsync(datenbank), Is.EqualTo(new[] { fall.Sitzung.IdHash }));
    }

    [Test]
    public async Task Wenn_zwischen_Passwortpruefung_und_Sitzungsanlage_niemand_loescht_dann_entsteht_die_Sitzung()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var fall = await LegeMiMitSitzungUndKeyAnAsync(datenbank);
        var haken = new RepositoryMitHaken(fall.Repository, () => Task.CompletedTask, () => Task.CompletedTask);
        var scheinhash = new Passwort(new Zufall()).ErzeugeScheinhash();

        var ergebnis = await ErzeugeAnmeldung(haken, new ZaehlendesPasswortverfahren(), scheinhash).AnmeldenAsync("mi", Passwortvonmi, null);

        Assert.That(ergebnis.IstAngemeldet, Is.True);
        Assert.That(await AnmeldeRepositoryTests.IdHashesAsync(datenbank), Has.Count.EqualTo(2));
    }

    [Test]
    public async Task Wenn_mi_geloescht_ist_dann_findet_die_Benutzersuche_sie_nicht_und_die_Liste_fuehrt_sie_weiter()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var fall = await LegeMiMitSitzungUndKeyAnAsync(datenbank);
        var verzeichnis = new BenutzerverzeichnisRepository(datenbank.Verbindungszeichenfolge);
        var vorher = await verzeichnis.SucheAsync("mi", 20, default);

        await MarkiereGeloeschtAsync(fall);

        Assert.That(vorher.Zeilenanzahl, Is.EqualTo(1), "Positivkontrolle: vor dem Löschen findet die Suche mi");
        Assert.That((await verzeichnis.SucheAsync("mi", 20, default)).Zeilenanzahl, Is.EqualTo(0));
        Assert.That((await verzeichnis.SucheAsync("Mitarbeiterin", 20, default)).Zeilenanzahl, Is.EqualTo(0));
        Assert.That((await verzeichnis.LiesSeiteAsync("", 0, 40, default)).Gesamt, Is.EqualTo(1), "die Liste des Superadmin liest auch Gelöschte");
    }

    private static Anmeldung ErzeugeAnmeldung(IBenutzerRepository repository, IPasswortverfahren verfahren, Passworthash scheinhash)
    {
        var uhr = new GestellteUhr(Beginn);
        return new Anmeldung(repository, verfahren, scheinhash, new Zufall(), uhr, new Fehlversuchsbremse(uhr),
            new BL.Benutzer.Pruefplatz.Pruefplatz(Environment.ProcessorCount, uhr));
    }

    private static Task<bool> MarkiereGeloeschtAsync(Fall fall) =>
        new SqlZugriff().MitVerbindungAsync(fall.Verbindung, sql =>
            sql.InTransaktionAsync(tx => fall.Repository.MarkiereGeloeschtAsync(tx, fall.Id, Beginn.AddHours(1), default), default));

    private static async Task<Fall> LegeMiMitSitzungUndKeyAnAsync(Testdatenbank datenbank)
    {
        var verbindung = datenbank.Verbindungszeichenfolge;
        var repository = new BenutzerRepository(verbindung);
        var zufall = new Zufall();
        var hash = new Passwort(zufall).Hashe(Passwortvonmi);
        var id = await AnmeldeRepositoryTests.LegeMiAnAsync(datenbank, hash.Wert);
        var sitzung = Sitzungswert.StelleAus(zufall.Bytes(Sitzungswert.ZufallInByte), Beginn);
        await repository.TauscheSitzungAsync(id, hash, sitzung, null, default);
        var key = Schluesselwert.StelleAus(zufall.Bytes(Schluesselwert.ZufallInByte));
        await Datenbank.FuehreAusAsync(verbindung, $"""
            INSERT INTO dbo.ApiKey (KeyId, BenutzerId, Name, SchluesselHash, AngelegtAm)
                 VALUES (NEWID(), {id}, N'factory', '{Schluesselwert.HashVon(key)}', SYSDATETIMEOFFSET());
            """);
        return new Fall(verbindung, repository, id, sitzung, key);
    }

    private sealed record Fall(string Verbindung, BenutzerRepository Repository, int Id, NeueSitzung Sitzung, string Key);
}
