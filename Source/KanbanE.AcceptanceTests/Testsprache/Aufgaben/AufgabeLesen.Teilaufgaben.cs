using System.Text.Json;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Aufgaben;

// Bausteine der Testfälle „Teilaufgaben über die API pflegen“ (R00051 K1–K3, B0604) in der Testwelt aus R00042: Login nur auf „Entwicklung“,
// Rechnung auch auf „Personal“, Gehalt nur auf „Personal“.
internal sealed partial class AufgabeLesen
{
    private TeilaufgabeApi Teilaufgaben => new(_welt.Instanz);

    public Task<Apiantwort> WennTeilaufgabeAngelegtWirdAsync(string? cookie, Guid aufgabe, string text, Guid? id = null)
    {
        if (id is Guid kennung)
        {
            return Teilaufgaben.LegeAnAsync(cookie, aufgabe.ToString(), JsonSerializer.Serialize(new { id = kennung, text }));
        }

        return Teilaufgaben.LegeAnAsync(cookie, aufgabe.ToString(), JsonSerializer.Serialize(new { text }));
    }

    public Task<Apiantwort> WennRohTeilaufgabeAngelegtWirdAsync(string? cookie, string kennung, string koerper, string inhaltstyp = "application/json",
        string? autorisierung = null, string? herkunft = null, IReadOnlyList<KeyValuePair<string, string>>? zusatzkoepfe = null, bool gestueckelt = false) =>
        Teilaufgaben.LegeAnAsync(cookie, kennung, koerper, inhaltstyp, autorisierung, herkunft, zusatzkoepfe, gestueckelt);

    public Task<Apiantwort> WennTeilaufgabeGeaendertWirdAsync(string? cookie, Guid aufgabe, string teilaufgabe, string koerper) =>
        Teilaufgaben.AendereAsync(cookie, aufgabe.ToString(), teilaufgabe, koerper);

    public Task<Apiantwort> WennRohTeilaufgabeGeaendertWirdAsync(string? cookie, string kennung, string teilaufgabe, string koerper,
        string inhaltstyp = "application/json", string? autorisierung = null, string? herkunft = null,
        IReadOnlyList<KeyValuePair<string, string>>? zusatzkoepfe = null) =>
        Teilaufgaben.AendereAsync(cookie, kennung, teilaufgabe, koerper, inhaltstyp, autorisierung, herkunft, zusatzkoepfe);

    public Task<Apiantwort> WennTeilaufgabeEntferntWirdAsync(string? cookie, Guid aufgabe, string teilaufgabe, int? version = null) =>
        Teilaufgaben.EntferneAsync(cookie, aufgabe.ToString(), teilaufgabe, version is int stand ? $"?version={stand}" : "");

    public Task<Apiantwort> WennRohTeilaufgabeEntferntWirdAsync(string? cookie, string kennung, string teilaufgabe, string abfrage = "", string? autorisierung = null,
        string? herkunft = null, IReadOnlyList<KeyValuePair<string, string>>? zusatzkoepfe = null) =>
        Teilaufgaben.EntferneAsync(cookie, kennung, teilaufgabe, abfrage, autorisierung, herkunft, zusatzkoepfe);

    public Task<Apiantwort> WennTeilaufgabenEntferntWerdenAsync(string? cookie, Guid aufgabe, params (string Id, int Version)[] eintraege) =>
        Teilaufgaben.EntferneMengeAsync(cookie, aufgabe.ToString(), JsonSerializer.Serialize(new { teilaufgaben = eintraege.Select(eintrag => new { id = eintrag.Id, version = eintrag.Version }) }));

    public Task<Apiantwort> WennRohTeilaufgabenEntferntWerdenAsync(string? cookie, string kennung, string koerper, string inhaltstyp = "application/json",
        string? autorisierung = null, string? herkunft = null, IReadOnlyList<KeyValuePair<string, string>>? zusatzkoepfe = null, bool gestueckelt = false) =>
        Teilaufgaben.EntferneMengeAsync(cookie, kennung, koerper, inhaltstyp, autorisierung, herkunft, zusatzkoepfe, gestueckelt);

