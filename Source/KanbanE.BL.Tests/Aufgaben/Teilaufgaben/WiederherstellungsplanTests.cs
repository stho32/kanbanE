using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Aufgaben.Teilaufgaben;

namespace KanbanE.BL.Tests.Aufgaben.Teilaufgaben;

// B0871 (R00089 K2, K3, K6; Angriffsmatrix I0198 W4, W9, W10, E7): die Stelle kommt aus `nach` und der Reihenfolge der Entfernungen; die
// Fehler haben eine feste Reihenfolge (404, 409, zu viele, Text), und eine Abweisung nimmt die ganze Liste.
[TestFixture]
public sealed class WiederherstellungsplanTests
{
    private static readonly Guid A = Kennung(10);
    private static readonly Guid B = Kennung(11);
    private static readonly Guid C = Kennung(12);
    private static readonly Guid D = Kennung(13);
    private static readonly Guid Z = Kennung(99);

    [Test]
    public void Wenn_B_und_C_hinter_A_entfernt_wurden_dann_wird_zuerst_C_eingefuegt_und_B_davor_so_dass_A_B_C_D_entsteht()
    {
        var plan = Plane([B, C], Bestand(A, D), Spuren(Spur(10, B, "B", true, 2, A), Spur(11, C, "C", true, 2, A)));

        Assert.That(plan.Abweisung, Is.Null);
        Assert.That(plan.Einfuegungen.Select(einfuegung => einfuegung.Spur.Id), Is.EqualTo(new[] { C, B }), "absteigend nach Nr");
        Assert.That(plan.Reihenfolge, Is.EqualTo(new[] { A, B, C, D }));
        Assert.That(plan.Ergebnis.Select(eintrag => (eintrag.Id, eintrag.Text, eintrag.Erledigt, eintrag.Version)),
            Is.EqualTo(new[] { (B, "B", true, 3), (C, "C", true, 3) }), "Stand alt + 1, Haken wie zuvor, in der Reihenfolge der Aufgabe");
    }

    [Test]
    public void Wenn_nur_C_wiederhergestellt_wird_dann_steht_C_hinter_A_und_nicht_am_Ende()
    {
        var plan = Plane([C], Bestand(A, D), Spuren(Spur(10, B, "B", true, 2, A), Spur(11, C, "C", true, 2, A)));

        Assert.That(plan.Reihenfolge, Is.EqualTo(new[] { A, C, D }));
    }

    [Test]
    public void Wenn_der_Vorgaenger_nicht_mehr_da_ist_dann_steht_die_Teilaufgabe_am_Ende()
    {
        var plan = Plane([B], Bestand(C, D), Spuren(Spur(10, B, "B", false, 1, A)));

        Assert.That(plan.Reihenfolge, Is.EqualTo(new[] { C, D, B }));
    }

    [Test]
    public void B1_Wenn_B_und_C_hinter_A_und_danach_A_entfernt_wurden_dann_ergibt_jede_Anfragereihenfolge_D_B_C()
    {
        var spuren = Spuren(Spur(10, B, "B", false, 1, A), Spur(11, C, "C", false, 1, A), Spur(12, A, "A", false, 1, null));

        var bc = Plane([B, C], Bestand(D), spuren);
        var cb = Plane([C, B], Bestand(D), spuren);

        Assert.That(bc.Reihenfolge, Is.EqualTo(new[] { D, B, C }));
        Assert.That(cb.Reihenfolge, Is.EqualTo(new[] { D, B, C }));
        Assert.That(bc.Ergebnis.Select(eintrag => eintrag.Id), Is.EqualTo(new[] { B, C }));
    }

    [Test]
    public void B1_Wenn_drei_hinter_demselben_entfernten_Vorgaenger_standen_dann_kommen_sie_in_der_alten_Reihenfolge_vor_den_Rest()
    {
        var spuren = Spuren(Spur(10, B, "B", false, 1, A), Spur(11, C, "C", false, 1, A), Spur(12, D, "D", false, 1, A), Spur(13, A, "A", false, 1, null));

        var plan = Plane([D, B, C], Bestand(Z), spuren);

        Assert.That(plan.Reihenfolge, Is.EqualTo(new[] { Z, B, C, D }));
    }

