using KanbanE.BL.Anwendungsregister.Remotes;

namespace KanbanE.BL.Tests.Anwendungsregister;

// B0653 (R00056 K3, K4; Angriffsmatrix I0202 G1–G10, P1–P5): die Grammatik der Basis und des Pfads, die Regeln der Zuordnungsliste und die
// Zusammensetzung der Klon-Adresse. Jede Zeile ist ein Fall der Matrix; Zugangsdaten und Form sind zwei Codes, nie gemischt.
[TestFixture]
public sealed class RemotewerteTests
{
    private const string Zugangsdaten = "remote.basis-zugangsdaten";
    private const string Ungueltig = "remote.basis-ungueltig";

    [TestCase("ssh://gitnas/srv/git/")]
    [TestCase("git@github.com:organisation/")]
    [TestCase("git@github.com:")]
    [TestCase("https://github.com/organisation/")]
    [TestCase("ssh://git@gitnas:2222/srv/git/")]
    [TestCase("ssh://[fe80::1]/git/")]
    [TestCase("ssh://[::1]/git/")]
    [TestCase("ssh://127.0.0.1:2222/git/")]
    [TestCase("ssh://gitnas/~stefan/")]
    [TestCase("https://example.com:65535/a/b/")]
    [TestCase("ssh://gitnas/")]
    public void Wenn_die_Basis_eine_der_drei_Formen_hat_dann_ist_sie_gueltig(string basis) =>
        Assert.That(Remotebasis.Pruefe(basis), Is.Null);

    [Test]
    public void Wenn_die_Basis_genau_500_Zeichen_hat_dann_ist_sie_gueltig_und_mit_501_oder_16000_ungueltig()
    {
        Assert.That(BasisMitLaenge(500), Has.Length.EqualTo(500));
        Assert.That(Remotebasis.Pruefe(BasisMitLaenge(500)), Is.Null);
        Assert.That(Remotebasis.Pruefe(BasisMitLaenge(501)), Is.EqualTo(Ungueltig), "501 Zeichen");
        Assert.That(Remotebasis.Pruefe(BasisMitLaenge(504)), Is.EqualTo(Ungueltig), "504 Zeichen");
        Assert.That(Remotebasis.Pruefe(BasisMitLaenge(16000)), Is.EqualTo(Ungueltig), "16 000 Zeichen");
    }

    // Eine Basis der gültigen Form mit genau so vielen Zeichen: Segmente zu 99 Zeichen plus „/“, am Ende ein kürzeres.
    private static string BasisMitLaenge(int laenge)
    {
        const string anfang = "ssh://gitnas/";
        var rest = laenge - anfang.Length;
        var volle = Math.Max(0, (rest - 3) / 100);
        var letztes = rest - volle * 100;
        return anfang + string.Concat(Enumerable.Repeat(new string('a', 99) + "/", volle)) + new string('b', letztes - 1) + "/";
    }

    // G1: Zugangsdaten in jeder Schreibweise, auch mit großgeschriebenem Schema (der Mensch bekommt den richtigen Satz).
    [TestCase("https://user:pass@github.com/o/")]
    [TestCase("https://ghp_token@github.com/o/")]
    [TestCase("https://@github.com/o/")]
    [TestCase("https://github.com:@x/o/")]
    [TestCase("ssh://git:geheim@gitnas/srv/")]
    [TestCase("git:geheim@github.com:o/")]
    [TestCase("https://user%3Apass@github.com/o/")]
    [TestCase("https://user%40x@github.com/o/")]
    [TestCase("HTTPS://tok@github.com/o/")]
    [TestCase("Https://u:p@github.com/o/")]
    // E2: Benutzer mit bekanntem Token-Präfix, auch in Großschreibung
    [TestCase("ssh://ghp_abc@github.com/o/")]
    [TestCase("ghp_abc@github.com:o/")]
    [TestCase("GHP_ABC@github.com:o/")]
    [TestCase("glpat-abc@gitlab.com:o/")]
    [TestCase("github_pat_x@github.com:o/")]
    [TestCase("ssh://gho_a@h/o/")]
    [TestCase("ssh://ghu_a@h/o/")]
    [TestCase("ssh://ghs_a@h/o/")]
    [TestCase("ssh://ghr_a@h/o/")]
    public void Wenn_die_Basis_Zugangsdaten_enthaelt_dann_wird_sie_als_Zugangsdaten_abgewiesen(string basis) =>
        Assert.That(Remotebasis.Pruefe(basis), Is.EqualTo(Zugangsdaten));

