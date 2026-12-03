using KanbanE.BL.Aufgaben;
using KanbanE.BL.Aufgaben.Aendern;

namespace KanbanE.BL.Tests.Aufgaben.Aendern;

// B0513 (R00045 K2; Angriffsmatrix I0101 TI1, TI2, TI4, LA1–LA4, LA6, FA1, FA3): Titel, Labels und Fälligkeit prüfen.
[TestFixture]
public sealed class FeldregelnTests
{
    private const string Lachend = "\U0001F600";

    [TestCase("  Login  ", "Login")]
    [TestCase("Login absichern", "Login absichern")]
    [TestCase("e\u0301", "\u00e9")]
    public void Wenn_der_Titel_gueltig_ist_dann_kommt_er_getrimmt_und_in_NFC_zurueck(string roh, string titel)
    {
        Assert.That(Titelregel.Pruefe(roh), Is.EqualTo(titel));
    }

    // Dieselbe Tabelle wie AufgabeneingabepruefungTests, dazu die Zeilentrenner (F3): eine Regel für Anlegen und Ändern (TI1).
    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    [TestCase("Login\nreparieren")]
    [TestCase("Login\u0007reparieren")]
    [TestCase("Login reparieren\u007f")]
    [TestCase("\u200b\ufeff\u00ad")]
    [TestCase("  \u2060 ")]
    [TestCase("Login\u202ereparieren")]
    [TestCase("\u202aLogin")]
    [TestCase("Login\u2066reparieren\u2069")]
    [TestCase("Login\u2028reparieren")]
    [TestCase("Login\u2029reparieren")]
    public void Wenn_der_Titel_ungueltig_ist_dann_entscheiden_Anlegen_und_Aendern_gleich(string? roh)
    {
        var beimAendern = Titelregel.Pruefe(roh);
        var beimAnlegen = Aufgabeneingabepruefung.Pruefe(roh, null);

        Assert.That(beimAendern, Is.Null);
        Assert.That(beimAnlegen, Is.TypeOf<Aufgabeneingabeergebnis.UngueltigerTitel>());
    }

    [Test]
    public void Wenn_der_Titel_nach_NFC_200_Codepunkte_hat_dann_gilt_er_und_mit_201_nicht()
    {
        var zweihundertLachende = string.Concat(Enumerable.Repeat(Lachend, 200));
        var zerlegt200 = string.Concat(Enumerable.Repeat("e\u0301", 200));
        var zerlegt201 = string.Concat(Enumerable.Repeat("e\u0301", 201));
        var wirdLaenger = string.Concat(Enumerable.Repeat("\u0958", 200));

        Assert.That(Titelregel.Pruefe(zweihundertLachende), Is.EqualTo(zweihundertLachende));
        Assert.That(Titelregel.Pruefe(zerlegt200), Is.EqualTo(new string('é', 200)), "400 Codepunkte roh, 200 nach NFC (TI2)");
        Assert.That(Titelregel.Pruefe(zerlegt201), Is.Null);
        Assert.That(Titelregel.Pruefe(wirdLaenger), Is.Null, "U+0958 wird durch NFC zu zwei Codepunkten: gezählt wird danach");
        Assert.That(Titelregel.Pruefe(zweihundertLachende + "a"), Is.Null);
    }

    [Test]
    public void Wenn_Labels_mit_Dubletten_kommen_dann_bleibt_das_erste_Auftreten_getrimmt_in_der_Reihenfolge_der_Eingabe()
    {
        var labels = Labelregel.Pruefe([" ui ", "UI", "Team Web"]);

        Assert.That(Texte(labels), Is.EqualTo(new[] { "ui", "Team Web" }));
        Assert.That(Texte(Labelregel.Pruefe([])), Is.Empty);
        Assert.That(Texte(Labelregel.Pruefe(["b", "a"])), Is.EqualTo(new[] { "b", "a" }));
    }

