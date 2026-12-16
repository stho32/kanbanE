using System.Text.RegularExpressions;

namespace KanbanE.BL.Tests.Architektur;

// R00161 (I0047, B1687, B1692, ADR-0115 „Durchsetzung“, Angriffsmatrix-I0047 T13, S10): die Takt-Grenze je Key hat genau eine Prüfstelle im Host (die Prüfklasse der
// Anmeldepflicht), die Stromplätze genau eine (der Ereignisstrom-Endpunkt); kein Handler und keine Integration ruft sie. Ein zweiter Aufruf läge nach der Zulassung
// und zählte doppelt oder verriete etwas. Die Registrierung im Start steht auf der Liste, ein Aufruf nicht.
[TestFixture]
public sealed class FlutNurAnDenBenanntenStellenTests
{
    private static readonly Regex TaktgrenzeNennen = new(@"\bTaktgrenze\b");
    private static readonly Regex StromplaetzeNennen = new(@"\bStromplaetze\b");

    [Test]
    public void Wenn_der_Quelltext_abgetastet_wird_dann_nennen_nur_die_Pruefklasse_und_der_Start_die_Taktgrenze()
    {
        var erlaubt = new[] { "KanbanE.Web/Anmeldung/Taktpruefung.cs", "KanbanE.Web/Start/Webanwendung.cs", "KanbanE.BL/Flut/Taktgrenze.cs" };

        var fundorte = Fundorte(TaktgrenzeNennen);

        Assert.That(fundorte, Is.EquivalentTo(erlaubt), "Taktgrenze steht nur in der Prüfklasse, ihrer Registrierung im Start und ihrer eigenen Datei");
    }

    [Test]
    public void Wenn_der_Quelltext_abgetastet_wird_dann_nennen_nur_der_Strom_Endpunkt_und_der_Start_die_Stromplaetze()
    {
        var erlaubt = new[] { "KanbanE.Web/Strom/EreignisstromEndpunkt.cs", "KanbanE.Web/Start/Webanwendung.cs", "KanbanE.BL/Flut/Stromplaetze.cs" };

        var fundorte = Fundorte(StromplaetzeNennen);

        Assert.That(fundorte, Is.EquivalentTo(erlaubt), "Stromplaetze steht nur im Strom-Endpunkt, seiner Registrierung im Start und seiner eigenen Datei");
    }

    [Test]
    public void Wenn_die_Abtastung_einen_Probeweg_findet_dann_meldet_sie_ihn()
    {
        var wurzel = Directory.CreateTempSubdirectory("flut-quelltext-");
        try
        {
            Directory.CreateDirectory(Path.Combine(wurzel.FullName, "KanbanE.Web", "Boards"));
            File.WriteAllText(Path.Combine(wurzel.FullName, "kanbanE.sln"), "");
            File.WriteAllText(Path.Combine(wurzel.FullName, "KanbanE.Web", "Boards", "Probeweg.cs"), "class Probeweg { Taktgrenze<Guid> _t; }");

            var funde = Quelltext.Aus(wurzel).Fundstellen("KanbanE.Web", TaktgrenzeNennen);

            Assert.That(funde.Select(fund => fund.Datei.Replace('\\', '/')), Is.EqualTo(new[] { "Boards/Probeweg.cs" }));
        }
        finally
        {
            wurzel.Delete(recursive: true);
        }
    }

    private static IReadOnlyList<string> Fundorte(Regex muster)
    {
        var quelltext = Quelltext.Finde();
        var funde = new[] { "KanbanE.BL", "KanbanE.Web" }.SelectMany(projekt => quelltext.Fundstellen(projekt, muster)
            .Select(fund => projekt + "/" + fund.Datei.Replace('\\', '/')));
        return funde.Distinct().Order(StringComparer.Ordinal).ToList();
    }
}
