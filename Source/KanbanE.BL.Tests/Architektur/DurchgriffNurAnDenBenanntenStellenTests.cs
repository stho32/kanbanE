namespace KanbanE.BL.Tests.Architektur;

// R00137 US-5 (I0093, ADR-0091, A00146, Angriffsmatrix I0093 „Wächter“): Das Superadmin-Merkmal steht nur an benannten Stellen der Geschäftslogik, und nur benannte
// Dateien fragen das Instanzrecht. Gezählt wird über jeden Ordner von KanbanE.BL (Textsuche „IstSuperadmin“ ohne Beachtung der Groß- und Kleinschreibung, das deckt
// AufruferIstSuperadmin und die Spalte @IstSuperadmin). Eine neue Datei, auch unter einem ganz anderen Ordner, oder eine Datei der Liste ohne Nennung macht das Gate rot
// und nennt ihren Pfad. Wächst die Gruppe „Durchgriff“ über die heutige Größe, ist ADR-0091 Variante B (ein Wert „wirksame Stufe“) fällig — der Diff an der Liste zeigt es.
[TestFixture]
public sealed class DurchgriffNurAnDenBenanntenStellenTests
{
    private const string Merkmal = "IstSuperadmin";
    private const string InstanzrechtAufruf = "Instanzrecht.";

    // Gruppe „Durchgriff“: unter Boards und Aufgaben, die Stellen der Mutationsprobe (B1394); Kreissichtbarkeit nennt den Superadmin mit Entscheidung 1 der Angriffsmatrix I0260
    // (ADR-0112, R00158: der Superadmin sieht jeden Kreis, auch den eines archivierten oder gelöschten Boards) und gehört zur Mutationsprobe B1643.
    private static readonly string[] Durchgriff =
    [
        "Aufgaben/Ausgliedern/TeilaufgabeAusgliedern.cs",
        "Aufgaben/Bearbeitungsrecht.cs",
        "Aufgaben/Lesen/AufgabeLesen.cs",
        "Aufgaben/Liste/AufgabenlisteRepository.cs",
        "Aufgaben/Nachtragsrecht.cs",
        "Boards/Platzierung/Aufgabensichtbarkeit.cs",
        "Boards/Platzierung/Kreissichtbarkeit.cs",
        "Boards/Rechte/RechteRepository.cs",
        "Boards/Rechte/Sichtbarkeitsfilter.cs",
        "Boards/Rechte/Verwaltung/Rechtelage.cs",
        "Boards/Rechte/Verwaltung/Rechtelageleser.cs",
        "Boards/Rechte/Verwaltung/Rechteregel.cs",
        "Boards/Suche/BoardsuchRepository.cs",
        "Boards/Uebersicht/BoarduebersichtRepository.cs"
    ];

    // Gruppe „Konto und Instanz“: das Konto-Merkmal selbst, die Instanzverwaltung und der Start; kein Durchgriff auf Boards.
    private static readonly string[] KontoUndInstanz =
    [
        "Benutzer/AngemeldeterBenutzer.cs",
        "Benutzer/Anzeige/BenutzeranzeigeRepository.cs",
        "Benutzer/Anzeige/Zielbenutzer.cs",
        "Benutzer/BenutzerRepository.Passwortsetzung.cs",
        "Benutzer/BenutzerRepository.Stilllegung.cs",
        "Benutzer/BenutzerRepository.cs",
        "Benutzer/Einrichtung.cs",
        "Benutzer/GespeicherteSitzung.cs",
        "Benutzer/IBenutzerRepository.cs",
        "Benutzer/Instanzrecht.cs",
        "Benutzer/Keys/ApiKeyRepository.cs",
        "Benutzer/Keys/Keybenutzer.cs",
        "Benutzer/Keys/Schluesselaufloesung.cs",
        "Benutzer/Neusetzen/Passwortziel.cs",
        "Benutzer/NotwegBenutzerRepository.cs",
        "Benutzer/Sitzung.cs",
        "Benutzer/Stilllegung/Loeschziel.cs",
        "Benutzer/Verzeichnis/BenutzerverzeichnisRepository.cs",
        "Benutzer/Verzeichnis/Verzeichniszeile.cs",
        "Benutzerverwaltung/Anmeldungen/Anmeldedaten.cs",
        "Benutzerverwaltung/Anmeldungen/AnmeldungsverzeichnisRepository.cs",
        "Benutzerverwaltung/BenutzerAuflisten.cs",
        "Benutzerverwaltung/Benutzereintrag.cs",
        "Benutzerverwaltung/Loeschen/BenutzerLoeschen.cs",
        "Benutzerverwaltung/Passwortsetzen/PasswortSetzen.cs",
        "Personen/Zustand/Zustandsregel.cs",
        "Start/SonderlaufAuswahl.cs"
    ];