    [Test]
    public void Wenn_es_nach_dem_Zusammenfassen_20_Labels_sind_dann_gelten_sie_und_21_nicht()
    {
        var zwanzig = Enumerable.Range(1, 20).Select(nummer => $"l{nummer}").ToList();
        var zwanzigMitDubletten = zwanzig.Concat(["L1", " l2 ", "l3", "L4", "l5"]).ToList();
        var einundzwanzig = Enumerable.Range(1, 21).Select(nummer => $"l{nummer}").ToList();

        Assert.That(Texte(Labelregel.Pruefe(zwanzig)), Has.Length.EqualTo(20));
        Assert.That(Texte(Labelregel.Pruefe(zwanzigMitDubletten)), Has.Length.EqualTo(20), "25 Elemente, 20 verschiedene (LA1)");
        Assert.That(Labelregel.Pruefe(einundzwanzig), Is.Null);
    }

    [Test]
    public void Wenn_ein_Label_50_Codepunkte_hat_dann_gilt_es_und_mit_51_nicht()
    {
        var fuenfzigLachende = string.Concat(Enumerable.Repeat(Lachend, 50));

        Assert.That(Texte(Labelregel.Pruefe([fuenfzigLachende])), Is.EqualTo(new[] { fuenfzigLachende }));
        Assert.That(Texte(Labelregel.Pruefe([new string('a', 50)])), Has.Length.EqualTo(1));
        Assert.That(Labelregel.Pruefe([fuenfzigLachende + Lachend]), Is.Null);
        Assert.That(Labelregel.Pruefe([new string('a', 51)]), Is.Null);
    }

    [TestCase("")]
    [TestCase("   ")]
    [TestCase("a\nb")]
    [TestCase("a\r")]
    [TestCase("a\u0007")]
    [TestCase("a\u0000")]
    [TestCase("a\u2028b")]
    [TestCase("a\u2029")]
    [TestCase("a\u202eb")]
    [TestCase("\u2066a\u2069")]
    [TestCase("\u200b")]
    [TestCase("\u00ad")]
    [TestCase("\u2060")]
    [TestCase("u\u00adi")]
    [TestCase("u\u2060i")]
    [TestCase("ui\u200b")]
    [TestCase("ui\u200f")]
    [TestCase("\u200dui")]
    [TestCase("ui\t")]
    public void Wenn_ein_Label_leer_ist_umbricht_steuert_die_Richtung_umschaltet_oder_unsichtbar_ist_dann_ist_die_Liste_ungueltig(string label)
    {
        Assert.That(Labelregel.Pruefe(["ok", label]), Is.Null);
    }

    [Test]
    public void Wenn_ein_Titel_oder_Label_ein_einzelnes_Ersatzzeichen_traegt_dann_ist_es_ungueltig_ohne_Wurf()
    {
        var einzeln = "Login" + (char)0xD83D + "reparieren";

        Assert.That(Titelregel.Pruefe(einzeln), Is.Null);
        Assert.That(Labelregel.Pruefe(["ok", einzeln]), Is.Null);
        Assert.That(Labelregel.Pruefe([((char)0xDE00).ToString()]), Is.Null);
    }

    [TestCaseSource(typeof(Labelpaare), nameof(Labelpaare.Alle))]
    public void Wenn_zwei_Labels_nur_fuer_eine_Lesart_gleich_sind_dann_entscheidet_der_Faltschluessel(string erstes, string zweites, int labels)
    {
        var liste = Labelregel.Pruefe([erstes, zweites]);

        Assert.That(Texte(liste), Has.Length.EqualTo(labels));
    }

    [Test]
    public void Wenn_viele_verschiedene_Labels_kommen_dann_bricht_die_Pruefung_beim_21_ab_und_gleiche_kosten_je_eines()
    {
        var verschiedene = new ZaehlendeLabels(Enumerable.Range(0, 50_000).Select(nummer => $"a{nummer}"));
        var gleiche = new ZaehlendeLabels(Enumerable.Repeat("a", 50_000));

        var zuViele = Labelregel.Pruefe(verschiedene);
        var eines = Labelregel.Pruefe(gleiche);

        Assert.That(zuViele, Is.Null);
        Assert.That(verschiedene.Gelesen, Is.EqualTo(21), "Abbruch beim 21. verschiedenen (LA6)");
        Assert.That(Texte(eines), Is.EqualTo(new[] { "a" }));
        Assert.That(gleiche.Gelesen, Is.EqualTo(50_000), "jedes Element einmal, linear");
    }

