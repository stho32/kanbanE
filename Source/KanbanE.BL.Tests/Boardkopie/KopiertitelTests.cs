using KanbanE.BL.Benutzer;
using KanbanE.BL.Boardkopie;
using KanbanE.BL.Boards;
using KanbanE.BL.Ereignisse;

namespace KanbanE.BL.Tests.Boardkopie;

[TestFixture]
public sealed class KopiertitelTests
{
    [TestCase(Zugangsart.Key)]
    [TestCase((Zugangsart)99)]
    public async Task Wenn_keine_Sitzung_vorliegt_dann_wird_der_Kopierzug_ohne_Datenbankzugriff_abgewiesen(Zugangsart zugang)
    {
        var benutzer = new AngemeldeterBenutzer(1, "mira", "mi", true, "ausweis", false, 1, zugang);
        var kopieren = new BoardDuplizieren("Keine Datenbankverbindung", TimeProvider.System, new LeererEreignisverteiler());

        var ausgang = await kopieren.AusfuehrenAsync(benutzer, "vorlage-projekt", "Projekt Alpha");

        Assert.That(ausgang, Is.EqualTo(new Kopierergebnis.OhneZugang(SitzungErforderlich: true)));
    }

    [TestCase(" ", Titelgrund.Leer)]
    [TestCase("🚀", Titelgrund.OhneAdresse)]
    [TestCase("Projekt\nAlpha", Titelgrund.Ungueltig)]
    public async Task Wenn_der_Titel_ungueltig_ist_dann_wird_er_ohne_Datenbankzugriff_abgewiesen(string titel, Titelgrund grund)
    {
        var benutzer = new AngemeldeterBenutzer(1, "mira", "mi", false, "sitzung", false, 1, Zugangsart.Sitzung);
        var kopieren = new BoardDuplizieren("Keine Datenbankverbindung", TimeProvider.System, new LeererEreignisverteiler());

        var ausgang = await kopieren.AusfuehrenAsync(benutzer, "vorlage-projekt", titel);

        Assert.That(ausgang, Is.EqualTo(new Kopierergebnis.TitelAbgewiesen(grund)));
    }

    [Test]
    public async Task Wenn_ein_Titel_101_Codepunkte_hat_dann_wird_er_ohne_Datenbankzugriff_abgewiesen()
    {
        var benutzer = new AngemeldeterBenutzer(1, "mira", "mi", false, "sitzung", false, 1, Zugangsart.Sitzung);
        var kopieren = new BoardDuplizieren("Keine Datenbankverbindung", TimeProvider.System, new LeererEreignisverteiler());
        var titel = new string('a', 101);

        var ausgang = await kopieren.AusfuehrenAsync(benutzer, "vorlage-projekt", titel);

        Assert.That(ausgang, Is.EqualTo(new Kopierergebnis.TitelAbgewiesen(Titelgrund.ZuLang)));
    }
}
