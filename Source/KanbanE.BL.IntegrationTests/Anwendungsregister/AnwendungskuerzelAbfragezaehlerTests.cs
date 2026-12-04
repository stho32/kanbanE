using System.Collections.Immutable;
using KanbanE.BL.Anwendungsregister.Kuerzelwechsel;
using KanbanE.BL.Benutzer;
using KanbanE.BL.IntegrationTests.Aufgaben.Lesen;
using KanbanE.BL.IntegrationTests.Testhilfen;
using Serilog;
using static KanbanE.BL.IntegrationTests.Testhilfen.Abfragezaehler;

namespace KanbanE.BL.IntegrationTests.Anwendungsregister;

// Angriffsmatrix I0201, Linie L1 „Abfragezähler“: der Server zählt, wie oft eine Abfrage auf Anwendung, Register, Herkunft und Texte lief.
// Gezählt wird jede Ausführung am SqlClient (kein Plan-Cache). Je Fall vorher und nachher messen; der Unterschied muss null sein, wo die Matrix „keine Abfrage“ verlangt (A1, A2b, P4, N1, N2, F1, N5, Z2).
[TestFixture]
public sealed class AnwendungskuerzelAbfragezaehlerTests
{
    private static readonly ImmutableArray<string> Ziele = ["kd", "gw", "zz", "KD", "kd ", "5", "kx", "ｋｄ", "kđ", "kdabcdefX", "", "k%64"];

    [Test]
    public async Task A1_A2b_Z2_Wenn_nicht_der_Superadmin_mit_Sitzung_fragt_dann_laeuft_keine_Abfrage_gegen_Anwendung_Register_Herkunft_oder_Texte()
    {
        await using var welt = await EingerichteteWeltAsync();
        using var zaehler = new Abfragezaehler(welt.Welt.Verbindung);
        var superadminMitKey = welt.Welt.Superadmin with { Zugang = Zugangsart.Key };
        var vorher = zaehler.Messe();

        foreach (var benutzer in new[] { welt.Welt.Mi, welt.Welt.Jb, superadminMitKey })
        {
            foreach (var ziel in Ziele)
            {
                var folgen = await welt.Interactor.LiesFolgenAsync(benutzer, ziel, "x1", default);
                var wechsel = await welt.Interactor.AendereAsync(benutzer, ziel, "x1", true, null, default);
                Assert.That(folgen, Is.EqualTo(new AnwendungskuerzelErgebnis.Abgewiesen("recht.fehlt")), $"{benutzer.Anmeldename} {ziel}");
                Assert.That(wechsel, Is.EqualTo(new AnwendungskuerzelErgebnis.Abgewiesen("recht.fehlt")), $"{benutzer.Anmeldename} {ziel}");
            }
        }

        var unterschied = Unterschied(vorher, zaehler.Messe());
        Assert.That(unterschied.Values, Is.All.Zero, "A1/A2b: keine Abfrage auf Anwendung, Register, Herkunft oder Texte");

        var folgenDesSuperadmin = await welt.Interactor.LiesFolgenAsync(welt.Welt.Superadmin, "kd", "x1", default);
        Assert.That(folgenDesSuperadmin, Is.EqualTo(new AnwendungskuerzelErgebnis.Gezaehlt(new(1, 1, 0), AnwendungskuerzelAendern.StandVon(welt.Kd))), "Positivkontrolle");
        var kontrolle = Unterschied(vorher, zaehler.Messe());
        Assert.That(kontrolle[Kuerzelabfrage], Is.EqualTo(2), "der Zähler sieht beide Abfragen des Superadmin: Anwendung lesen und Vergabe prüfen");
        Assert.That(kontrolle[Herkunft], Is.EqualTo(1), "Z7: eine Zählabfrage je Aufruf");
        Assert.That(kontrolle[Aufgabentexte], Is.EqualTo(1));
        Assert.That(kontrolle[Infobereiche], Is.EqualTo(1));
        Assert.That(kontrolle[Register], Is.EqualTo(1), "die Prüfung auf Vergabe liest das Register genau einmal");
    }

    [Test]
    public async Task P4_Wenn_das_Kuerzel_im_Pfad_nicht_der_Form_entspricht_dann_laeuft_keine_Abfrage()
    {
        await using var welt = await EingerichteteWeltAsync();
        using var zaehler = new Abfragezaehler(welt.Welt.Verbindung);
        var vorher = zaehler.Messe();

        foreach (var ziel in new[] { "KD", "kd ", "ｋｄ", "kđ", "kdabcdefX", new string('k', 1000), "", "k%64", " kd", "kd\t", "kd​" })
        {
            var folgen = await welt.Interactor.LiesFolgenAsync(welt.Welt.Superadmin, ziel, "x1", default);
            var wechsel = await welt.Interactor.AendereAsync(welt.Welt.Superadmin, ziel, "x1", true, null, default);
            Assert.That(folgen, Is.EqualTo(new AnwendungskuerzelErgebnis.Abgewiesen("anwendung.unbekannt")), ziel);
            Assert.That(wechsel, Is.EqualTo(new AnwendungskuerzelErgebnis.Abgewiesen("anwendung.unbekannt")), ziel);
        }

        Assert.That(Unterschied(vorher, zaehler.Messe()).Values, Is.All.Zero, "P4: keine Abfrage für ≥ 9 Zeichen und jede Formverletzung");
        var kontrolle = await welt.Interactor.LiesFolgenAsync(welt.Welt.Superadmin, "zz", "x1", default);
        Assert.That(kontrolle, Is.EqualTo(new AnwendungskuerzelErgebnis.Abgewiesen("anwendung.unbekannt")));
        Assert.That(Unterschied(vorher, zaehler.Messe())[Kuerzelabfrage], Is.EqualTo(1), "Positivkontrolle: ein formgültiges Kürzel fragt die Datenbank genau einmal");
    }

