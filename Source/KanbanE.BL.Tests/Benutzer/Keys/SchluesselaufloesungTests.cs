using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Keys;

namespace KanbanE.BL.Tests.Benutzer.Keys;

[TestFixture]
public sealed class SchluesselaufloesungTests
{
    [Test]
    public async Task Wenn_die_Form_falsch_ist_dann_wird_die_Datenquelle_nicht_aufgerufen()
    {
        var datenquelle = new ZaehlenderSuchweg(null);
        var aufloesung = new Schluesselaufloesung(datenquelle.FindeAsync);

        var ergebnis = await aufloesung.AufloesenAsync("kein Schlüssel", CancellationToken.None);

        Assert.That(ergebnis, Is.EqualTo(new Keyaufloesung(null, "key.form")));
        Assert.That(datenquelle.Hashes, Is.Empty);
    }

    [Test]
    public async Task Wenn_die_Form_stimmt_dann_wird_genau_einmal_nach_dem_Hash_gesucht()
    {
        var datenquelle = new ZaehlenderSuchweg(null);
        var aufloesung = new Schluesselaufloesung(datenquelle.FindeAsync);
        var wert = Schluesselwert.StelleAus(new byte[32]);

        var ergebnis = await aufloesung.AufloesenAsync(wert, CancellationToken.None);

        Assert.That(ergebnis, Is.EqualTo(new Keyaufloesung(null, "key.unbekannt")));
        Assert.That(datenquelle.Hashes, Is.EqualTo(new[] { Schluesselwert.HashVon(wert) }));
    }

    [Test]
    public async Task Wenn_der_Key_gefunden_wird_dann_enthaelt_seine_Identitaet_keinen_Sitzungswert()
    {
        var keyId = Guid.NewGuid();
        var datenquelle = new ZaehlenderSuchweg(new Keybenutzer(8, "mi", "mi", false, 9, keyId, true, false));
        var aufloesung = new Schluesselaufloesung(datenquelle.FindeAsync);

        var ergebnis = await aufloesung.AufloesenAsync(Schluesselwert.StelleAus(new byte[32]), CancellationToken.None);

        var erwartet = new AngemeldeterBenutzer(8, "mi", "mi", false, "", true, 9, Zugangsart.Key, keyId);
        Assert.That(ergebnis, Is.EqualTo(new Keyaufloesung(erwartet, null)));
        Assert.That(datenquelle.Hashes, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task Wenn_der_Key_widerrufen_ist_dann_gibt_es_keinen_Benutzer_und_der_Grund_ist_key_widerrufen()
    {
        var datenquelle = new ZaehlenderSuchweg(new Keybenutzer(8, "mi", "mi", false, 9, Guid.NewGuid(), false, true));
        var aufloesung = new Schluesselaufloesung(datenquelle.FindeAsync);

        var ergebnis = await aufloesung.AufloesenAsync(Schluesselwert.StelleAus(new byte[32]), CancellationToken.None);

        Assert.That(ergebnis, Is.EqualTo(new Keyaufloesung(null, "key.widerrufen")));
        Assert.That(datenquelle.Hashes, Has.Count.EqualTo(1));
    }

    private sealed class ZaehlenderSuchweg(Keybenutzer? benutzer)
    {
        public List<string> Hashes { get; } = [];

        public Task<Keybenutzer?> FindeAsync(string hash, CancellationToken ct)
        {
            Hashes.Add(hash);
            return Task.FromResult(benutzer);
        }
    }
}
