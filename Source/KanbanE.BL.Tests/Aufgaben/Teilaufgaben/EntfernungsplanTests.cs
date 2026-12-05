using System.Text.Json;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Aufgaben.Teilaufgaben;

namespace KanbanE.BL.Tests.Aufgaben.Teilaufgaben;

// B0870 (R00089 K3, K4; Angriffsmatrix I0198 B3, H2, H3): die Reihenfolge der Aufgabe, nicht der Anfrage; `nach` ist der nächste Vorgänger,
// der nicht mit entfernt wird; alle Kennungen vor jedem Stand; kein Ereigniswert trägt eine Position.
[TestFixture]
public sealed class EntfernungsplanTests
{
    private static readonly Guid A = Guid.Parse("a0000000-0000-4000-8000-00000000000a");
    private static readonly Guid B = Guid.Parse("b0000000-0000-4000-8000-00000000000b");
    private static readonly Guid C = Guid.Parse("c0000000-0000-4000-8000-00000000000c");
    private static readonly Guid D = Guid.Parse("d0000000-0000-4000-8000-00000000000d");

    private static readonly IReadOnlyList<Teilaufgabenzeile> Zeilen =
    [
        Zeile(1, A, "A", false, 1), Zeile(2, B, "B", true, 2), Zeile(3, C, "C", true, 2), Zeile(4, D, "D", false, 1)
    ];

    [Test]
    public void Wenn_C_und_B_in_dieser_Reihenfolge_genannt_sind_dann_steht_B_vor_C_und_beide_haben_A_als_nach()
    {
        var plan = Entfernungsplan.Plane(Zeilen, [Wunsch(C, 2), Wunsch(B, 2)]);

        Assert.That(plan.Abweisung, Is.Null);
        Assert.That(plan.Entfernungen.Select(entfernung => (entfernung.Zeile.Eintrag.Id, entfernung.Nach)), Is.EqualTo(new[] { (B, (Guid?)A), (C, (Guid?)A) }));
    }

    [Test]
    public void Wenn_die_erste_Zeile_entfernt_wird_dann_ist_nach_leer()
    {
        var plan = Entfernungsplan.Plane(Zeilen, [Wunsch(A, null)]);

        Assert.That(plan.Entfernungen.Select(entfernung => entfernung.Nach), Is.EqualTo(new Guid?[] { null }));
    }

    [Test]
    public void Wenn_alle_vier_entfernt_werden_dann_ist_nach_je_leer_weil_kein_Vorgaenger_bleibt()
    {
        var plan = Entfernungsplan.Plane(Zeilen, [Wunsch(D, null), Wunsch(C, null), Wunsch(B, null), Wunsch(A, null)]);

        Assert.That(plan.Entfernungen.Select(entfernung => entfernung.Zeile.Eintrag.Id), Is.EqualTo(new[] { A, B, C, D }));
        Assert.That(plan.Entfernungen.Select(entfernung => entfernung.Nach), Is.All.Null);
    }

    [Test]
    public void Wenn_D_entfernt_wird_dann_ist_nach_der_unmittelbare_Vorgaenger_der_bleibt()
    {
        var plan = Entfernungsplan.Plane(Zeilen, [Wunsch(D, null)]);

        Assert.That(plan.Entfernungen.Single().Nach, Is.EqualTo(C));
    }

    [Test]
    public void Wenn_eine_fremde_Kennung_und_ein_veralteter_Stand_zusammenkommen_dann_gewinnt_die_Kennung_in_jeder_Reihenfolge_der_Liste()
    {
        var fremd = Guid.Parse("e0000000-0000-4000-8000-00000000000e");

        var veraltetZuerst = Entfernungsplan.Plane(Zeilen, [Wunsch(B, 1), Wunsch(fremd, 1)]);
        var fremdZuerst = Entfernungsplan.Plane(Zeilen, [Wunsch(fremd, 1), Wunsch(B, 1)]);

        Assert.That(veraltetZuerst.Abweisung, Is.EqualTo(Teilaufgabenausgang.TeilaufgabeNichtGefunden));
        Assert.That(fremdZuerst.Abweisung, Is.EqualTo(Teilaufgabenausgang.TeilaufgabeNichtGefunden));
        Assert.That(veraltetZuerst.Entfernungen, Is.Empty);
    }

    [Test]
    public void Wenn_nur_ein_Stand_veraltet_ist_dann_wird_alles_als_veraltet_abgewiesen()
    {
        var plan = Entfernungsplan.Plane(Zeilen, [Wunsch(B, 2), Wunsch(C, 1)]);

        Assert.That(plan.Abweisung, Is.EqualTo(Teilaufgabenausgang.Veraltet));
        Assert.That(plan.Entfernungen, Is.Empty);
    }

    [Test]
    public void Wenn_kein_Stand_genannt_ist_dann_wird_er_nicht_geprueft()
    {
        var plan = Entfernungsplan.Plane(Zeilen, [Wunsch(B, null), Wunsch(C, 2)]);

        Assert.That(plan.Abweisung, Is.Null);
        Assert.That(plan.Entfernungen, Has.Count.EqualTo(2));
    }

    [Test]
    public void Wenn_der_Plan_Ereignisse_bildet_dann_tragen_sie_nur_Kennung_Text_Haken_Stand_und_nach_und_nie_eine_Position()
    {
        var plan = Entfernungsplan.Plane(Zeilen, [Wunsch(B, 2)]);

        var ereignis = plan.Entfernungen.Single().Ereignis;

        Assert.That(ereignis.Art, Is.EqualTo("teilaufgabe.entfernt"));
        Assert.That(ereignis.NeuerWert, Is.Null);
        var json = JsonSerializer.Serialize(ereignis.AlterWert);
        Assert.That(json, Is.EqualTo($$"""{"teilaufgabeId":"{{B}}","text":"B","erledigt":true,"version":2,"nach":"{{A}}"}"""));
        Assert.That(json, Does.Not.Contain("position").IgnoreCase.And.Not.Contain("index").And.Not.Contain("kuerzel"));
    }

    private static Teilaufgabenzeile Zeile(int position, Guid id, string text, bool erledigt, int version) =>
        new(Guid.Empty, position, new Teilaufgabeneintrag(id, text, erledigt, version));

    private static Entfernungswunsch Wunsch(Guid id, int? version) => new(new Teilaufgabenkennung(id), version);
}
