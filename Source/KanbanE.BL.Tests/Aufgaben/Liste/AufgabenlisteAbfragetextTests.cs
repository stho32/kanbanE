using KanbanE.BL.Aufgaben.Liste;

namespace KanbanE.BL.Tests.Aufgaben.Liste;

// B1848, B1849 (R00172 Kriterium 6, ADR-0123 Entscheidung 3 und 4, Angriffsmatrix I0128 M5, M6, M9): die Gestalt der Abfragetexte, die ein Integrationstest nicht sieht, weil sie
// dieselben Zeilen liefern würde — jeder Zweig der Seite trägt sein eigenes TOP, Seite und Zahl tragen OPTION (RECOMPILE) am äußersten Statement, `ohneboard` und `board` streichen je
// einen Zweig, und die Zahl der Benutzer treibt aus den Rechten, die des Superadmin nicht.
[TestFixture]
public sealed class AufgabenlisteAbfragetextTests
{
    private static Aufgabenabfrage Abfrage(string? board = null, int? spalte = null, bool ohneBoard = false, Aufgabencursor? nach = null, string? klasse = null) =>
        new(board, spalte, klasse, null, null, null, nach, 50, ohneBoard);

    [Test]
    public void Wenn_die_Seite_beide_Zweige_hat_dann_traegt_jeder_sein_TOP_und_das_aeussere_Statement_OPTION_RECOMPILE()
    {
        var text = AufgabenlisteRepository.SeitenabfrageFuer(Abfrage());

        Assert.That(Vorkommen(text, "UNION ALL"), Is.EqualTo(1), "zwei Zweige");
        Assert.That(Vorkommen(text, "TOP (@LimitMitFortsetzung)"), Is.EqualTo(3), "je Zweig eines und das äußere Statement");
        Assert.That(Vorkommen(text, "OPTION (RECOMPILE)"), Is.EqualTo(1));
        Assert.That(text.TrimEnd(), Does.EndWith("OPTION (RECOMPILE);"), "am äußersten Statement");
    }

    [Test]
    public void Wenn_ohneboard_gesetzt_ist_dann_gibt_es_nur_den_Zweig_ohne_Board()
    {
        var text = AufgabenlisteRepository.SeitenabfrageFuer(Abfrage(ohneBoard: true));

        Assert.That(text, Does.Not.Contain("UNION ALL"));
        Assert.That(Vorkommen(text, "TOP (@LimitMitFortsetzung)"), Is.EqualTo(2));
        Assert.That(text, Does.Contain("a.AngelegtVonBenutzerId = @BenutzerId"), "Zweig 2");
        Assert.That(text, Does.Not.Contain("sp.AufgabeId"), "kein Platz auf sichtbarem Board (Zweig 1)");
    }

    [TestCase("entwicklung", null)]
    [TestCase("entwicklung", 5)]
    public void Wenn_board_oder_spalte_gesetzt_sind_dann_gibt_es_nur_den_Zweig_mit_Plaetzen(string board, int? spalte)
    {
        var text = AufgabenlisteRepository.SeitenabfrageFuer(Abfrage(board, spalte));

        Assert.That(text, Does.Not.Contain("UNION ALL"));
        Assert.That(text, Does.Not.Contain("a.AngelegtVonBenutzerId"), "Zweig 2 fehlt: eine Aufgabe ohne Board liegt auf keinem Board");
        Assert.That(text, Does.Contain("sp.AufgabeId"), "Zweig 1");
        Assert.That(text, Does.Contain("bp.BoardId = @BoardId"));
    }

    [Test]
    public void Wenn_ein_Filter_gesetzt_ist_dann_wirkt_er_in_jedem_Zweig()
    {
        var text = AufgabenlisteRepository.SeitenabfrageFuer(Abfrage(klasse: "bug"));

        Assert.That(Vorkommen(text, "kl.Schluessel = @Klasse"), Is.EqualTo(2), "je Zweig einmal");
    }

    [Test]
    public void Wenn_der_Cursor_gesetzt_ist_dann_gilt_er_in_beiden_Zweigen()
    {
        var text = AufgabenlisteRepository.SeitenabfrageFuer(Abfrage(nach: new Aufgabencursor(5)));

        Assert.That(Vorkommen(text, "a.Eingang < @Nach"), Is.EqualTo(2));
    }

    [Test]
    public void Wenn_die_Zahl_fuer_einen_Benutzer_gebaut_wird_dann_treibt_sie_aus_den_Rechten_und_traegt_RECOMPILE()
    {
        var text = AufgabenlisteRepository.ZahlabfrageFuer(Abfrage(), istSuperadmin: false);

        Assert.That(text, Does.Contain("FROM dbo.BoardRecht r"));
        Assert.That(text, Does.Contain("GROUP BY a.Id"), "je Aufgabe einmal, auch bei mehreren Plätzen");
        Assert.That(text, Does.Contain("UNION ALL"), "dazu die eigenen ohne Board");
        Assert.That(text.TrimEnd(), Does.EndWith("OPTION (RECOMPILE);"));
        Assert.That(text, Does.Not.Contain("@Nach").And.Not.Contain("TOP"), "weder Cursor noch limit");
    }

    [Test]
    public void Wenn_die_Zahl_fuer_den_Superadmin_gebaut_wird_dann_zaehlt_sie_ohne_die_Rechte_und_traegt_RECOMPILE()
    {
        var text = AufgabenlisteRepository.ZahlabfrageFuer(Abfrage(), istSuperadmin: true);

        Assert.That(text, Does.Not.Contain("dbo.BoardRecht r"));
        Assert.That(text.TrimEnd(), Does.EndWith("OPTION (RECOMPILE);"));
        Assert.That(text, Does.Not.Contain("@Nach"));
    }

    [Test]
    public void Wenn_die_Zahl_mit_ohneboard_gebaut_wird_dann_zaehlt_sie_nur_die_eigenen_ohne_Board()
    {
        var text = AufgabenlisteRepository.ZahlabfrageFuer(Abfrage(ohneBoard: true), istSuperadmin: false);

        Assert.That(text, Does.Not.Contain("dbo.BoardRecht r"));
        Assert.That(text, Does.Contain("a.AngelegtVonBenutzerId = @BenutzerId"));
    }

    private static int Vorkommen(string text, string teil) => text.Split(teil).Length - 1;
}
