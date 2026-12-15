using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Handelnde;
using KanbanE.BL.Boards.Einstellungen;
using KanbanE.BL.Personen;

namespace KanbanE.BL.Tests.Boards.Einstellungen;

// B1507 (I0046, ADR-0101 Festlegung 6): das zweite Schloss. Die Verbindungszeichenfolge zeigt auf einen Port, an dem nichts lauscht: berührt eine Prüfung die Datenbank,
// wirft sie (SqlException) und der Test ist rot — „ohne Datenbankzugriff“ ist damit bewiesen, nicht behauptet.
[TestFixture]
public class BoardeinstellungszugangSchlossTests
{
    private const string Unerreichbar = "Server=127.0.0.1,1;Database=kanbanE_Test_ohne;User Id=nie;Password=nie;Connect Timeout=1;TrustServerCertificate=true";

    private static readonly Handelnder Entw = new(7, "entw", "Entwickler-Agent", Personenart.Agent);

    private static AngemeldeterBenutzer Benutzer(Zugangsart zugang, Handelnder? handelnde = null) =>
        new(1, "mira", "mi", false, "hash", false, 11, zugang, zugang == Zugangsart.Key ? Guid.NewGuid() : null, handelnde);

    [Test]
    public void Wenn_der_Benutzer_gefragt_wird_dann_darf_einrichten_eine_Sitzung_und_ein_Key_als_eigene_Person_nie_ein_Agent()
    {
        Assert.Multiple(() =>
        {
            Assert.That(Boardeinstellungszugang.DarfEinrichten(Benutzer(Zugangsart.Sitzung)), Is.True);
            Assert.That(Boardeinstellungszugang.DarfEinrichten(Benutzer(Zugangsart.Key)), Is.True);
            Assert.That(Boardeinstellungszugang.DarfEinrichten(Benutzer(Zugangsart.Key, Entw)), Is.False);
            Assert.That(Boardeinstellungszugang.HatSitzung(Benutzer(Zugangsart.Key)), Is.False, "HatSitzung bleibt die strenge Vorprüfung der übrigen Einstellungen");
            Assert.That(Boardeinstellungszugang.HatSitzung(Benutzer(Zugangsart.Sitzung)), Is.True);
        });
    }

    [Test]
    public async Task Wenn_ein_Agent_die_Vorpruefung_durchlaeuft_dann_ist_die_Sitzung_erforderlich_ohne_Datenbankzugriff()
    {
        var zugang = new Boardeinstellungszugang(Unerreichbar, Einstellungszugangsart.SitzungOderKeyAlsEigenePerson);

        var zugriff = await zugang.PruefeAsync(Benutzer(Zugangsart.Key, Entw), "entwicklung", CancellationToken.None);

        Assert.That(zugriff, Is.TypeOf<Einstellungszugriff.SitzungErforderlich>());
    }

    [Test]
    public async Task Wenn_ein_Agent_unter_die_Sperre_will_dann_ist_die_Sitzung_erforderlich_ohne_Sperre_und_ohne_Aktion()
    {
        var zugang = new Boardeinstellungszugang(Unerreichbar, Einstellungszugangsart.SitzungOderKeyAlsEigenePerson);
        var aktionen = 0;
        var haken = 0;

        var ergebnis = await zugang.UnterSperreAsync(Benutzer(Zugangsart.Key, Entw), 1,
            _ =>
            {
                aktionen++;
                return Task.FromResult("gelaufen");
            },
            abweisung => abweisung.GetType().Name, _ =>
            {
                haken++;
                return Task.CompletedTask;
            }, CancellationToken.None);

        Assert.That(ergebnis, Is.EqualTo(nameof(Einstellungsabweisung.SitzungErforderlich)));
        Assert.That((aktionen, haken), Is.EqualTo((0, 0)), "weder die Handlung noch der Haken vor der Sperre laufen");
    }

    [Test]
    public async Task Wenn_die_Gruppe_nur_die_Sitzung_kennt_dann_bleibt_auch_ein_Key_als_eigene_Person_ausgesperrt_ohne_Datenbankzugriff()
    {
        var zugang = new Boardeinstellungszugang(Unerreichbar);

        var zugriff = await zugang.PruefeAsync(Benutzer(Zugangsart.Key), "entwicklung", CancellationToken.None);
        var unterSperre = await zugang.UnterSperreAsync(Benutzer(Zugangsart.Key), 1, _ => Task.FromResult("gelaufen"),
            abweisung => abweisung.GetType().Name, null, CancellationToken.None);

        Assert.That(zugriff, Is.TypeOf<Einstellungszugriff.SitzungErforderlich>(), "Fever, Berichtsbasis, Anwendungen, Transkripte: der Key bleibt draußen (E2)");
        Assert.That(unterSperre, Is.EqualTo(nameof(Einstellungsabweisung.SitzungErforderlich)));
    }
}
