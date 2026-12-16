namespace KanbanE.BL.Tests.Architektur;

// B1602 (R00154, ADR-0108 Festlegung 4, Angriffsmatrix I0098 K11/V4/V6): Die Nummer entsteht an genau einer Stelle. Gezählt wird über jeden Ordner von KanbanE.BL:
// Der Zähler wird nur im NummernkreisRepository erhöht (genau ein Ort für `SET Letzte`), die Aufgabenzeile bekommt ihre Nummer nur im AufgabenRepository
// (genau ein Schreiber), und beide gehen nur über den Aufgabenanlegeschritt. Eine neue Datei mit einem dieser Merkmale oder eine Datei der Liste ohne Nennung macht das Gate
// rot und nennt den Pfad. Das hält auch die Zukunft ein: der erste Platz einer bestehenden Aufgabe (I0129) ruft `NummeriereWennNochKeineAsync`, nie eine eigene Vergabe.
[TestFixture]
public sealed class NummernkreisNurAnDenBenanntenStellenTests
{
    private const string Zaehlerschritt = "SET Letzte";
    private const string Nummernschreiber = "SET NummernkreisId";
    private const string Vergabeaufruf = "NaechsteAsync(";
    private const string Eintrageaufruf = "NummerEintragenAsync(";

    private const string ZaehlerDatei = "Nummernkreise/NummernkreisRepository.cs";
    private const string SchreiberDatei = "Aufgaben/AufgabenRepository.cs";
    private const string SchrittDatei = "Aufgaben/Aufgabenanlegeschritt.cs";

    [Test]
    public void Der_Zaehler_wird_nur_im_NummernkreisRepository_erhoeht()
    {
        var abweichung = Abweichung(Quelltext.Finde(), Zaehlerschritt, [ZaehlerDatei]);

        Assert.That(abweichung, Is.Empty, abweichung);
    }

    [Test]
    public void Die_Aufgabenzeile_bekommt_ihre_Nummer_nur_im_AufgabenRepository()
    {
        var abweichung = Abweichung(Quelltext.Finde(), Nummernschreiber, [SchreiberDatei]);

        Assert.That(abweichung, Is.Empty, abweichung);
    }

    [Test]
    public void Die_Vergabe_und_das_Eintragen_laufen_nur_ueber_den_Aufgabenanlegeschritt()
    {
        var quelle = Quelltext.Finde();

        var vergabe = Abweichung(quelle, Vergabeaufruf, [ZaehlerDatei, SchrittDatei]);
        var eintragen = Abweichung(quelle, Eintrageaufruf, [SchreiberDatei, SchrittDatei]);

        Assert.That(vergabe, Is.Empty, vergabe);
        Assert.That(eintragen, Is.Empty, eintragen);
    }

    // Positivkontrolle (der Wächter muss rot werden können): ein zweiter Zählerschritt, ein zweiter Nummernschreiber oder eine eigene Vergabe in einer neuen Datei wird mit Pfad genannt.
    [TestCase(Zaehlerschritt, "Aufgaben/Platzieren/Eigenvergabe.cs")]
    [TestCase(Zaehlerschritt, "Boards/Probe.cs")]
    [TestCase(Nummernschreiber, "Aufgaben/Lesen/Probe.cs")]
    [TestCase(Vergabeaufruf, "Boards/Platzierung/Probe.cs")]
    [TestCase(Eintrageaufruf, "Boards/Platzierung/Probe.cs")]
    public void Eine_neue_Stelle_mit_dem_Merkmal_macht_den_Waechter_rot_und_nennt_ihren_Pfad(string merkmal, string neuerPfad)
    {
        var erlaubt = merkmal == Zaehlerschritt ? new[] { ZaehlerDatei } : merkmal == Nummernschreiber ? new[] { SchreiberDatei } : new[] { ZaehlerDatei, SchrittDatei, SchreiberDatei };
        var soll = merkmal == Zaehlerschritt ? new[] { ZaehlerDatei } : merkmal == Nummernschreiber ? new[] { SchreiberDatei } :
            merkmal == Vergabeaufruf ? new[] { ZaehlerDatei, SchrittDatei } : new[] { SchreiberDatei, SchrittDatei };
        using var kopie = Teilbaum.MitDateien(erlaubt, soll.Select(pfad => (pfad, "class Stelle { string x = \"" + merkmal + "\"; }")).Append((neuerPfad, "class Probe { string x = \"" + merkmal + "\"; }")).ToArray());

        var abweichung = Abweichung(Quelltext.Aus(kopie.Wurzel), merkmal, soll);

        Assert.That(abweichung, Does.Contain(neuerPfad.Replace('/', Path.DirectorySeparatorChar)));
    }

    // Die zweite Kontrolle: fehlt das Merkmal in einer Datei der Liste (die Vergabe wanderte unbemerkt), wird auch das genannt.
    [Test]
    public void Eine_Datei_der_Liste_ohne_das_Merkmal_macht_den_Waechter_rot_und_nennt_ihren_Pfad()
    {
        using var kopie = Teilbaum.MitDateien([ZaehlerDatei], (ZaehlerDatei, "class Leer { }"));

        var abweichung = Abweichung(Quelltext.Aus(kopie.Wurzel), Zaehlerschritt, [ZaehlerDatei]);

        Assert.That(abweichung, Does.Contain(ZaehlerDatei.Replace('/', Path.DirectorySeparatorChar)));
    }

    private static string Abweichung(Quelltext quelle, string merkmal, string[] erwartet)
    {
        var gefunden = quelle.QuelldateienMit("KanbanE.BL", text => text.Contains(merkmal, StringComparison.Ordinal));
        var soll = erwartet.Select(pfad => pfad.Replace('/', Path.DirectorySeparatorChar)).ToList();
        var neu = gefunden.Except(soll).ToList();
        var weg = soll.Except(gefunden).ToList();
        if (neu.Count == 0 && weg.Count == 0)
        {
            return "";
        }

        return $"Dateien mit „{merkmal}“ weichen von der festen Liste ab — hinzugekommen: [{string.Join(", ", neu)}]; ohne Nennung: [{string.Join(", ", weg)}]. " +
            "Die Nummer entsteht an einer Stelle (ADR-0108 Festlegung 4); jede weitere Stelle ist eine Entscheidung, keine Nebenwirkung.";
    }
}