    // Dateien, die das Instanzrecht fragen (Benutzer, Anwendungsregister, Nummernkreise, Klassenvorgabe, Signale, Ablage, Transkriptvorgabe …).
    private static readonly string[] FragenDasInstanzrecht =
    [
        "Ablage/Ablageordner.cs",
        "Anwendungsregister/AnwendungsregisterPflegen.cs",
        "Anwendungsregister/Kuerzelwechsel/AnwendungskuerzelAendern.cs",
        "Anwendungsregister/Remotes/RemoteregisterPflegen.cs",
        "Anwendungsregister/Remotes/ZuordnungenSetzen.cs",
        "Benutzer/Anlegen/BenutzerAnlegen.cs",
        "Benutzerverwaltung/Anmeldungen/PersonenlisteLesen.cs",
        "Benutzerverwaltung/Anmeldungseinrichten/AnmeldungEinrichten.cs",
        "Benutzerverwaltung/BenutzerAuflisten.cs",
        "Benutzerverwaltung/Kuerzelwechsel/KuerzelAendern.cs",
        "Benutzerverwaltung/Loeschen/BenutzerLoeschen.cs",
        "Benutzerverwaltung/Passwortsetzen/PasswortSetzen.cs",
        "Benutzerverwaltung/Verlauf/BenutzerVerlaufLesen.cs",
        "Benutzerverwaltung/Zustandswechsel/PersonZustandSetzen.cs",
        "Boards/Nummernkreiszuordnung/BoardNummernkreisSetzen.cs",
        "Boards/Nummernkreiszuordnung/NummernkreisListeLesen.cs",
        "Klassenvorgabe/KlassenvorgabePflegen.cs",
        "Nummernkreise/NummernkreisAnlegen.cs",
        "Nummernkreise/NummernkreisPraefixBestaetigen.cs",
        "Signale/SignalePflegen.cs",
        "Transkripterfassung/TranskriptvorgabeSetzen.cs"
    ];

    [Test]
    public void Das_Superadmin_Merkmal_steht_in_genau_den_Dateien_der_beiden_Gruppen()
    {
        var abweichung = Merkmalsabweichung(Quelltext.Finde());

        Assert.That(abweichung, Is.Empty, abweichung);
    }

    [Test]
    public void Das_Instanzrecht_fragen_genau_die_Dateien_der_Liste()
    {
        var abweichung = Instanzrechtabweichung(Quelltext.Finde());

        Assert.That(abweichung, Is.Empty, abweichung);
    }

    // Positivkontrolle des Wächters (er muss rot werden können): eine neue Datei mit dem Merkmal unter Boardkopie/, Abfragen/ und Boards/ wird mit ihrem Pfad genannt.
    [TestCase("Boardkopie/Probe.cs")]
    [TestCase("Abfragen/Probe.cs")]
    [TestCase("Boards/Probe.cs")]
    [TestCase("Aufgaben/Neu/Probe.cs")]
    public void Eine_neue_Datei_mit_dem_Merkmal_macht_den_Waechter_rot_und_nennt_ihren_Pfad(string neuerPfad)
    {
        using var kopie = Teilbaum.MitDateien(Liste(Durchgriff, KontoUndInstanz), (neuerPfad, "class Probe { bool x = benutzer.AufruferIstSuperadmin; }"));

        var abweichung = Merkmalsabweichung(Quelltext.Aus(kopie.Wurzel));

        Assert.That(abweichung, Does.Contain(neuerPfad.Replace('/', Path.DirectorySeparatorChar)));
    }

