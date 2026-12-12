using KanbanE.BL.Boardkopie;
using KanbanE.BL.Boards;
using KanbanE.BL.IntegrationTests.Boards;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Klassenvorgabe;
using static KanbanE.BL.IntegrationTests.Klassenvorgabe.KlassenRepositoryTests;

namespace KanbanE.BL.IntegrationTests.Klassenvorgabe.Boardklassen;

// B1255 (ADR-0082 Entscheidung 6; Angriffsmatrix I0077): die Kopie eines Boards trägt die Einstellung der Klassen — Quelle, Zeilen, Identitäten —, nie eine zweite Wahrheit.
[TestFixture]
public sealed class KlassenBeimDuplizierenTests
{
    private static readonly Klasse Defekt = Bug with { Bezeichnung = "Defekt", Farbe = "teal" };

    [Test]
    public async Task Wenn_die_Vorlage_eigene_Klassen_hat_dann_traegt_die_Kopie_dieselbe_Liste_mit_denselben_Identitaeten_und_eigenem_Audit()
    {
        await using var welt = await Klassenwelt.MitBugUndFeatureAsync();
        var vorlage = await welt.BoardAsync("Vorlage");
        await welt.WaehleDirektAsync(vorlage.Id, Klassenquelle.Eigene, Klassenwelt.Risiko, Defekt);
        var vorher = await welt.ZustandAsync(vorlage.Id);

        var kopie = await DupliziereAsync(welt, vorlage, "Kopie Eigene");

        Assert.That((Klasse[])[.. await welt.LiesAsync(kopie.Id)], Is.EqualTo(new[] { Klassenwelt.Risiko, Defekt }));
        Assert.That(await welt.LiesAsync(kopie.Id) is { Quelle: Klassenquelle.Eigene });
        Assert.That(await IdentitaetenAsync(welt, kopie.Id), Is.EqualTo(await IdentitaetenAsync(welt, vorlage.Id)), "gleiche KlasseId, nie neu eingeführt");
        Assert.That(await welt.ZustandAsync(vorlage.Id), Is.EqualTo(vorher), "die Vorlage bleibt byte-gleich");
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.BoardKlasse WHERE BoardId = {kopie.Id} AND AngelegtVonBenutzerId = {welt.Mi.Id} AND GeaendertVonBenutzerId = {welt.Mi.Id};"),
            Is.EqualTo(2), "Audit der Kopie");
    }

    [Test]
    public async Task Wenn_die_Vorlage_eigene_leer_hat_dann_hat_die_Kopie_Quelle_eigene_und_keine_Zeilen()
    {
        await using var welt = await Klassenwelt.MitBugUndFeatureAsync();
        var vorlage = await welt.BoardAsync("Vorlage");
        await welt.WaehleDirektAsync(vorlage.Id, Klassenquelle.Eigene);

        var kopie = await DupliziereAsync(welt, vorlage, "Kopie Leer");

        var liste = await welt.LiesAsync(kopie.Id);
        Assert.That((liste.Quelle, liste.Anzahl), Is.EqualTo((Klassenquelle.Eigene, 0)), "leer, aber nicht „keine“ und nicht die Vorgabe");
    }

    [Test]
    public async Task Wenn_die_Vorlage_keine_Klassen_hat_dann_hat_die_Kopie_Quelle_keine()
    {
        await using var welt = await Klassenwelt.MitBugUndFeatureAsync();
        var vorlage = await welt.BoardAsync("Vorlage");
        await welt.WaehleDirektAsync(vorlage.Id, Klassenquelle.Keine);

        var kopie = await DupliziereAsync(welt, vorlage, "Kopie Keine");

        var liste = await welt.LiesAsync(kopie.Id);
        Assert.That((liste.Quelle, liste.Anzahl), Is.EqualTo((Klassenquelle.Keine, 0)));
    }

    [Test]
    public async Task Wenn_die_Vorlage_der_Vorgabe_folgt_dann_hat_die_Kopie_keine_Wahlzeile_und_zeigt_spaetere_Aenderungen_der_Vorgabe()
    {
        await using var welt = await Klassenwelt.MitBugUndFeatureAsync();
        var vorlage = await welt.BoardAsync("Vorlage");

        var kopie = await DupliziereAsync(welt, vorlage, "Kopie Vorgabe");
        await welt.Repository.AendernAsync(Bug with { Bezeichnung = "Fehler im Betrieb" }, welt.Welt.Superadmin.Id, Boardwelt.Zehn.AddHours(1));

        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.BoardKlassenwahl WHERE BoardId = {kopie.Id};"), Is.Zero, "keine Wahlzeile entsteht");
        var liste = await welt.LiesAsync(kopie.Id);
        Assert.That((liste.Quelle, ((Klasse[])[.. liste]).Select(k => k.Bezeichnung)), Is.EqualTo((Klassenquelle.Vorgabe, new[] { "Fehler im Betrieb", "Funktion" })));
    }

    [Test]
    public async Task Wenn_die_Vorlage_waehrend_des_Kopierens_die_Quelle_wechselt_dann_wartet_der_Wechsel_und_die_Kopie_bleibt_ein_Stand()
    {
        await using var welt = await Klassenwelt.MitBugUndFeatureAsync();
        var vorlage = await welt.BoardAsync("Vorlage");
        await welt.WaehleDirektAsync(vorlage.Id, Klassenquelle.Eigene, Klassenwelt.Risiko, Defekt);
        var nachWahl = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var weiter = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var duplizieren = new BoardDuplizieren(welt.Verbindung, welt.Welt.Uhr, new LeererEreignisverteiler())
        {
            Haken = async (_, _) =>
            {
                nachWahl.SetResult();
                await weiter.Task;
            }
        };

        var kopieren = duplizieren.AusfuehrenAsync(welt.Mi, vorlage.Slug, "Kopie im Wettlauf");
        await nachWahl.Task.WaitAsync(TimeSpan.FromSeconds(20));
        var wechsel = welt.SetzeQuelleAsync("vorlage", "keine");
        var wartetDerWechsel = await Warteschlange.WarteBisBlockiertAsync(welt.Verbindung, wechsel);
        weiter.SetResult();
        var ausgang = await kopieren;
        await wechsel;

        Assert.That(wartetDerWechsel, Is.True, "der Wechsel wartet auf die Sperre der Vorlagenzeile, solange die Kopie läuft");
        var kopie = ((Kopierergebnis.Dupliziert)ausgang).Board;
        var liste = await welt.LiesAsync(kopie.Id);
        Assert.That((liste.Quelle, liste.Anzahl), Is.EqualTo((Klassenquelle.Eigene, 2)), "die Kopie trägt den Stand von vor dem Wechsel: Wahl und Zeilen zusammen");
        Assert.That((await welt.LiesAsync(vorlage.Id)).Quelle, Is.EqualTo(Klassenquelle.Keine), "danach wirkt der Wechsel an der Vorlage");
    }

    [Test]
    public async Task Wenn_die_Kopie_beginnt_waehrend_die_Vorlage_zwischen_zwei_Schreibschritten_wechselt_dann_wartet_die_Kopie_und_sieht_nur_ganze_Staende()
    {
        await using var welt = await Klassenwelt.MitBugUndFeatureAsync();
        var vorlage = await welt.BoardAsync("Vorlage");
        await welt.WaehleDirektAsync(vorlage.Id, Klassenquelle.Eigene, Klassenwelt.Risiko, Defekt);
        var nachLoeschen = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var weiter = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var quelle = new KanbanE.BL.Klassenvorgabe.Boardklassen.KlassenquelleSetzen(welt.Zugang, welt.Welt.Uhr, new LeererEreignisverteiler(), null,
            async (schritt, _) =>
            {
                nachLoeschen.SetResult();
                await weiter.Task;
            });
        var erlaubt = await welt.ErlaubtAsync("vorlage");

        var wechsel = quelle.AusfuehrenAsync(welt.Mi, erlaubt, "keine", default);
        await nachLoeschen.Task.WaitAsync(TimeSpan.FromSeconds(20));
        var kopieren = new BoardDuplizieren(welt.Verbindung, welt.Welt.Uhr, new LeererEreignisverteiler()).AusfuehrenAsync(welt.Mi, vorlage.Slug, "Kopie danach");
        var wartetDieKopie = await Warteschlange.WarteBisBlockiertAsync(welt.Verbindung, kopieren);
        weiter.SetResult();
        await wechsel;
        var kopie = ((Kopierergebnis.Dupliziert)await kopieren).Board;

        Assert.That(wartetDieKopie, Is.True, "die Kopie wartet auf die Sperre der Vorlagenzeile");
        var liste = await welt.LiesAsync(kopie.Id);
        Assert.That((liste.Quelle, liste.Anzahl), Is.EqualTo((Klassenquelle.Keine, 0)), "nie `eigene` ohne Zeilen und nie `keine` mit Zeilen");
    }

    private static async Task<Board> DupliziereAsync(Klassenwelt welt, Board vorlage, string titel)
    {
        var ausgang = await new BoardDuplizieren(welt.Verbindung, welt.Welt.Uhr, new LeererEreignisverteiler()).AusfuehrenAsync(welt.Mi, vorlage.Slug, titel);
        Assert.That(ausgang, Is.TypeOf<Kopierergebnis.Dupliziert>());
        return ((Kopierergebnis.Dupliziert)ausgang).Board;
    }

    private static async Task<string> IdentitaetenAsync(Klassenwelt welt, int boardId) =>
        (string)(await Datenbank.LiesWertAsync(welt.Verbindung, $"""
            SELECT ISNULL(STRING_AGG(CAST(KlasseId AS VARCHAR(12)), ',') WITHIN GROUP (ORDER BY Position), 'keine')
              FROM dbo.BoardKlasse
             WHERE BoardId = {boardId};
            """))!;
}
