using System.Text.RegularExpressions;

namespace KanbanE.BL.Tests.Architektur;

// R00054, Angriffsmatrix I0134 L2: Stillgelegte fehlen nur in der Auswahl (Personensuche, Auflösung neuer Zuständiger). Jede SQL-Konstante, die
// dbo.Person nach StillgelegtAm fragt, steht hier mit ihrer Verwendung; ein neuer Filter in einem Leseweg (Board, Aufgabe, Ereignisse, Liste)
// ist nicht aufgeführt und macht den Test rot.
[TestFixture]
public class ZustandNurInDerAuswahlSqlTests
{
    private enum Verwendung
    {
        AuswahlMitFilter,
        AuswahlLiefertStillgelegteAlsListe,
        NenntNurDenZustand,
        ListenfilterNachWahl,
        SchreibtDenZustand
    }

    private static readonly Dictionary<string, Verwendung> Fundstellen = new()
    {
        ["PersonenverzeichnisRepository.cs/SucheKuerzelOderName"] = Verwendung.AuswahlMitFilter,
        ["PersonenRepository.cs/LiesPersonenZuKuerzeln"] = Verwendung.AuswahlLiefertStillgelegteAlsListe,
        // I0095: das Nachschlagen der Schnelleingabe liefert den Zustand je Kürzel mit, die Zusammenführung entscheidet (stillgelegt → Fehler); gefiltert wird nie.
        ["PersonenRepository.cs/NachschlagMitSperre"] = Verwendung.AuswahlLiefertStillgelegteAlsListe,
        ["PersonenRepository.cs/NachschlagOhneSperre"] = Verwendung.AuswahlLiefertStillgelegteAlsListe,
        ["PersonenverzeichnisRepository.cs/Listenkopf"] = Verwendung.NenntNurDenZustand,
        ["PersonenRepository.Zustand.cs/SperrePersonNachKuerzel"] = Verwendung.NenntNurDenZustand,
        // R00059: Anmeldung einrichten liest den Zustand, um eine stillgelegte Person abzuweisen (409 person.stillgelegt).
        ["PersonenRepository.Anmeldungseinrichtung.cs/LiesPersonNachKuerzelOhneSperre"] = Verwendung.NenntNurDenZustand,
        ["PersonenRepository.Anmeldungseinrichtung.cs/SperrePersonNachId"] = Verwendung.NenntNurDenZustand,
        // Die Seite „Benutzer“ (R00093): die vier Filter zerlegen die Liste nur, wenn der Nutzer einen wählt; „Alle“ (@Filter = 0) zeigt auch Stillgelegte.
        ["PersonenverzeichnisRepository.cs/Filter"] = Verwendung.ListenfilterNachWahl,
        // R00096: die Leseantwort nennt je Zuständige den Zustand („stillgelegt“); gefiltert wird dort nie, eine Stillgelegte bleibt lesbar und entfernbar.
        ["AufgabenleseRepository.cs/LiesZustaendigeMitNamen"] = Verwendung.NenntNurDenZustand,
        // R00111: der Kopf X-KanbanE-Wer liest den Zustand, um einen stillgelegten Agenten abzuweisen (403 wer.stillgelegt); gefiltert wird nie.
        ["PersonenkuerzelRepository.cs/LiesPerson"] = Verwendung.NenntNurDenZustand,
        ["PersonenRepository.cs/LegeNochAktiveStill"] = Verwendung.SchreibtDenZustand,
        ["PersonenRepository.Zustand.cs/LegeNochStillgelegteZurueck"] = Verwendung.SchreibtDenZustand
    };

    [Test]
    public void Wenn_alle_SQL_Texte_ueber_StillgelegtAm_abgetastet_werden_dann_sind_es_genau_die_bekannten_Fundstellen()
    {
        var gefunden = SqlTexteUeberStillgelegtAm().Select(text => text.Schluessel).ToList();

        Assert.That(gefunden, Is.EquivalentTo(Fundstellen.Keys), "neuer Text über StillgelegtAm ohne Eintrag, oder Eintrag ohne Text");
        Assert.That(gefunden, Has.Count.EqualTo(13), "Positivkontrolle: die Abtastung findet die bekannten Fundstellen");
    }

