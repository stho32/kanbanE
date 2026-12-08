using KanbanE.BL.Nummernkreise;
using KanbanE.BL.Aufgaben;
using KanbanE.BL.Aufgaben.Aendern;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.IntegrationTests.Aufgaben.Lesen;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Ausgliedern;

// B0862 (R00088 K11; Angriffsmatrix I0229 R1–R5): der Rückverweis einer ausgegliederten Aufgabe hängt an der Sicht auf die Quelle, folgt ihrer Umbenennung und kostet
// keine Abfrage mehr.
[TestFixture]
public sealed class AufgabeLesenRueckverweisTests
{
    [Test]
    public async Task K11_R2_Wenn_mi_die_ausgegliederte_Aufgabe_liest_dann_nennt_der_Rueckverweis_Kennung_Nummer_und_Titel_der_Quelle_und_folgt_ihrer_Umbenennung()
    {
        await using var welt = await Ausgliederungswelt.AnlegenAsync();
        var (_, b, _) = await welt.GibT1KlasseLabelsUndMarkenAsync();
        var neu = Ausgliederungswelt.Ausgegliedert(await welt.AusgliedernAsync(welt.Mi, welt.T1, b, "entwicklung", 1));

        var gelesen = Aufgabenlesewelt.Gelesen(await welt.Welt.LiesAsync(welt.Mi, neu.Id)).Kopf;
        await new AufgabeAendern(welt.Verbindung, welt.Welt.Lese.Welt.Uhr, new LeererEreignisverteiler()).AusfuehrenAsync(welt.Mi, new Aufgabenkennung(welt.T1),
            new Aenderungsanfrage(null, 2, "Login absichern", null, null, null));
        var umbenannt = Aufgabenlesewelt.Gelesen(await welt.Welt.LiesAsync(welt.Mi, neu.Id)).Kopf;

        Assert.That(gelesen.Quelle, Is.EqualTo(new Aufgabenquelle(new Aufgabenkennung(welt.T1), new Aufgabennummer(Nummernkreisart.Eigen, "entwicklung", 1), "Login reparieren")));
        Assert.That(umbenannt.Quelle, Is.EqualTo(new Aufgabenquelle(new Aufgabenkennung(welt.T1), new Aufgabennummer(Nummernkreisart.Eigen, "entwicklung", 1), "Login absichern")), "der jetzige Titel, aus dem Primärschlüssel aufgelöst");
        Assert.That(Aufgabenlesewelt.Gelesen(await welt.Welt.LiesAsync(welt.Mi, welt.T1)).Kopf.Quelle, Is.Null, "eine nie ausgegliederte Aufgabe hat keine Quelle");
    }

    [Test]
    public async Task R1_Wenn_der_Leser_kein_Board_der_Quelle_sieht_dann_fehlt_der_Rueckverweis_der_Superadmin_sieht_ihn_immer()
    {
        await using var welt = await Ausgliederungswelt.AnlegenAsync();
        var (_, b, _) = await welt.GibT1KlasseLabelsUndMarkenAsync();
        var neu = Ausgliederungswelt.Ausgegliedert(await welt.AusgliedernAsync(welt.Sa, welt.T1, b, "betrieb", 1));
        await welt.Welt.Lese.Welt.EntziehAsync(welt.Entwicklung, welt.Jb);
        await welt.Welt.Lese.Welt.GewaehreAsync(welt.Betrieb, welt.Jb, 1);
        await Datenbank.FuehreAusAsync(welt.Verbindung, $"DELETE FROM dbo.Platz WHERE AufgabeId = '{welt.T1}' AND BoardId = {welt.Betrieb.Id};");

        var lesendeOhneQuelle = Aufgabenlesewelt.Gelesen(await welt.Welt.LiesAsync(welt.Jb, neu.Id)).Kopf;
        var mit = Aufgabenlesewelt.Gelesen(await welt.Welt.LiesAsync(welt.Mi, neu.Id)).Kopf;
        await Datenbank.FuehreAusAsync(welt.Verbindung, $"DELETE FROM dbo.Platz WHERE AufgabeId = '{welt.T1}';");
        var superadmin = Aufgabenlesewelt.Gelesen(await welt.Welt.LiesAsync(welt.Sa, neu.Id)).Kopf;

        Assert.That(Aufgabenlesewelt.Boards(Aufgabenlesewelt.Gelesen(await welt.Welt.LiesAsync(welt.Jb, neu.Id))), Is.EqualTo(new[] { "betrieb|Betrieb|Zu erledigen" }), "Positivkontrolle: jb sieht die neue Aufgabe");
        Assert.That(lesendeOhneQuelle.Quelle, Is.Null, "kein Titel, keine Nummer, keine Kennung der Quelle");
        Assert.That(mit.Quelle, Is.Not.Null, "Positivkontrolle: mi sieht Entwicklung und damit die Quelle");
        Assert.That(superadmin.Quelle, Is.Not.Null.And.Property(nameof(Aufgabenquelle.Titel)).EqualTo("Login reparieren"), "der Superadmin immer, auch ohne jeden Platz der Quelle");
    }