    [Test]
    public void B1_Wenn_C_hinter_B_und_B_hinter_dem_entfernten_A_stand_dann_folgt_C_auf_B_am_Ende()
    {
        var spuren = Spuren(Spur(10, C, "C", false, 1, B), Spur(11, B, "B", false, 1, A), Spur(12, A, "A", false, 1, null));

        var plan = Plane([C, B], Bestand(D), spuren);

        Assert.That(plan.Reihenfolge, Is.EqualTo(new[] { D, B, C }));
    }

    [Test]
    public void Wenn_nach_leer_ist_dann_steht_die_Teilaufgabe_am_Anfang()
    {
        var plan = Plane([A], Bestand(B, C), Spuren(Spur(10, A, "A", false, 1, null)));

        Assert.That(plan.Reihenfolge, Is.EqualTo(new[] { A, B, C }));
    }

    [Test]
    public void Wenn_zwei_nacheinander_entfernt_wurden_dann_ergibt_das_Wiederherstellen_beider_die_alte_Reihenfolge_und_das_von_C_allein_das_Ende()
    {
        var spuren = Spuren(Spur(10, C, "C", false, 1, B), Spur(11, B, "B", false, 1, A));

        var beide = Plane([B, C], Bestand(A), spuren);
        var nurC = Plane([C], Bestand(A), spuren);

        Assert.That(beide.Reihenfolge, Is.EqualTo(new[] { A, B, C }));
        Assert.That(nurC.Reihenfolge, Is.EqualTo(new[] { A, C }));
    }

    [Test]
    public void Wenn_alle_hundert_mit_nach_leer_entfernt_wurden_dann_kehrt_die_alte_Reihenfolge_zurueck()
    {
        var ids = Enumerable.Range(1000, 100).Select(Kennung).ToArray();
        var spuren = Spuren(ids.Select((id, index) => Spur(index + 1, id, "T" + index, false, 1, null)).ToArray());

        var plan = Plane(ids.Reverse().ToArray(), Bestand(), spuren);

        Assert.That(plan.Abweisung, Is.Null);
        Assert.That(plan.Reihenfolge, Is.EqualTo(ids));
    }

    [Test]
    public void Wenn_die_Kennung_schon_an_der_Aufgabe_steht_dann_bleibt_sie_unveraendert_und_steht_in_der_Antwort()
    {
        var plan = Plane([B], Bestand(A, B), Spuren(Spur(10, B, "alt", true, 7, A)));

        Assert.That(plan.Einfuegungen, Is.Empty);
        Assert.That(plan.Ergebnis.Single(), Is.EqualTo(new Teilaufgabeneintrag(B, "B", false, 1)), "der Bestand gilt, nicht die Entfernung");
    }

    [Test]
    public void Wenn_Bestand_und_Neue_ueber_hundert_liegen_dann_ist_es_zu_viele()
    {
        var bestand = Enumerable.Range(2000, 99).Select(Kennung).ToArray();

        var plan = Plane([B, C], Bestand(bestand), Spuren(Spur(10, B, "B", false, 1, null), Spur(11, C, "C", false, 1, null)));
        var genau = Plane([B], Bestand(bestand), Spuren(Spur(10, B, "B", false, 1, null)));

        Assert.That(plan.Abweisung, Is.EqualTo(Teilaufgabenausgang.ZuViele));
        Assert.That(plan.Einfuegungen, Is.Empty);
        Assert.That(genau.Abweisung, Is.Null, "99 + 1 = 100 ist erlaubt");
    }

    [Test]
    public void Wenn_der_Text_der_Entfernung_die_heutige_Regel_verletzt_dann_ist_der_Text_ungueltig()
    {
        var plan = Plane([B], Bestand(A), Spuren(Spur(10, B, "zwei\nZeilen", false, 1, A)));

        Assert.That(plan.Abweisung, Is.EqualTo(Teilaufgabenausgang.TextUngueltig));
    }