    public Task<Apiantwort> WennTeilaufgabenWiederhergestelltWerdenAsync(string? cookie, Guid aufgabe, params string[] kennungen) =>
        Teilaufgaben.StelleWiederHerAsync(cookie, aufgabe.ToString(), JsonSerializer.Serialize(new { teilaufgaben = kennungen }));

    public Task<Apiantwort> WennRohTeilaufgabenWiederhergestelltWerdenAsync(string? cookie, string kennung, string koerper, string inhaltstyp = "application/json",
        string? autorisierung = null, string? herkunft = null, IReadOnlyList<KeyValuePair<string, string>>? zusatzkoepfe = null, bool gestueckelt = false) =>
        Teilaufgaben.StelleWiederHerAsync(cookie, kennung, koerper, inhaltstyp, autorisierung, herkunft, zusatzkoepfe, gestueckelt);

    public Task<Apiantwort> WennTeilaufgabeAusgegliedertWirdAsync(string? cookie, Guid aufgabe, string teilaufgabe, string board, int version, int? spalte = null)
    {
        if (spalte is int gewaehlt)
        {
            return Teilaufgaben.GliedereAusAsync(cookie, aufgabe.ToString(), teilaufgabe, JsonSerializer.Serialize(new { board, version, spalte = gewaehlt }));
        }

        return Teilaufgaben.GliedereAusAsync(cookie, aufgabe.ToString(), teilaufgabe, JsonSerializer.Serialize(new { board, version }));
    }

    public Task<Apiantwort> WennRohTeilaufgabeAusgegliedertWirdAsync(string? cookie, string kennung, string teilaufgabe, string koerper, string inhaltstyp = "application/json",
        string? autorisierung = null, string? herkunft = null, IReadOnlyList<KeyValuePair<string, string>>? zusatzkoepfe = null, bool gestueckelt = false) =>
        Teilaufgaben.GliedereAusAsync(cookie, kennung, teilaufgabe, koerper, inhaltstyp, autorisierung, herkunft, zusatzkoepfe, gestueckelt);

    // Die Antwort des Ausgliederns ist die von POST /api/aufgaben: 201, genau id, nummer, titel, board, spalte, zustaendige — und kein Hinweis auf die Quelle.
    public static JsonElement DannIstAusgegliedert(Apiantwort antwort, string titel, string board, string spalte)
    {
        Assert.That(antwort.Status, Is.EqualTo(201), antwort.Inhalt);
        DannIstNichtZwischengespeichert(antwort);
        using var json = JsonDocument.Parse(antwort.Inhalt);
        var aufgabe = json.RootElement.Clone();
        Assert.That(Felder(aufgabe), Is.EqualTo(new[] { "board", "id", "nummer", "spalte", "titel", "zustaendige" }));
        Assert.That((aufgabe.GetProperty("titel").GetString(), aufgabe.GetProperty("board").GetString(), aufgabe.GetProperty("spalte").GetProperty("name").GetString()),
            Is.EqualTo((titel, board, spalte)));
        Assert.That(aufgabe.GetProperty("zustaendige").GetArrayLength(), Is.Zero, "keine Zuständigen übernommen");
        return aufgabe;
    }

    public Task<string> GegebenMiHatBoardAngelegtAsync(string titel) => _welt.GegebenMiHatBoardAngelegtAsync(titel);

    public Task<Apiantwort> WennEinClientAnlegtAsync(string? cookie, string titel, string board = AufgabeAnlegen.Board) => _welt.WennEinClientAnlegtAsync(cookie, titel, board);

    public Task<Apiantwort> WennEinClientBewegtAsync(string? cookie, string slug, Guid aufgabe, int spalte) => _welt.WennEinClientBewegtAsync(cookie, slug, aufgabe, spalte);

