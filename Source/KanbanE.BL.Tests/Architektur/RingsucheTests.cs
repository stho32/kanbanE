namespace KanbanE.BL.Tests.Architektur;

// R00074 K2/K3: R6 findet Ringe beliebiger Länge am Testbaum und nennt ihre Mitglieder sortiert (ADR-0054).
[TestFixture]
public sealed class RingsucheTests
{
    [Test]
    public void P3_Wenn_drei_Komponenten_im_Kreis_verweisen_dann_nennt_R6_den_Ring_aus_allen_dreien()
    {
        using var baum = Testbaum.Anlegen();
        baum.Schreibe("T/A/AWert.cs", "namespace T.A; public sealed record AWert(BWert B);");
        baum.Schreibe("T/B/BWert.cs", "namespace T.B; public sealed record BWert(CWert C);");
        baum.Schreibe("T/C/CWert.cs", "namespace T.C; public sealed record CWert(AWert A);");

        var ringe = Ringsuche.Ringe(baum.Quelle.Komponentenverweise(Testbaum.Projekt, "T"));

        Assert.That(ringe, Is.EqualTo(new[] { "A, B, C" }));
    }

    [Test]
    public void P3_Wenn_der_Kreis_an_einer_Stelle_offen_ist_dann_findet_R6_keinen_Ring()
    {
        using var baum = Testbaum.Anlegen();
        baum.Schreibe("T/A/AWert.cs", "namespace T.A; public sealed record AWert(BWert B);");
        baum.Schreibe("T/B/BWert.cs", "namespace T.B; public sealed record BWert(CWert C);");
        baum.Schreibe("T/C/CWert.cs", "namespace T.C; public sealed record CWert(int Zahl);");

        var verweise = baum.Quelle.Komponentenverweise(Testbaum.Projekt, "T");
        var ringe = Ringsuche.Ringe(verweise);

        Assert.That(verweise["A"], Is.EquivalentTo(new[] { "B" }), "Positivkontrolle: die Kette A -> B -> C steht");
        Assert.That(verweise["B"], Is.EquivalentTo(new[] { "C" }));
        Assert.That(ringe, Is.Empty);
    }

    [Test]
    public void Wenn_zwei_getrennte_Ringe_bestehen_dann_nennt_R6_beide_sortiert()
    {
        using var baum = Testbaum.Anlegen();
        baum.Schreibe("T/Z/ZWert.cs", "namespace T.Z; public sealed record ZWert(YWert Y);");
        baum.Schreibe("T/Y/YWert.cs", "namespace T.Y; public sealed record YWert(ZWert Z);");
        baum.Schreibe("T/B/BWert.cs", "namespace T.B; public sealed record BWert(AWert A);");
        baum.Schreibe("T/A/AWert.cs", "namespace T.A; public sealed record AWert(BWert B, ZWert Z);");

        var ringe = Ringsuche.Ringe(baum.Quelle.Komponentenverweise(Testbaum.Projekt, "T"));

        Assert.That(ringe, Is.EqualTo(new[] { "A, B", "Y, Z" }));
    }

    [Test]
    public void P2_Wenn_ein_geschachtelter_Fall_ueber_seinen_aeusseren_Typ_genannt_wird_dann_nennt_R6_den_Ring()
    {
        using var baum = Testbaum.Anlegen();
        baum.Schreibe("T/A/AErgebnis.cs", "namespace T.A; public abstract record AErgebnis { public sealed record Unbekannt : AErgebnis; }");
        baum.Schreibe("T/A/AFall.cs", "namespace T.A; public sealed class AFall { public BErgebnis Lies() => throw new NotSupportedException(); }");
        baum.Schreibe("T/B/BErgebnis.cs", "namespace T.B; public abstract record BErgebnis { public sealed record Unbekannt : BErgebnis; }");
        baum.Schreibe("T/B/BFall.cs", "namespace T.B; public sealed class BFall { public object Lies() => new AErgebnis.Unbekannt(); }");

        var ringe = Ringsuche.Ringe(baum.Quelle.Komponentenverweise(Testbaum.Projekt, "T"));

        Assert.That(ringe, Is.EqualTo(new[] { "A, B" }));
    }

    [TestCase("using static T.A.AErgebnis;")]
    [TestCase("using Ergebnis = T.A.AErgebnis;")]
    public void P2_Wenn_der_aeussere_Typ_nur_in_einer_using_Direktive_steht_dann_nennt_R6_den_Ring(string direktive)
    {
        using var baum = Testbaum.Anlegen();
        baum.Schreibe("T/A/AErgebnis.cs", "namespace T.A; public abstract record AErgebnis { public sealed record Unbekannt : AErgebnis; }");
        baum.Schreibe("T/A/AFall.cs", "namespace T.A; public sealed class AFall { public BErgebnis Lies() => throw new NotSupportedException(); }");
        baum.Schreibe("T/B/BErgebnis.cs", "namespace T.B; public abstract record BErgebnis { public sealed record Unbekannt : BErgebnis; }");
        baum.Schreibe("T/B/BFall.cs", $"{direktive}\nnamespace T.B; public sealed class BFall {{ public object Lies() => new Unbekannt(); }}");

        var ringe = Ringsuche.Ringe(baum.Quelle.Komponentenverweise(Testbaum.Projekt, "T"));

        Assert.That(ringe, Is.EqualTo(new[] { "A, B" }));
    }
}