    // G2: fremder Transport und Remote-Helfer; das Schema wird ohne Groß/Klein-Toleranz verglichen (SSH:// startet git-remote-SSH).
    [TestCase("http://gitnas/git/")]
    [TestCase("git://gitnas/git/")]
    [TestCase("file:///srv/git/")]
    [TestCase("file://gitnas/srv/")]
    [TestCase("ext::sh -c x")]
    [TestCase("ext::sh")]
    [TestCase("fd::3")]
    [TestCase("ssh::gitnas/")]
    [TestCase("transport::ssh://gitnas/")]
    [TestCase("git+ssh://gitnas/srv/")]
    [TestCase("ssh+git://gitnas/srv/")]
    [TestCase("SSH://gitnas/srv/")]
    [TestCase("Ssh://gitnas/srv/")]
    [TestCase("HTTPS://github.com/o/")]
    [TestCase("ftp://gitnas/")]
    [TestCase("rsync://gitnas/")]
    // G3: Option-Injektion
    [TestCase("ssh://-oProxyCommand=touch/")]
    [TestCase("ssh://git@-oProxyCommand=x/")]
    [TestCase("ssh://-gitnas/")]
    [TestCase("-oProxyCommand=x@gitnas:o/")]
    [TestCase("git@-oProxyCommand=x:")]
    [TestCase("git@gitnas:-u/")]
    [TestCase("git@gitnas:--upload-pack=x/")]
    [TestCase("ssh://gitnas/--upload-pack=touch/")]
    [TestCase("ssh://gitnas/srv/-/")]
    [TestCase("-u")]
    [TestCase("--upload-pack=x")]
    // G4: Zeilenende, Steuerzeichen, Leerraum
    [TestCase("ssh://gitnas/srv/git/\n")]
    [TestCase("ssh://gitnas/srv/git/\r\n")]
    [TestCase("ssh://gitnas/srv/git/\r")]
    [TestCase("ssh://git\0nas/srv/")]
    [TestCase("ssh://gitnas/sr\0v/")]
    [TestCase("ssh://gitnas/\tsrv/")]
    [TestCase(" ssh://gitnas/srv/")]
    [TestCase("ssh://gitnas/srv/ ")]
    [TestCase("ssh://gitnas/s rv/")]
    [TestCase("ssh://gitnas/s\u00A0rv/")]
    [TestCase("ssh://gitnas/s\u2028rv/")]
    [TestCase("ssh://gitnas/s\u200Brv/")]
    [TestCase("ssh://gitnas/s\u202Erv/")]
    // G5: Nicht-ASCII, Homoglyphen, fremde Ziffern
    [TestCase("ssh://gitnäs/")]
    [TestCase("ssh://ｇitnas/")]
    [TestCase("ssh://gіtnas/")]
    [TestCase("ssh://gitnas:２２/")]
    [TestCase("ssh://gitnas:٢٢/")]
    [TestCase("ssh://gitnas/\u212A/")]
    // G6: Pfad-Mehrdeutigkeit in der Basis
    [TestCase("ssh://gitnas/srv/../etc/")]
    [TestCase("ssh://gitnas/srv/./")]
    [TestCase("ssh://gitnas//srv/")]
    [TestCase("ssh://gitnas/%2e%2e/")]
    [TestCase("ssh://gitnas/%2F/")]
    [TestCase("ssh://gitnas/srv\\x/")]
    [TestCase("ssh://gitnas/?x=1/")]
    [TestCase("ssh://gitnas/#a/")]
    [TestCase("ssh://gitnas/a'b/")]
    [TestCase("ssh://gitnas/a\"b/")]
    [TestCase("ssh://gitnas/$(id)/")]
    [TestCase("ssh://gitnas/`id`/")]
    [TestCase("ssh://gitnas/a;b/")]
    [TestCase("ssh://gitnas/a|b/")]
    [TestCase("ssh://gitnas/a&b/")]
    [TestCase("ssh://gitnas/a*b/")]
    [TestCase("ssh://gitnas/srv/git")]
    // G7: Host, Port, scp-Form
    [TestCase("ssh://gitnas:0/")]
    [TestCase("ssh://gitnas:65536/")]
    [TestCase("ssh://gitnas:99999/")]
    [TestCase("ssh://gitnas:/")]
    [TestCase("ssh://gitnas:00022/")]
    [TestCase("ssh://gitnas./")]
    [TestCase("gitnas:srv/")]
    [TestCase("c:/repos/")]
    [TestCase("/srv/git/")]
    [TestCase("git@github.com::")]
    [TestCase("git@github.com:/abs/")]
    [TestCase("git@github.com:o//")]
    [TestCase("git@[::1]:o/")]
    [TestCase("git@github.com:o")]
    // G8 und Rest: leer
    [TestCase("")]
    // G9: IPv6 nur als Adresse
    [TestCase("ssh://[..]/")]
    [TestCase("ssh://[:::::]/")]
    [TestCase("ssh://[1.2.3.4]/")]
    [TestCase("ssh://[fe80::1%25eth0]/")]
    [TestCase("ssh://[12345::1]/")]
    [TestCase("ssh://[1:2:3:4:5:6:7:8:9]/")]
    [TestCase("ssh://[1::2::3]/")]
    public void Wenn_die_Basis_keine_zulaessige_Form_hat_dann_wird_sie_als_ungueltig_abgewiesen(string basis) =>
        Assert.That(Remotebasis.Pruefe(basis), Is.EqualTo(Ungueltig));