    public Task GegebenEinAltbestandTextAsync(Guid aufgabe, Guid kennung, string anmeldename, string text) =>
        Teilaufgabenbestand.GibTextAsync(_welt.Testdatenbank, aufgabe, kennung, anmeldename, text);

    public Task GegebenDieAufgabeIstVomBoardGenommenAsync(Guid aufgabe, string slug) => Teilaufgabenbestand.NimmVomBoardAsync(_welt.Testdatenbank, aufgabe, slug);

    public Task<Apiantwort> WennRohAngelegtWirdAsync(string? cookie, string inhalt) => _welt.WennEinClientDenRumpfSendetAsync(cookie, inhalt);

    public Task<Apiantwort> WennDasBoardGelesenWirdAsync(string? cookie, string slug) => new BoardApi(_welt.Instanz).LiesAsync(slug, cookie);

    public Task StarteDasProgrammNeuAsync() => _welt.Anmeldung.StarteNeuAsync();

    // Die Zahl aller bisher ausgeführten Abfragen auf den Aufgaben-Tabellen (Ereignissitzung des Servers, auch ungecachte); die Sitzung startet beim ersten Aufruf.
    public async Task<long> FachlicheAbfragenAsync()
    {
        _abfragenzaehler ??= await Abfragenzaehler.StarteAsync(_welt.Testdatenbank);
        return await _abfragenzaehler.StandAsync();
    }

    // Die Körperbytes, die der Server je Antwort der Methode gelesen hat (Debug-Zeile `anfrage.beantwortet`, Feld `koerper_gelesen`), in der Reihenfolge der
    // Antworten; wartet, bis die Liste `bereit` ist.
    public async Task<IReadOnlyList<int?>> GelesenerKoerperJeAntwortAsync(string methode, Func<IReadOnlyList<int?>, bool> bereit)
    {
        IReadOnlyList<int?> Gelesen() => _welt.Konsolenprotokoll()
            .Where(zeile => zeile.Ereignis == "anfrage.beantwortet" && zeile.Text("methode") == methode).Select(zeile => zeile.Zahl("koerper_gelesen")).ToArray();
        var angekommen = await _welt.ProtokollEnthaeltAsync(_ => bereit(Gelesen()));
        Assert.That(angekommen, Is.True, $"die erwarteten Zeilen anfrage.beantwortet {methode} (Debug-Protokoll) kamen nicht an: {string.Join(",", Gelesen())}");
        return Gelesen();
    }

    public Task<string> TeilaufgabenhistorieVonAsync(Guid aufgabe) => Teilaufgabenbestand.HistorieAsync(_welt.Testdatenbank, aufgabe);

    // Die Antwort des Entfernens: genau `entfernt`, je Eintrag id, text, erledigt, version.
    public static JsonElement[] DannSindEntfernt(Apiantwort antwort, params string[] texte)
    {
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        DannIstNichtZwischengespeichert(antwort);
        using var json = JsonDocument.Parse(antwort.Inhalt);
        Assert.That(Felder(json.RootElement), Is.EqualTo(new[] { "entfernt" }));
        var eintraege = json.RootElement.GetProperty("entfernt").EnumerateArray().Select(eintrag => eintrag.Clone()).ToArray();
        Assert.That(eintraege.Select(eintrag => eintrag.GetProperty("text").GetString()), Is.EqualTo(texte));
        Assert.That(eintraege.Select(Felder), Is.All.EqualTo(new[] { "erledigt", "id", "text", "version" }));
        return eintraege;
    }