    [Test]
    public void Eine_Datei_der_Liste_ohne_das_Merkmal_macht_den_Waechter_rot_und_nennt_ihren_Pfad()
    {
        var ohneEine = Liste(Durchgriff, KontoUndInstanz);
        var verschwunden = ohneEine[0];
        using var kopie = Teilbaum.MitDateien(ohneEine, (verschwunden, "class Leer { }"));

        var abweichung = Merkmalsabweichung(Quelltext.Aus(kopie.Wurzel));

        Assert.That(abweichung, Does.Contain(verschwunden.Replace('/', Path.DirectorySeparatorChar)));
    }

    [Test]
    public void Ein_neuer_Instanzrecht_Aufruf_unter_Aufgaben_macht_den_Waechter_rot_und_nennt_den_Pfad()
    {
        using var kopie = Teilbaum.MitDateien(FragenDasInstanzrecht, ("Aufgaben/Probe.cs", "class Probe { bool x = Instanzrecht.DarfBenutzerVerwalten(null); }"));

        var abweichung = Instanzrechtabweichung(Quelltext.Aus(kopie.Wurzel));

        Assert.That(abweichung, Does.Contain("Aufgaben" + Path.DirectorySeparatorChar + "Probe.cs"));
    }

    private static string[] Liste(params string[][] gruppen) => gruppen.SelectMany(gruppe => gruppe).ToArray();

    private static string Merkmalsabweichung(Quelltext quelle) => Abweichung(
        quelle.QuelldateienMit("KanbanE.BL", text => text.Contains(Merkmal, StringComparison.OrdinalIgnoreCase)),
        Liste(Durchgriff, KontoUndInstanz), $"Dateien mit „{Merkmal}“");

    private static string Instanzrechtabweichung(Quelltext quelle) => Abweichung(
        quelle.QuelldateienMit("KanbanE.BL", text => text.Contains(InstanzrechtAufruf, StringComparison.Ordinal)), FragenDasInstanzrecht, $"Dateien mit „{InstanzrechtAufruf}“");

    private static string Abweichung(IReadOnlyList<string> gefunden, string[] erwartet, string was)
    {
        var soll = erwartet.Select(pfad => pfad.Replace('/', Path.DirectorySeparatorChar)).ToList();
        var neu = gefunden.Except(soll).ToList();
        var weg = soll.Except(gefunden).ToList();
        if (neu.Count == 0 && weg.Count == 0)
        {
            return "";
        }

        return $"{was} weichen von der festen Liste ab — hinzugekommen: [{string.Join(", ", neu)}]; ohne Nennung: [{string.Join(", ", weg)}]. " +
            "Jede neue Stelle mit Superadmin-Ausnahme ist eine Entscheidung (ADR-0091, A00146), keine Nebenwirkung.";
    }
}

// Ein Wegwerf-Quellbaum: genau die genannten Dateien unter KanbanE.BL, jede mit dem Merkmal bzw. dem Aufruf, außer den überschriebenen.
internal sealed class Teilbaum : IDisposable
{
    private Teilbaum(DirectoryInfo wurzel)
    {
        Wurzel = wurzel;
    }

    public DirectoryInfo Wurzel { get; }

    public static Teilbaum MitDateien(string[] dateien, params (string Pfad, string Inhalt)[] ueberschrieben)
    {
        var wurzel = Directory.CreateTempSubdirectory("waechter-");
        var baum = new Teilbaum(wurzel);
        var inhalte = dateien.ToDictionary(pfad => pfad, _ => "class Datei { bool x = a.IstSuperadmin; bool y = Instanzrecht.Darf(a); }");
        foreach (var (pfad, inhalt) in ueberschrieben)
        {
            inhalte[pfad] = inhalt;
        }

        foreach (var (pfad, inhalt) in inhalte)
        {
            var ziel = Path.Combine(wurzel.FullName, "KanbanE.BL", pfad.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(ziel)!);
            File.WriteAllText(ziel, inhalt);
        }

        return baum;
    }

    public void Dispose() => Wurzel.Delete(recursive: true);
}
