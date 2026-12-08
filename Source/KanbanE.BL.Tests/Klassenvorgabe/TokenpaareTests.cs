using System.Text.RegularExpressions;

namespace KanbanE.BL.Tests.Klassenvorgabe;

// B0974 (R00099, F0039): Kontrast beider Themen aus den Farbwerten, ohne Browser.
public sealed class TokenpaareTests
{
    private static string Tokens => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "kd-tokens.css"));

    [Test]
    public void Jedes_Textpaar_haelt_45_und_jedes_Zeichenpaar_3_in_beiden_Themen()
    {
        var befunde = Tokenpaare.Pruefe(Tokens);

        Assert.That(befunde, Is.Empty, string.Join("; ", befunde.Select(b => $"{b.Thema}: {b.Vordergrund} auf {b.Grund} = {b.Wert:0.00} < {b.Soll}")));
    }

    [Test]
    public void Positivkontrolle_die_Paarliste_ist_nicht_leer_und_nennt_beide_Schwellen()
    {
        var paare = Tokenpaare.Paarliste();

        Assert.That(paare, Has.Count.GreaterThan(30));
        Assert.That(paare.Select(p => p.Soll).Distinct(), Is.EquivalentTo(new[] { 4.5, 3.0 }));
    }

    [Test]
    public void Muted_dunkel_auf_055_wird_mit_Thema_Paar_und_Wert_gemeldet()
    {
        var mutant = Tokens.Replace("--kd-muted:oklch(0.74 0.014 250)", "--kd-muted:oklch(0.55 0.014 250)");
        Assert.That(mutant, Is.Not.EqualTo(Tokens), "der Mutant muss die Datei ändern");

        var befunde = Tokenpaare.Pruefe(mutant).Where(b => b.Vordergrund == "muted").ToList();

        Assert.That(befunde.Select(b => (b.Thema, b.Grund)), Is.EquivalentTo(new[] { ("dunkel", "bg"), ("dunkel", "surface"), ("dunkel", "sunken") }));
        var nachGrund = befunde.ToDictionary(b => b.Grund, b => b.Wert);
        Assert.That(nachGrund["bg"], Is.EqualTo(3.74).Within(0.02));
        Assert.That(nachGrund["surface"], Is.EqualTo(3.30).Within(0.02));
        Assert.That(nachGrund["sunken"], Is.EqualTo(3.95).Within(0.02));
    }

    [Test]
    public void Ein_Zeichenpaar_unter_3_wird_gemeldet()
    {
        var mutant = Tokens.Replace("--kd-feld-rand:oklch(0.56 0.014 250)", "--kd-feld-rand:oklch(0.85 0.014 250)");

        var befunde = Tokenpaare.Pruefe(mutant);

        Assert.That(befunde.Where(b => b.Vordergrund == "feld-rand" && b.Thema == "hell"), Is.Not.Empty);
    }

    [Test]
    public void Die_beiden_dunklen_Bloecke_tragen_dieselben_Deklarationen()
    {
        Assert.That(Tokenpaare.DriftZwischenDenDunklenBloecken(Tokens), Is.Empty);
    }

    [Test]
    public void Drift_ein_Wert_nur_im_Attributblock_wird_mit_Namen_gemeldet()
    {
        var mutant = Regex.Replace(Tokens, @"(:root\[data-theme=""dark""\][^{]*\{[^}]*?--kd-muted:)oklch\(0\.74 0\.014 250\)", "$1oklch(0.75 0.014 250)");
        Assert.That(mutant, Is.Not.EqualTo(Tokens), "der Mutant muss die Datei ändern");

        Assert.That(Tokenpaare.DriftZwischenDenDunklenBloecken(mutant), Is.EqualTo(new[] { "muted" }));
    }

    [Test]
    public void Drift_ein_Token_nur_in_einem_Block_wird_gemeldet()
    {
        var mutant = new Regex(Regex.Escape("--kd-wl-2:oklch(0.671 0.175 41);")).Replace(Tokens, "", 1);
        Assert.That(mutant, Is.Not.EqualTo(Tokens), "der Mutant muss die Datei ändern");

        Assert.That(Tokenpaare.DriftZwischenDenDunklenBloecken(mutant), Is.EqualTo(new[] { "wl-2" }));
    }

    [Test]
    public void Keine_Regel_faerbt_Text_mit_faint()
    {
        var wwwroot = Path.Combine(AppContext.BaseDirectory, "wwwroot-css");
        var dateien = Directory.GetFiles(wwwroot, "*.css");

        Assert.That(dateien, Is.Not.Empty);
        Assert.That(dateien.Sum(datei => Tokenpaare.ZaehleTextfarbeFaint(File.ReadAllText(datei))), Is.EqualTo(0));
        Assert.That(Tokenpaare.ZaehleTextfarbeFaint(".x{color:var(--kd-faint)}"), Is.EqualTo(1), "Positivkontrolle");
        Assert.That(Tokenpaare.ZaehleTextfarbeFaint(".x{border-color:var(--kd-faint)}"), Is.EqualTo(0));
    }
}
