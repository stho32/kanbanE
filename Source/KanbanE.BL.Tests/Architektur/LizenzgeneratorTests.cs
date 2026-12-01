using KanbanE.Tools.Lizenzen;

namespace KanbanE.BL.Tests.Lizenzen;

[TestFixture]
public class LizenzgeneratorTests
{
    [Test]
    public void Wenn_die_Programmbeschreibung_Projekte_und_mehrere_Ziele_hat_dann_zaehlen_nur_eindeutige_NuGet_Pakete()
    {
        const string beschreibung = """
            {"libraries":{"Serilog/4.4.0":{"type":"package"},"Azure.Core/1.38.0":{"type":"package"},"KanbanE.BL/1.0":{"type":"project"}},
             "targets":{"net10.0":{"Serilog/4.4.0":{}},"net10.0/linux-x64":{"Serilog/4.4.0":{}}}}
            """;

        var pakete = Paketliste.Lies(beschreibung);

        Assert.That(pakete, Is.EqualTo(new[] { new NuGetPaket("Azure.Core", "1.38.0"), new NuGetPaket("Serilog", "4.4.0") }));
    }

    [Test]
    public void Wenn_ein_Lizenzausdruck_unbekannt_ist_dann_nennt_der_Abbruch_Paket_und_Ausdruck()
    {
        var paket = new NuGetPaket("Beispiel", "2.0.0");

        var fehler = Assert.Throws<InvalidDataException>(() => Lizenztext.Standarddatei(paket, "BSD-3-Clause"));

        Assert.That(fehler!.Message, Does.Contain("Beispiel 2.0.0").And.Contain("BSD-3-Clause"));
    }

    [TestCase("MIT", "MIT.txt")]
    [TestCase("Apache-2.0", "Apache-2.0.txt")]
    public void Wenn_der_Lizenzausdruck_bekannt_ist_dann_bezeichnet_er_seinen_Volltext(string ausdruck, string datei)
    {
        var paket = new NuGetPaket("Beispiel", "2.0.0");

        Assert.That(Lizenztext.Standarddatei(paket, ausdruck), Is.EqualTo(datei));
    }

    [Test]
    public void Wenn_Schriftschnitte_gefunden_werden_dann_zaehlt_jede_Familie_einmal()
    {
        string[] dateien = ["ibm-plex-sans-latin-400-normal.woff2", "ibm-plex-mono-latin-400-normal.woff2", "ibm-plex-sans-latin-600-normal.woff2"];

        var familien = Schriftfamilien.Lies(dateien);

        Assert.That(familien, Is.EqualTo(new[] { "IBM Plex Mono", "IBM Plex Sans" }));
    }

    [Test]
    public void Wenn_eine_Schrift_keiner_bekannten_Lizenz_zugeordnet_ist_dann_nennt_der_Abbruch_die_Datei()
    {
        const string datei = "andere-schrift-latin-400-normal.woff2";

        var fehler = Assert.Throws<InvalidDataException>(() => Schriftfamilien.Lies([datei]));

        Assert.That(fehler!.Message, Does.Contain(datei));
    }

    [Test]
    public void Wenn_zwei_Plattformen_denselben_Hinweis_brauchen_dann_wird_der_Volltext_einmal_ausgegeben()
    {
        var linux = new NuGetPaket("Microsoft.NETCore.App.Runtime.linux-x64", "10.0.0");
        var windows = new NuGetPaket("Microsoft.NETCore.App.Runtime.win-x64", "10.0.0");
        Laufzeitangaben[] laufzeit =
        [
            new(linux, [new($"{linux}/THIRD-PARTY-NOTICES.TXT", "Hinweis\r\nmit Umlaut ä\r\n")]),
            new(windows, [new($"{windows}/THIRD-PARTY-NOTICES.TXT", "Hinweis\nmit Umlaut ä\n")])
        ];
        var paket = new Paketangaben(new("Azure.Core", "1.38.0"), "Microsoft", new("MIT", "MIT-Volltext\n"), []);

        var hinweise = Lizenzsatz.Setze("Eigene Lizenz\n", "Copyright 2019 IBM Corp. All rights reserved.\nOFL-Volltext\n",
            ["IBM Plex Sans"], ["kd-tokens.css", "markdown.js"], [paket], laufzeit);

        Assert.That(hinweise, Does.Contain("IBM Plex Sans (IBM Corp.)")
            .And.Contain("Azure.Core 1.38.0\nLizenz: MIT\nUrheber: Microsoft")
            .And.Contain($"### {linux}").And.Contain($"### {windows}").And.Not.Contain("\r"));
        Assert.That(hinweise.Split("Hinweis\nmit Umlaut ä\n"), Has.Length.EqualTo(2));
    }

    [Test]
    public void Wenn_Dateien_aus_kanbanD_uebernommen_sind_dann_nennt_der_Hinweis_jede_von_ihnen()
    {
        var hinweise = Lizenzsatz.Setze("Eigene Lizenz\n", "Copyright 2019 IBM Corp. All rights reserved.\nOFL-Volltext\n",
            ["IBM Plex Sans"], ["kd-base.css", "kd-tokens.css", "markdown.js"], [], []);

        Assert.That(hinweise, Does.Contain("`kd-base.css`, `kd-tokens.css`, `markdown.js` und die Schriften der Oberfläche stammen aus kanbanD"));
    }

    [Test]
    public void Wenn_eine_gelistete_Uebernahme_in_wwwroot_fehlt_dann_nennt_der_Abbruch_die_Datei()
    {
        var web = new Dictionary<string, string> { ["kd-base.css"] = "/* kanbanD */" };

        var fehler = Assert.Throws<InvalidDataException>(() => Uebernahmen.Lies("kd-base.css\nmarkdown.js\n", web));

        Assert.That(fehler!.Message, Does.Contain("markdown.js"));
    }

    [Test]
    public void Wenn_eine_Webdatei_kanbanD_nennt_aber_nicht_gelistet_ist_dann_nennt_der_Abbruch_die_Datei()
    {
        var web = new Dictionary<string, string> { ["kd-base.css"] = "/* kanbanD */", ["neu.css"] = "/* kanbanD — Entwurf */" };

        var fehler = Assert.Throws<InvalidDataException>(() => Uebernahmen.Lies("kd-base.css\n", web));

        Assert.That(fehler!.Message, Does.Contain("neu.css"));
    }

    [Test]
    public void Wenn_Uebernahmen_gelistet_sind_dann_kommen_sie_sortiert_und_einmal()
    {
        var web = new Dictionary<string, string> { ["markdown.js"] = "// eigen", ["kd-base.css"] = "/* kanbanD */", ["seite.js"] = "// eigen" };

        var namen = Uebernahmen.Lies("markdown.js\nkd-base.css\nmarkdown.js\n", web);

        Assert.That(namen, Is.EqualTo(new[] { "kd-base.css", "markdown.js" }));
    }
}
