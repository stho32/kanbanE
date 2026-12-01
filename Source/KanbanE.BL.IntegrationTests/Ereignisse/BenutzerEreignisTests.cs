using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.IntegrationTests.Benutzer;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Ereignisse;

[TestFixture]
public sealed class BenutzerEreignisTests
{
    [TestCase(false)]
    [TestCase(true)]
    public async Task Wenn_ein_Benutzerereignis_angehaengt_wird_dann_folgt_es_der_Transaktion(bool rollback)
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var verbindungszeichenfolge = datenbank.Verbindungszeichenfolge;
        var zugriff = new SqlZugriff();
        var jetzt = new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
        const string neuerWert = """{"beendeteSitzungen":2,"osBenutzer":"betrieb"}""";
        const string zaehle = "SELECT COUNT(*) FROM dbo.BenutzerEreignis;";

        Task<long> Anhaengen() => zugriff.MitVerbindungAsync(verbindungszeichenfolge, verbindung =>
            verbindung.InTransaktionAsync(async transaktion =>
            {
                var nummer = await new BenutzerEreignisRepository().AnhaengenAsync(transaktion, "benutzer.passwort-notweg",
                    1, null, neuerWert, jetzt, default);
                var anzahl = await transaktion.LiesAsync(zaehle, [], leser => leser.GetInt32(0), default);
                Assert.That(anzahl.Single(), Is.EqualTo(1));
                if (rollback)
                {
                    throw new AbbruchDerProbe();
                }

                return nummer;
            }, default));

        Assert.That(await Datenbank.ZaehleAsync(verbindungszeichenfolge, zaehle), Is.Zero);
        if (rollback)
        {
            Assert.ThrowsAsync<AbbruchDerProbe>(async () => await Anhaengen());
            Assert.That(await Datenbank.ZaehleAsync(verbindungszeichenfolge, zaehle), Is.Zero);
            return;
        }

        var nr = await Anhaengen();
        var zeilen = await zugriff.MitVerbindungAsync(verbindungszeichenfolge, verbindung => verbindung.LiesAsync("""
            SELECT Nr, Art, BetroffenerBenutzerId, BenutzerId, PersonId, Nachgetragen, Zeitpunkt, GeschriebenAm, AlterWert, NeuerWert
              FROM dbo.BenutzerEreignis;
            """, [], leser => (leser.GetInt64(0), leser.GetString(1), leser.GetInt32(2), leser.IsDBNull(3),
            leser.IsDBNull(4), leser.GetBoolean(5), leser.GetDateTimeOffset(6), leser.GetDateTimeOffset(7),
            leser.IsDBNull(8), leser.GetString(9)), default));
        Assert.That(zeilen.Single(), Is.EqualTo((nr, "benutzer.passwort-notweg", 1, true, true, false, jetzt, jetzt, true, neuerWert)));
    }

    private sealed class AbbruchDerProbe : Exception;
}
