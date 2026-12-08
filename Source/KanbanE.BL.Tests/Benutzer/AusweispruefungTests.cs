using KanbanE.BL.Benutzer;

namespace KanbanE.BL.Tests.Benutzer;

[TestFixture]
public sealed class AusweispruefungTests
{
    private static readonly Guid KeyId = Guid.NewGuid();

    [Test]
    public async Task Wenn_die_Sitzung_noch_gilt_dann_liefert_die_Pruefung_den_frischen_Benutzer_und_fragt_den_Key_nie()
    {
        var naht = new Naehte { Sitzung = Sitzungsbenutzer(mussPasswortAendern: true) };
        var pruefung = naht.Baue();

        var stand = await pruefung.PruefeOhneVermerkAsync(Sitzungsbenutzer(), CancellationToken.None);

        Assert.That(stand.Benutzer?.MussPasswortAendern, Is.True, "der Benutzer ist der frische, nicht der vom Öffnen");
        Assert.That(stand.Verlustgrund, Is.Null);
        Assert.That(naht.SitzungsHashes, Is.EqualTo(new[] { "hash" }));
        Assert.That(naht.Schluessel, Is.Empty);
    }

    [Test]
    public async Task Wenn_die_Sitzung_fehlt_dann_ist_der_Grund_sitzung()
    {
        var naht = new Naehte();

        var stand = await naht.Baue().PruefeOhneVermerkAsync(Sitzungsbenutzer(), CancellationToken.None);

        Assert.That(stand, Is.EqualTo(new Ausweisstand(null, "sitzung")));
    }

    [Test]
    public async Task Wenn_der_Key_noch_gilt_dann_liefert_die_Pruefung_den_Benutzer_mit_gesetzter_Passwortpflicht_und_fragt_die_Sitzung_nie()
    {
        var naht = new Naehte { Key = Keybenutzer(KeyId, mussPasswortAendern: true) };

        var stand = await naht.Baue().PruefeOhneVermerkAsync(Keybenutzer(KeyId), CancellationToken.None);

        Assert.That(stand.Benutzer?.MussPasswortAendern, Is.True, "der Endpunkt beendet bei gesetzter Pflicht");
        Assert.That(stand.Verlustgrund, Is.Null);
        Assert.That(naht.Schluessel, Is.EqualTo(new[] { KeyId }), "gefragt wird nach der KeyId des Ausweises");
        Assert.That(naht.SitzungsHashes, Is.Empty);
    }

    [Test]
    public async Task Wenn_der_Key_widerrufen_oder_der_Benutzer_geloescht_ist_dann_ist_der_Grund_key()
    {
        var naht = new Naehte();

        var stand = await naht.Baue().PruefeOhneVermerkAsync(Keybenutzer(KeyId), CancellationToken.None);

        Assert.That(stand, Is.EqualTo(new Ausweisstand(null, "key")));
    }

    [Test]
    public async Task Wenn_hinter_der_Kennung_ein_anderer_Key_gilt_dann_rettet_er_den_Strom_nicht()
    {
        var naht = new Naehte { Key = Keybenutzer(Guid.NewGuid()) };

        var stand = await naht.Baue().PruefeOhneVermerkAsync(Keybenutzer(KeyId), CancellationToken.None);

        Assert.That(stand, Is.EqualTo(new Ausweisstand(null, "key")));
    }

    [Test]
    public async Task Wenn_hinter_der_Kennung_ein_anderer_Benutzer_steht_dann_endet_der_Strom()
    {
        var naht = new Naehte { Key = Keybenutzer(KeyId) with { Id = 99 } };

        var stand = await naht.Baue().PruefeOhneVermerkAsync(Keybenutzer(KeyId), CancellationToken.None);

        Assert.That(stand, Is.EqualTo(new Ausweisstand(null, "key")));
    }

    [Test]
    public async Task Wenn_ein_Key_ohne_Kennung_geprueft_wird_dann_endet_der_Strom_ohne_Abfrage()
    {
        var naht = new Naehte { Key = Keybenutzer(KeyId) };

        var stand = await naht.Baue().PruefeOhneVermerkAsync(Keybenutzer(null), CancellationToken.None);

        Assert.That(stand, Is.EqualTo(new Ausweisstand(null, "key")));
        Assert.That(naht.Schluessel, Is.Empty);
    }

    [Test]
    public void Wenn_der_Zugang_unbekannt_ist_dann_wirft_die_Pruefung_statt_weiterzumachen()
    {
        var naht = new Naehte { Sitzung = Sitzungsbenutzer(), Key = Keybenutzer(KeyId) };
        var unbekannt = Sitzungsbenutzer() with { Zugang = (Zugangsart)99 };

        Assert.ThrowsAsync<ArgumentOutOfRangeException>(async () => await naht.Baue().PruefeOhneVermerkAsync(unbekannt, CancellationToken.None));
        Assert.That(naht.SitzungsHashes.Count + naht.Schluessel.Count, Is.Zero);
    }

    [Test]
    public void Wenn_die_Datenbank_im_Herzschlag_nicht_antwortet_dann_geht_die_Ausnahme_nach_oben()
    {
        var pruefung = new Ausweispruefung((_, _) => throw new TimeoutException(), (_, _) => throw new TimeoutException());

        Assert.ThrowsAsync<TimeoutException>(async () => await pruefung.PruefeOhneVermerkAsync(Keybenutzer(KeyId), CancellationToken.None));
    }

    private static AngemeldeterBenutzer Sitzungsbenutzer(bool mussPasswortAendern = false) =>
        new(8, "mi", "mi", false, "hash", mussPasswortAendern, 9, Zugangsart.Sitzung);

    private static AngemeldeterBenutzer Keybenutzer(Guid? keyId, bool mussPasswortAendern = false) =>
        new(8, "mi", "mi", false, "", mussPasswortAendern, 9, Zugangsart.Key, keyId);

    private sealed class Naehte
    {
        public AngemeldeterBenutzer? Sitzung { get; init; }
        public AngemeldeterBenutzer? Key { get; init; }
        public List<string> SitzungsHashes { get; } = [];
        public List<Guid> Schluessel { get; } = [];

        public Ausweispruefung Baue() => new(
            (hash, _) =>
            {
                SitzungsHashes.Add(hash);
                return Task.FromResult(Sitzung);
            },
            (keyId, _) =>
            {
                Schluessel.Add(keyId);
                return Task.FromResult(Key);
            });
    }
}