    [Test]
    public async Task N1_N2_N5_F1_Wenn_die_Eingabe_oder_das_neue_Kuerzel_abgewiesen_wird_dann_laeuft_keine_Zaehlabfrage()
    {
        await using var welt = await EingerichteteWeltAsync();
        using var zaehler = new Abfragezaehler(welt.Welt.Verbindung);
        var superadmin = welt.Welt.Superadmin;
        var wechsel = await welt.Interactor.AendereAsync(superadmin, "kd", "kx", true, null, default);
        Assert.That(wechsel, Is.TypeOf<AnwendungskuerzelErgebnis.Gewechselt>());
        var vorher = zaehler.Messe();

        foreach (var (neu, fehler) in new[]
                 {
                     ("KX", "anwendung.kuerzel-ungueltig"), ("kx ", "anwendung.kuerzel-ungueltig"), (" kx", "anwendung.kuerzel-ungueltig"),
                     ("k-x", "anwendung.kuerzel-ungueltig"), ("ｋｘ", "anwendung.kuerzel-ungueltig"), ("kх", "anwendung.kuerzel-ungueltig"),
                     ("kx​", "anwendung.kuerzel-ungueltig"), ("", "anwendung.kuerzel-ungueltig"), ("kxabcdefg", "anwendung.kuerzel-ungueltig"),
                     ("�", "anwendung.kuerzel-ungueltig"), ("kx", "kuerzel.unveraendert"), ("kd", "anwendung.kuerzel-vergeben"),
                     ("gw", "anwendung.kuerzel-vergeben")
                 })
        {
            var folgen = await welt.Interactor.LiesFolgenAsync(superadmin, "kx", neu, default);
            var geschrieben = await welt.Interactor.AendereAsync(superadmin, "kx", neu, true, null, default);
            Assert.That(folgen, Is.EqualTo(new AnwendungskuerzelErgebnis.Abgewiesen(fehler)), $"„{neu}“");
            Assert.That(geschrieben, Is.EqualTo(new AnwendungskuerzelErgebnis.Abgewiesen(fehler)), $"„{neu}“");
        }

        var ungebunden = await welt.Interactor.AendereAsync(superadmin, "kx", "ky", false, null, default);
        Assert.That(ungebunden, Is.EqualTo(new AnwendungskuerzelErgebnis.Abgewiesen("kuerzel.unbestaetigt")));

        var unterschied = Unterschied(vorher, zaehler.Messe());
        Assert.That(new[] { unterschied[Herkunft], unterschied[Aufgabentexte], unterschied[Infobereiche] }, Is.All.Zero,
            "N1/N2/N5/F1: Folgen werden erst gezählt, wenn Form, Änderung und Vergabe stimmen; nie vor der Bestätigung beim Wechsel");
        Assert.That(unterschied[Kuerzelabfrage], Is.GreaterThan(0), "der Zähler misst: die Prüfung der Vergabe lief");

        var gezaehlt = await welt.Interactor.LiesFolgenAsync(superadmin, "kx", "ky", default);
        Assert.That(gezaehlt, Is.TypeOf<AnwendungskuerzelErgebnis.Gezaehlt>());
        Assert.That(Unterschied(vorher, zaehler.Messe())[Herkunft], Is.EqualTo(1), "Positivkontrolle");
    }

    private static async Task<Zaehlwelt> EingerichteteWeltAsync()
    {
        var welt = await Aufgabenlesewelt.AnlegenAsync();
        try
        {
            var kd = await welt.RegistriereAsync("kd", "kanbanD");
            await welt.RegistriereAsync("gw", "gitreviewA");
            var login = await welt.LegeAnAsync(welt.Entwicklung, "Login reparieren", "Zu erledigen");
            await welt.GibHerkunftAsync(login, kd, "I0007", "I0008");
            await welt.LegeAnAsync(welt.Personal, "Geheim kd:I0099", "Zu erledigen");
            var protokoll = new LoggerConfiguration().CreateLogger();
            return new Zaehlwelt(welt, new AnwendungskuerzelAendern(welt.Welt.Verbindung, welt.Welt.Uhr, protokoll), kd);
        }
        catch
        {
            await welt.DisposeAsync();
            throw;
        }
    }

    private sealed class Zaehlwelt(Aufgabenlesewelt inhalt, AnwendungskuerzelAendern interactor, int kd) : IAsyncDisposable
    {
        public Boards.Boardwelt Welt => inhalt.Welt;

        public AnwendungskuerzelAendern Interactor => interactor;

        public int Kd => kd;

        public ValueTask DisposeAsync() => inhalt.DisposeAsync();
    }
}