    [Test]
    public void Wenn_eine_Kennung_keine_Entfernung_hat_dann_ist_sie_nicht_gefunden_auch_wenn_sie_anderswo_steht()
    {
        var plan = Plane([B, Z], Bestand(A), Spuren(Spur(10, B, "B", false, 1, A)), anderswo: [Z]);

        Assert.That(plan.Abweisung, Is.EqualTo(Teilaufgabenausgang.TeilaufgabeNichtGefunden), "kein Orakel über fremde Aufgaben");
    }

    [Test]
    public void Wenn_mehrere_Hindernisse_zusammenkommen_dann_gilt_404_vor_409_vor_zu_viele_vor_Text()
    {
        var bestand = Enumerable.Range(2000, 100).Select(Kennung).ToArray();
        var spuren = Spuren(Spur(10, B, "B", false, 1, A), Spur(11, C, "zwei\nZeilen", false, 1, A));

        var kennungVergeben = Plane([B, C], Bestand(bestand), spuren, anderswo: [B]);
        var zuViele = Plane([B, C], Bestand(bestand), spuren);
        var text = Plane([C], Bestand(A), spuren);
        var nichtGefunden = Plane([B, Z], Bestand(bestand), spuren, anderswo: [B]);

        Assert.That(kennungVergeben.Abweisung, Is.EqualTo(Teilaufgabenausgang.KennungVergeben));
        Assert.That(zuViele.Abweisung, Is.EqualTo(Teilaufgabenausgang.ZuViele), "100 + 2 vor dem Text von C");
        Assert.That(text.Abweisung, Is.EqualTo(Teilaufgabenausgang.TextUngueltig));
        Assert.That(nichtGefunden.Abweisung, Is.EqualTo(Teilaufgabenausgang.TeilaufgabeNichtGefunden));
    }

    [Test]
    public void Wenn_der_Plan_Ereignisse_bildet_dann_tragen_sie_den_neuen_Stand_und_dasselbe_nach_ohne_Position()
    {
        var plan = Plane([B], Bestand(A), Spuren(Spur(10, B, "B", true, 4, A)));

        var ereignis = plan.Einfuegungen.Single().Ereignis;

        Assert.That(ereignis.Art, Is.EqualTo("teilaufgabe.wiederhergestellt"));
        Assert.That(ereignis.AlterWert, Is.Null);
        Assert.That(System.Text.Json.JsonSerializer.Serialize(ereignis.NeuerWert),
            Is.EqualTo($$"""{"teilaufgabeId":"{{B}}","text":"B","erledigt":true,"version":5,"nach":"{{A}}"}"""));
    }

    private static Wiederherstellungsplan Plane(Guid[] kennungen, Teilaufgabenzeile[] bestand, Dictionary<Guid, Entfernungsspur> spuren, Guid[]? anderswo = null) =>
        Wiederherstellungsplan.Plane(kennungen, bestand, spuren, (anderswo ?? []).ToHashSet());

    private static Teilaufgabenzeile[] Bestand(params Guid[] ids) =>
        ids.Select((id, index) => new Teilaufgabenzeile(Guid.Empty, index + 1, new Teilaufgabeneintrag(id, Text(id), false, 1))).ToArray();

    private static string Text(Guid id) => id == A ? "A" : id == B ? "B" : id == C ? "C" : id == D ? "D" : "T";

    private static Dictionary<Guid, Entfernungsspur> Spuren(params Entfernungsspur[] spuren) => spuren.ToDictionary(spur => spur.Id);

    private static Entfernungsspur Spur(long nr, Guid id, string text, bool erledigt, int version, Guid? nach) => new(nr, id, text, erledigt, version, nach);

    private static Guid Kennung(int nummer) => new($"00000000-0000-4000-8000-{nummer:D12}");
}