    [TestCase("2026-12-24", 2026, 12, 24)]
    [TestCase("2024-02-29", 2024, 2, 29)]
    [TestCase("2000-02-29", 2000, 2, 29)]
    [TestCase("0001-01-01", 1, 1, 1)]
    [TestCase("9999-12-31", 9999, 12, 31)]
    [TestCase("1999-01-01", 1999, 1, 1)]
    public void Wenn_die_Faelligkeit_ein_Kalenderdatum_JJJJ_MM_TT_ist_dann_gilt_sie_auch_in_der_Vergangenheit(string roh, int jahr, int monat, int tag)
    {
        Assert.That(Faelligkeitsregel.Pruefe(roh), Is.EqualTo(new DateOnly(jahr, monat, tag)));
    }

    [TestCase("24.12.2026")]
    [TestCase("12/24/2026")]
    [TestCase("2026/12/24")]
    [TestCase("2026-1-5")]
    [TestCase("2026-02-30")]
    [TestCase("2100-02-29")]
    [TestCase("2026-13-01")]
    [TestCase("2026-00-10")]
    [TestCase("0000-01-01")]
    [TestCase("10000-01-01")]
    [TestCase("-2026-12-24")]
    [TestCase("+2026-12-24")]
    [TestCase("2026-12-24T10:00")]
    [TestCase("2026-12-24T00:00:00Z")]
    [TestCase("2026-12-24Z")]
    [TestCase("2026-12-24+01:00")]
    [TestCase("2026-W52-4")]
    [TestCase("2026-358")]
    [TestCase("20261224")]
    [TestCase(" 2026-12-24")]
    [TestCase("2026-12-24 ")]
    [TestCase("2026-12-24\n")]
    [TestCase("\uff12\uff10\uff12\uff16-\uff11\uff12-\uff12\uff14")]
    [TestCase("\u0662\u0660\u0662\u0666-\u0661\u0662-\u0662\u0664")]
    [TestCase("")]
    public void Wenn_die_Faelligkeit_nicht_genau_JJJJ_MM_TT_mit_ASCII_Ziffern_ist_dann_ist_sie_ungueltig(string roh)
    {
        Assert.That(Faelligkeitsregel.Pruefe(roh), Is.Null);
    }

    [Test]
    public void Wenn_die_Kultur_des_Servers_deutsch_oder_amerikanisch_ist_dann_bleibt_die_Faelligkeit_gleich()
    {
        var vorher = System.Globalization.CultureInfo.CurrentCulture;
        try
        {
            System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo("de-DE");
            var deutsch = (Faelligkeitsregel.Pruefe("2026-12-24"), Faelligkeitsregel.Pruefe("24.12.2026"));
            System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo("en-US");
            var amerikanisch = (Faelligkeitsregel.Pruefe("2026-12-24"), Faelligkeitsregel.Pruefe("12/24/2026"));

            Assert.That(deutsch, Is.EqualTo((new DateOnly(2026, 12, 24), (DateOnly?)null)));
            Assert.That(amerikanisch, Is.EqualTo((new DateOnly(2026, 12, 24), (DateOnly?)null)));
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentCulture = vorher;
        }
    }

    private static string[] Texte(Labelliste? liste)
    {
        Assert.That(liste, Is.Not.Null, "die Liste ist gültig");
        var texte = new List<string>();
        foreach (var label in liste!)
        {
            texte.Add(label.Text);
        }

        return texte.ToArray();
    }

    private sealed class ZaehlendeLabels(IEnumerable<string> labels) : IEnumerable<string>
    {
        public int Gelesen { get; private set; }

        public IEnumerator<string> GetEnumerator()
        {
            foreach (var label in labels)
            {
                Gelesen++;
                yield return label;
            }
        }

        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