    [Test]
    public async Task R1_Wenn_die_Quelle_nur_noch_auf_einem_geloeschten_Board_liegt_dann_sieht_sie_ausser_dem_Superadmin_niemand()
    {
        await using var welt = await Ausgliederungswelt.AnlegenAsync();
        var (_, b, _) = await welt.GibT1KlasseLabelsUndMarkenAsync();
        var neu = Ausgliederungswelt.Ausgegliedert(await welt.AusgliedernAsync(welt.Mi, welt.T1, b, "entwicklung", 1));
        await Datenbank.FuehreAusAsync(welt.Verbindung, $"DELETE FROM dbo.Platz WHERE AufgabeId = '{welt.T1}' AND BoardId <> {welt.Archiv.Id};");

        Assert.That(Aufgabenlesewelt.Gelesen(await welt.Welt.LiesAsync(welt.Mi, neu.Id)).Kopf.Quelle, Is.Null, "ein gelöschtes Board zählt nicht");
        Assert.That(Aufgabenlesewelt.Gelesen(await welt.Welt.LiesAsync(welt.Sa, neu.Id)).Kopf.Quelle, Is.Not.Null);
    }

    [Test]
    public async Task R5_Wenn_die_Aufgabe_ausgegliedert_ist_oder_nicht_dann_sind_Abfragen_und_Zeilen_des_Lesens_gleich()
    {
        await using var welt = await Ausgliederungswelt.AnlegenAsync();
        var (_, b, _) = await welt.GibT1KlasseLabelsUndMarkenAsync();
        var neu = Ausgliederungswelt.Ausgegliedert(await welt.AusgliedernAsync(welt.Mi, welt.T1, b, "entwicklung", 1));

        var ausgegliedert = Aufgabenlesewelt.Mass(await welt.Welt.LiesAsync(welt.Mi, neu.Id));
        var gewoehnlich = Aufgabenlesewelt.Mass(await welt.Welt.LiesAsync(welt.Mi, welt.T2));
        var unsichtbar = Aufgabenlesewelt.Mass(await welt.Welt.LiesAsync(welt.Mi, welt.T3));

        Assert.That(ausgegliedert.Abfragen, Is.EqualTo(gewoehnlich.Abfragen + 1), "der Rückverweis kostet höchstens eine Abfrage: die Sicht auf die Quelle, über deren Plätze");
        Assert.That(gewoehnlich.Abfragen, Is.EqualTo(Aufgabenlesewelt.Mass(await welt.Welt.LiesAsync(welt.Mi, welt.T1)).Abfragen), "Boards, Labels, Teilaufgaben, Zuständige ändern die Zahl nicht");
        Assert.That(unsichtbar.Abfragen, Is.LessThan(gewoehnlich.Abfragen), "Positivkontrolle: die Zählung unterscheidet");
    }
}