    [Test]
    public void Wenn_ein_Hostlabel_64_Zeichen_hat_dann_ist_die_Basis_ungueltig_und_mit_63_gueltig()
    {
        Assert.That(Remotebasis.Pruefe($"ssh://{new string('a', 63)}.example/g/"), Is.Null);
        Assert.That(Remotebasis.Pruefe($"ssh://{new string('a', 64)}.example/g/"), Is.EqualTo(Ungueltig));
    }

    [TestCase("gh")]
    [TestCase("a1b2c3d4")]
    [TestCase("0")]
    public void Wenn_das_Remotekuerzel_aus_kleinen_ASCII_Buchstaben_und_Ziffern_besteht_dann_ist_es_gueltig(string kuerzel) =>
        Assert.That(Remotekuerzel.Pruefe(kuerzel), Is.Null);

    [TestCase("GH")]
    [TestCase("abcdefghi")]
    [TestCase("")]
    [TestCase("g h")]
    [TestCase("gh\n")]
    [TestCase("gh:x")]
    [TestCase("ä")]
    public void Wenn_das_Remotekuerzel_aus_der_Form_faellt_dann_wird_es_abgewiesen(string kuerzel) =>
        Assert.That(Remotekuerzel.Pruefe(kuerzel), Is.EqualTo("remote.kuerzel-ungueltig"));

    [Test]
    public void Wenn_der_Remotename_Randleerzeichen_hat_dann_wird_nur_getrimmt_und_bei_61_Codepunkten_abgewiesen()
    {
        var name = new string('a', 59) + "😀";
        Assert.That(Remotename.GueltigerWert($"  {name}  "), Is.EqualTo(name));
        Assert.That(Remotename.GueltigerWert("  GitNAS "), Is.EqualTo("GitNAS"));
        Assert.That(Remotename.GueltigerWert(new string('a', 60) + "😀"), Is.Null);
        Assert.That(Remotename.GueltigerWert(" "), Is.Null);
        Assert.That(Remotename.GueltigerWert("a\nb"), Is.Null);
        Assert.That(Remotename.GueltigerWert("Git\u2066NAS"), Is.Null);
    }

    // ADR-0050 „Erprobt“: 17 Pfad-Fälle.
    [TestCase("kanbanD.git")]
    [TestCase("organisation/kanbanD.git")]
    [TestCase("~stefan/repo.git")]
    [TestCase("a/b/c")]
    [TestCase("x")]
    public void Wenn_der_Pfad_aus_Segmenten_besteht_dann_ist_er_gueltig(string pfad) =>
        Assert.That(Remotepfad.Pruefe(pfad), Is.Null);

    // P1–P3: Option, Traversal, absolut, Steuerzeichen, Zeilenende, Nicht-ASCII, Trenner, Shell
    [TestCase("../etc/passwd")]
    [TestCase("..")]
    [TestCase("a/../b")]
    [TestCase("a/./b")]
    [TestCase(".hidden")]
    [TestCase("/x")]
    [TestCase("a//b")]
    [TestCase("a/b/")]
    [TestCase("-u")]
    [TestCase("--upload-pack=x")]
    [TestCase("-oProxyCommand=x")]
    [TestCase("a/-x")]
    [TestCase("~root/.ssh")]
    [TestCase("kanbanD.git\n")]
    [TestCase("x.git\r")]
    [TestCase("a\0b")]
    [TestCase("a\tb")]
    [TestCase("a b")]
    [TestCase("känban")]
    [TestCase("ａ")]
    [TestCase("a\u202Eb")]
    [TestCase("a:b")]
    [TestCase("a?b")]
    [TestCase("a#b")]
    [TestCase("a\\b")]
    [TestCase("%2e%2e/x")]
    [TestCase("$(id)")]
    [TestCase("a;b")]
    [TestCase("`id`")]
    [TestCase("a'b")]
    [TestCase("")]
    public void Wenn_der_Pfad_nicht_aus_zulaessigen_Segmenten_besteht_dann_wird_er_abgewiesen(string pfad) =>
        Assert.That(Remotepfad.Pruefe(pfad), Is.EqualTo("anwendung.pfad-ungueltig"));