    // Die Antwort des Wiederherstellens: genau `teilaufgaben`, je Eintrag id, text, erledigt, version, in der Reihenfolge der Aufgabe.
    public static JsonElement[] DannSindWiederhergestellt(Apiantwort antwort, params string[] texte)
    {
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        DannIstNichtZwischengespeichert(antwort);
        using var json = JsonDocument.Parse(antwort.Inhalt);
        Assert.That(Felder(json.RootElement), Is.EqualTo(new[] { "teilaufgaben" }));
        var eintraege = json.RootElement.GetProperty("teilaufgaben").EnumerateArray().Select(eintrag => eintrag.Clone()).ToArray();
        Assert.That(eintraege.Select(eintrag => eintrag.GetProperty("text").GetString()), Is.EqualTo(texte));
        Assert.That(eintraege.Select(Felder), Is.All.EqualTo(new[] { "erledigt", "id", "text", "version" }));
        return eintraege;
    }

    public Task<Rohantwort> WennDerTeilaufgabenwegRohGerufenWirdAsync(string methode, string? cookie, string ziel, IReadOnlyList<string>? kopfzeilen = null,
        string? rumpf = null) =>
        Teilaufgaben.RufeRohAsync(methode, cookie, ziel, kopfzeilen, rumpf);

    public Task<string?> WennEinTeilaufgabenkoerperAngekuendigtWirdAsync(string cookie, string ziel, int inhaltslaenge, string methode) =>
        Teilaufgaben.KuendigeKoerperAnAsync(cookie, ziel, inhaltslaenge, methode);

    public Task<string?> WennEinUnendlicherTeilaufgabenChunkKommtAsync(string cookie, string ziel, int laenge, string methode) =>
        Teilaufgaben.SendeUnendlichenChunkAsync(cookie, ziel, laenge, methode);

    public Task GegebenDieTeilaufgabenAsync(Guid aufgabe, string anmeldename, string praefix, int anzahl) =>
        Teilaufgabenbestand.GibAsync(_welt.Testdatenbank, aufgabe, anmeldename, praefix, anzahl);

    public Task<string> TeilaufgabenzeilenVonAsync(Guid aufgabe) => Teilaufgabenbestand.ZeilenAsync(_welt.Testdatenbank, aufgabe);

    public Task<string> TeilaufgabenbestandAllerAsync() => Teilaufgabenbestand.AllesAsync(_welt.Testdatenbank);

    public async Task<IReadOnlyList<Protokollzeile>> TeilaufgabenzeilenImProtokollAsync(Func<IReadOnlyList<Protokollzeile>, bool> genug)
    {
        await _welt.ProtokollEnthaeltAsync(_ => genug(TeilaufgabenzeilenImProtokoll()));
        return TeilaufgabenzeilenImProtokoll();
    }

    private IReadOnlyList<Protokollzeile> TeilaufgabenzeilenImProtokoll() =>
        _welt.Konsolenprotokoll().Where(zeile => zeile.Ereignis.StartsWith("teilaufgabe.", StringComparison.Ordinal)).ToList();

    // Die Antwort ist genau die eine Teilaufgabe (Angriffsmatrix I0104 A7, B8): id, text, erledigt, version.
    public static JsonElement DannIstDieTeilaufgabe(Apiantwort antwort, int status, string text, bool erledigt, int version)
    {
        Assert.That(antwort.Status, Is.EqualTo(status), antwort.Inhalt);
        DannIstNichtZwischengespeichert(antwort);
        Assert.That(antwort.Kopfzeilen, Has.None.StartsWith("location:"));
        using var json = JsonDocument.Parse(antwort.Inhalt);
        var teilaufgabe = json.RootElement.Clone();
        Assert.That(Felder(teilaufgabe), Is.EqualTo(new[] { "erledigt", "id", "text", "version" }));
        Assert.That((teilaufgabe.GetProperty("text").GetString(), teilaufgabe.GetProperty("erledigt").GetBoolean(), teilaufgabe.GetProperty("version").GetInt32()),
            Is.EqualTo((text, erledigt, version)));
        Assert.That(teilaufgabe.GetProperty("id").GetString(), Does.Match("^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$"));
        return teilaufgabe;
    }

    public static string KennungAus(JsonElement teilaufgabe) => teilaufgabe.GetProperty("id").GetString()!;
}
