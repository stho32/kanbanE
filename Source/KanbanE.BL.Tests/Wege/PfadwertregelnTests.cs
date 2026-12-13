using System.Text;
using KanbanE.BL.Boards;

namespace KanbanE.BL.Tests.Wege;

// R00119 / I0245: Wächter gegen Rückschritt (A00130). Heute weist jede Regel jede Punktfolge ab; wird eine Regel gelockert,
// wird dieser Test rot und nennt Regel und Kandidat.
[TestFixture]
[Category("I0245")]
public class PfadwertregelnTests
{
    [Test]
    public void Wenn_jeder_kandidat_jeder_regel_vorgelegt_wird_dann_weist_jede_regel_jeden_kandidaten_ab()
    {
        var befunde = new List<string>();
        var faelle = 0;
        foreach (var regel in Pfadwertregeln.Alle)
        {
            foreach (var kandidat in Pfadwertregeln.Kandidaten)
            {
                faelle++;
                if (regel.NimmtAn(kandidat))
                {
                    befunde.Add($"{regel.Name} nimmt `{kandidat}` an");
                }
            }
        }

        Assert.That(Pfadwertregeln.Alle, Has.Count.EqualTo(12), "Positivkontrolle: 12 Regeln");
        Assert.That(Pfadwertregeln.Kandidaten, Has.Length.EqualTo(7), "Positivkontrolle: 7 Kandidaten");
        Assert.That(faelle, Is.EqualTo(84), "Positivkontrolle: 12 × 7 Fälle geprüft");
        Assert.That(befunde, Is.Empty, string.Join('\n', befunde));
    }

    [Test]
    public void Wenn_die_formen_in_grossschreibung_vorgelegt_werden_dann_weist_jede_regel_auch_sie_ab()
    {
        var befunde = Pfadwertregeln.Alle.SelectMany(regel => Pfadwertregeln.GrossKandidaten.Where(regel.NimmtAn).Select(kandidat => $"{regel.Name} nimmt `{kandidat}` an"));

        Assert.That(Pfadwertregeln.Alle.Count * Pfadwertregeln.GrossKandidaten.Length, Is.EqualTo(36), "Positivkontrolle: 12 × 3 Fälle");
        Assert.That(befunde, Is.Empty, string.Join('\n', befunde));
    }

    [Test]
    public void Wenn_der_gueltige_beispielwert_vorgelegt_wird_dann_nimmt_jede_regel_ihn_an()
    {
        var befunde = Pfadwertregeln.Alle.Where(regel => !regel.NimmtAn(regel.GueltigerWert))
            .Select(regel => $"{regel.Name} nimmt den gültigen Wert `{regel.GueltigerWert}` nicht an");

        Assert.That(befunde, Is.Empty, "Positivkontrolle: sonst wäre der Allquantor leer grün");
    }

    [Test]
    public void Wenn_ein_kandidat_als_board_titel_vorgelegt_wird_dann_ist_der_slug_leer_oder_ohne_punkt()
    {
        var befunde = new List<string>();
        var ohneAdresse = 0;
        var mitSlug = 0;
        foreach (var kandidat in Pfadwertregeln.Kandidaten)
        {
            switch (Boardtitelpruefung.Pruefe(kandidat))
            {
                case TitelUngueltig { Grund: Titelgrund.OhneAdresse }:
                    ohneAdresse++;
                    break;
                case Boardtitel titel when !titel.Slug.Contains('.', StringComparison.Ordinal):
                    mitSlug++;
                    break;
                case var anderes:
                    befunde.Add($"Titel `{kandidat}` ergibt {anderes}");
                    break;
            }
        }

        Assert.That(ohneAdresse, Is.EqualTo(3), "`.`, `..`, `...` haben keine Adresse");
        Assert.That(mitSlug, Is.EqualTo(4), "`%2e`, `.a`, `a.`, `a.b` ergeben einen Slug ohne Punkt");
        Assert.That(befunde, Is.Empty, string.Join('\n', befunde));
    }

    [Test]
    public void Wenn_die_tabelle_gelesen_wird_dann_nennt_jede_zeile_eine_vorhandene_regel_und_jede_regel_hat_eine_zeile()
    {
        var namen = Pfadwertregeln.Alle.Select(regel => regel.Name).ToHashSet();
        var unbekannt = Pfadwertregeln.Zeilen.Where(zeile => !namen.Contains(zeile.Regelname)).Select(zeile => zeile.Wegteil);
        var ohneZeile = namen.Except(Pfadwertregeln.Zeilen.Select(zeile => zeile.Regelname));
        var doppelt = Pfadwertregeln.Zeilen.GroupBy(zeile => zeile.Wegteil).Where(gruppe => gruppe.Count() > 1).Select(gruppe => gruppe.Key);

        var meldung = new StringBuilder()
            .AppendLine("unbekannte Regel: " + string.Join(", ", unbekannt))
            .AppendLine("Regel ohne Zeile: " + string.Join(", ", ohneZeile))
            .Append("doppelter Wegteil: " + string.Join(", ", doppelt)).ToString();
        Assert.That(unbekannt.Concat(ohneZeile).Concat(doppelt), Is.Empty, meldung);
    }
}