    [Test]
    public void Wenn_die_Fundstellen_nach_Verwendung_geprueft_werden_dann_filtert_nur_die_Auswahl_der_Personensuche()
    {
        foreach (var (schluessel, sql) in SqlTexteUeberStillgelegtAm())
        {
            var verwendung = Fundstellen[schluessel];
            var filtertAufAktive = FiltertAufAktive(sql);
            var darfAufAktiveFiltern = verwendung is Verwendung.AuswahlMitFilter or Verwendung.ListenfilterNachWahl;
            Assert.That(filtertAufAktive, Is.EqualTo(darfAufAktiveFiltern), $"{schluessel}: {verwendung}");
            if (verwendung == Verwendung.ListenfilterNachWahl)
            {
                Assert.That(sql, Does.Contain("@Filter = 0"), $"{schluessel}: ohne gewählten Filter bleiben Stillgelegte in der Liste");
            }

            if (verwendung == Verwendung.AuswahlLiefertStillgelegteAlsListe)
            {
                Assert.That(sql, Does.Contain("StillgelegtAm"), $"{schluessel}: die Auflösung liefert den Zustand mit, damit der Aufrufer abweist");
            }
        }
    }

    [TestCase("SELECT p.Name FROM dbo.Person p WHERE p.StillgelegtAm IS NULL;", true)]
    [TestCase("SELECT p.Name FROM dbo.Person p WHERE p.Id = @Id AND p.StillgelegtAm IS NULL;", true)]
    [TestCase("SELECT p.Name FROM dbo.Person p WHERE p.Id = @Id AND StillgelegtAm IS NULL;", true)]
    [TestCase("SELECT p.Name FROM dbo.Person p WHERE p.StillgelegtAm IS NOT NULL;", true)]
    [TestCase("SELECT CASE WHEN p.StillgelegtAm IS NULL THEN 0 ELSE 1 END FROM dbo.Person p WHERE p.Id = @Id;", false)]
    [TestCase("UPDATE dbo.Person SET StillgelegtAm = NULL WHERE Id = @Id AND StillgelegtAm IS NOT NULL;", true)]
    [TestCase("SELECT p.Name FROM dbo.Person p WHERE p.Id = @Id -- AND p.StillgelegtAm IS NULL\n;", false)]
    [TestCase("SELECT p.Name FROM dbo.Person p WHERE p.Id = @Id /* AND p.StillgelegtAm IS NULL */;", false)]
    public void Wenn_die_Pruefung_Texte_sieht_dann_erkennt_sie_einen_Filter_auf_den_Zustand_und_kein_CASE_oder_Kommentar_zaehlt(string sql, bool erwartet)
    {
        Assert.That(FiltertAufZustand(sql), Is.EqualTo(erwartet));
    }

    private static bool FiltertAufAktive(string sql) => FiltertAufZustand(sql) && Regex.IsMatch(sql, @"StillgelegtAm\s+IS\s+NULL", RegexOptions.IgnoreCase)
        && !Regex.IsMatch(sql, @"^\s*UPDATE\b", RegexOptions.IgnoreCase);

    private static bool FiltertAufZustand(string sql)
    {
        var ohneKommentare = Regex.Replace(Regex.Replace(sql, @"/\*.*?\*/", " ", RegexOptions.Singleline), "--[^\n]*", " ");
        return Regex.IsMatch(ohneKommentare, @"\b(WHERE|AND)\s+(\w+\.)?StillgelegtAm\s+IS\s+(NOT\s+)?NULL\b", RegexOptions.IgnoreCase);
    }

    private static IEnumerable<(string Schluessel, string Sql)> SqlTexteUeberStillgelegtAm()
    {
        var quelltext = Quelltext.Finde();
        foreach (var projekt in new[] { "KanbanE.BL", "KanbanE.Web" })
        {
            var ordner = Path.Combine(quelltext.Wurzel.FullName, projekt);
            foreach (var datei in Directory.EnumerateFiles(ordner, "*.cs", SearchOption.AllDirectories)
                .Where(datei => !datei.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)))
            {
                var inhalt = File.ReadAllText(datei);
                foreach (Match treffer in Regex.Matches(inhalt, "const string (\\w+) = \\$*\"\"\"(.*?)\"\"\"", RegexOptions.Singleline))
                {
                    var nenntDenZustand = treffer.Groups[2].Value.Contains("StillgelegtAm", StringComparison.Ordinal);
                    if (nenntDenZustand)
                    {
                        yield return ($"{Path.GetFileName(datei)}/{treffer.Groups[1].Value}", treffer.Groups[2].Value);
                    }
                }
            }
        }
    }
}
