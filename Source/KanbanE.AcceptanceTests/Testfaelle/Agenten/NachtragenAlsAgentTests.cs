using KanbanE.AcceptanceTests.Testsprache.Agenten;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using static KanbanE.AcceptanceTests.Testsprache.Aufgaben.Nachtragen;

namespace KanbanE.AcceptanceTests.Testfaelle.Agenten;

// R00113 (I0041) Angriffsmatrix A1, A3, A4: das Recht zum Nachtragen hängt am Eigentümer des Ausweises; die Wer-Person gibt nie Recht.
[TestFixture]
[Category("Akzeptanz")]
public sealed class NachtragenAlsAgentTests
{
    private const string Maerz1 = "2026-03-01T09:00:00+01:00";
    private static readonly DateTimeOffset Maerz1Utc = new(2026, 3, 1, 8, 0, 0, TimeSpan.Zero);

    [Test]
    public async Task Wenn_der_Key_eines_Bearbeiters_fuer_eine_Person_handelt_dann_gibt_die_Person_kein_Nachtragsrecht()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        await fall.Keys.SetzeStufeVonMiAufEntwicklungAsync(2);
        var karte = fall.Keys.Entwicklung;
        var vorher = await fall.Keys.ZustandAsync();

        var anlegen = await fall.RufeAsync("POST", "/api/aufgaben", Rumpf("Altlast", Text(Maerz1)), "entw");
        var bewegen = await fall.RufeAsync("POST", $"/api/boards/{karte.Slug}/bewegen", Zug(karte.Aufgabe, karte.Weiter, Text(Maerz1)), "entw");
        var ohneWer = await fall.Keys.RufeAsync("POST", "/api/aufgaben", fall.Factory, inhalt: Rumpf("Altlast", Text(Maerz1)));

        AlsAgent.PruefeAbgewiesen(anlegen, 403, RechtFehlt, "Key des Bearbeiters mit Wer-Person, Anlegen");
        AlsAgent.PruefeAbgewiesen(bewegen, 403, RechtFehlt, "Key des Bearbeiters mit Wer-Person, Bewegen");
        AlsAgent.PruefeAbgewiesen(ohneWer, 403, RechtFehlt, "Key des Bearbeiters ohne Wer-Person");
        Assert.That(await fall.Keys.ZustandAsync(), Is.EqualTo(vorher), "nichts entstanden");
        var ohneFeld = await fall.LegeAufgabeAnAsync("Heute", "entw");
        Assert.That(ohneFeld.Status, Is.EqualTo(201), ohneFeld.Inhalt);
    }

    [Test]
    public async Task Wenn_der_Key_der_Administratorin_fuer_einen_Agenten_handelt_dann_traegt_der_Nachtrag_Benutzer_und_Agent()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        await fall.Keys.SetzeStufeVonMiAufEntwicklungAsync(3);
        var karte = fall.Keys.Entwicklung;
        var beginn = DateTimeOffset.UtcNow;
        var benutzer = await Testumgebung.Datenbankleser.BenutzerIdAsync(fall.Keys.Testdatenbank, "mi");
        var agent = await fall.PersonIdAsync("entw");

        var anlegen = await fall.RufeAsync("POST", "/api/aufgaben", Rumpf("Altlast", Text(Maerz1)), "entw");
        var aufgabe = IdAus(anlegen);
        var bewegen = await fall.RufeAsync("POST", $"/api/boards/{karte.Slug}/bewegen", Zug(aufgabe, karte.Weiter, Text("2026-03-02T09:00:00Z")), "entw");

        Assert.That(bewegen.Status, Is.EqualTo(200), bewegen.Inhalt);
        var zugang = await LiesAsync(fall.Keys.Testdatenbank, "dbo.Spaltenwechsel", aufgabe);
        var ereignis = await LiesAsync(fall.Keys.Testdatenbank, "dbo.AufgabeEreignis", aufgabe);
        DannIstNachgetragen(zugang, 0, Maerz1Utc, beginn, benutzer, agent);
        DannIstNachgetragen(zugang, 1, new DateTimeOffset(2026, 3, 2, 9, 0, 0, TimeSpan.Zero), beginn, benutzer, agent);
        DannIstNachgetragen(ereignis, 0, Maerz1Utc, beginn, benutzer, agent);
    }

    [Test]
    public async Task Wenn_eine_Sitzung_den_Wer_Kopf_mitschickt_dann_wird_er_bei_Sitzung_nicht_gelesen_und_gibt_kein_Recht()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        await fall.Keys.SetzeStufeVonMiAufEntwicklungAsync(2);
        var mi = await fall.SitzungVonMiAsync();

        var antwort = await fall.Keys.RufeAsync("POST", "/api/aufgaben", cookie: mi, inhalt: Rumpf("Altlast", Text(Maerz1)),
            zusatzkoepfe: AlsAgent.Mit("entw"));

        AlsAgent.PruefeAbgewiesen(antwort, 403, RechtFehlt, "Sitzung des Bearbeiters mit Wer-Kopf");
    }
}