    [Test]
    public void Wenn_der_Pfad_genau_200_Zeichen_hat_dann_ist_er_gueltig_und_mit_201_abgewiesen()
    {
        var gueltig = new string('a', 99) + "/" + new string('b', 100);
        Assert.That(gueltig, Has.Length.EqualTo(200));
        Assert.That(Remotepfad.Pruefe(gueltig), Is.Null);
        Assert.That(Remotepfad.Pruefe(gueltig + "c"), Is.EqualTo("anwendung.pfad-ungueltig"));
        Assert.That(Remotepfad.Pruefe(new string('a', 16000)), Is.EqualTo("anwendung.pfad-ungueltig"));
    }

    [TestCase("ssh://gitnas/srv/git/", "kanbanD.git", "ssh://gitnas/srv/git/kanbanD.git")]
    [TestCase("git@github.com:organisation/", "kanbanD.git", "git@github.com:organisation/kanbanD.git")]
    [TestCase("git@github.com:", "o/r.git", "git@github.com:o/r.git")]
    [TestCase("ssh://git@gitnas:2222/srv/git/", "~stefan/repo.git", "ssh://git@gitnas:2222/srv/git/~stefan/repo.git")]
    public void Wenn_Basis_und_Pfad_zusammengesetzt_werden_dann_ist_die_Adresse_ihre_Verkettung_und_wieder_eine_gueltige_Basisform(
        string basis, string pfad, string erwartet)
    {
        var adresse = Klonadresse.Bilde(basis, pfad);
        Assert.That(adresse, Is.EqualTo(erwartet));
        Assert.That(Remotebasis.Pruefe(adresse + "/"), Is.Null, "dieselbe Grammatik liest die Adresse als Basis mit End-/");
    }

    [Test]
    public void Wenn_die_Liste_gueltig_ist_dann_gibt_es_keine_Abweisung_auch_leer()
    {
        Assert.That(Zuordnungsliste.Pruefe([]), Is.Null);
        Assert.That(Zuordnungsliste.Pruefe([new("gitnas", "kanbanD.git", true), new("github", "kanbanD.git", false)]), Is.Null);
    }

    [Test]
    public void Wenn_die_Liste_die_Regeln_verletzt_dann_nennt_die_Abweisung_den_Grund()
    {
        Assert.That(Zuordnungsliste.Pruefe([new("gitnas", "a.git", true), new("github", "a.git", true)]), Is.EqualTo("anwendung.klonquelle-ungueltig"), "zwei");
        Assert.That(Zuordnungsliste.Pruefe([new("gitnas", "a.git", false)]), Is.EqualTo("anwendung.klonquelle-ungueltig"), "keine");
        Assert.That(Zuordnungsliste.Pruefe([new("gitnas", "../x", true)]), Is.EqualTo("anwendung.pfad-ungueltig"));
        Assert.That(Zuordnungsliste.Pruefe([new("gitnas", "a.git", true), new("gitnas", "b.git", false)]), Is.EqualTo("anwendung.remote-doppelt"));
        Assert.That(Zuordnungsliste.Pruefe([new("GITNAS", "a.git", true)]), Is.EqualTo("anwendung.remote-unbekannt"), "Form eines Kürzels");
        Assert.That(Zuordnungsliste.Pruefe([new("gitnas ", "a.git", true)]), Is.EqualTo("anwendung.remote-unbekannt"));
        Assert.That(Zuordnungsliste.Pruefe([new("", "a.git", true)]), Is.EqualTo("anwendung.remote-unbekannt"));
        var einundzwanzig = Enumerable.Range(0, 21).Select(nummer => new Zuordnungseingabe($"r{nummer}", "a.git", nummer == 0)).ToArray();
        Assert.That(Zuordnungsliste.Pruefe(einundzwanzig), Is.EqualTo("anwendung.zuordnungen-zu-viele"));
        Assert.That(Zuordnungsliste.Pruefe(einundzwanzig[..20]), Is.Null, "20 sind erlaubt");
    }
}
