using KanbanE.AcceptanceTests.Testsprache.Keys;

namespace KanbanE.AcceptanceTests.Testfaelle.Keys;

// R00161 (I0047, F0137, B1685–B1687): der Takt je Key über das echte Programm — Abweisung 503 `anfrage.zu-viele` mit Retry-After vor Wer-Kopf, Rechten und Körper,
// ohne Orakel, Nachbarn werden bedient, jeder Weg mit Key zählt genau einmal. Abnahme: Angriffsmatrix-I0047 T1, T5–T14, T21, T22.
// Akzeptanz über den API-Treiber gegen das echte Programm; kein Browser (keine Oberfläche, kein Weg des Hot Path ändert sich sichtbar).
[TestFixture]
[Category("Akzeptanz")]
public sealed class FlutTaktTests
{
    private const int Grenze = 3;

    [Test]
    public async Task Wenn_ein_Key_seine_Grenze_ueberschreitet_dann_bekommt_nur_er_503_ohne_Orakel_und_das_Protokoll_nennt_die_Kennung()
    {
        await using var keys = await KeyAufrufe.GegebenDieEingerichteteInstanzAsync(KeyAufrufe.MitKeytakt(Grenze));
        await keys.DannWeistNurDerKeyUeberSeinerGrenzeAbAsync(Grenze);
    }

    [Test]
    public async Task Wenn_die_Grenze_erreicht_ist_dann_kommt_die_503_vor_Wer_Kopf_Rechten_Koerper_und_Weg()
    {
        await using var keys = await KeyAufrufe.GegebenDieEingerichteteInstanzAsync(KeyAufrufe.MitKeytakt(Grenze));
        await keys.DannKommtDieFlutabweisungVorWerKopfRechtenKoerperUndWegAsync(Grenze);
    }

    [Test]
    public async Task Wenn_der_Key_abgewiesen_wird_dann_vermerkt_die_Abweisung_seine_Nutzung()
    {
        await using var keys = await KeyAufrufe.GegebenDieEingerichteteInstanzAsync(KeyAufrufe.MitKeytakt(Grenze));
        await keys.DannVermerktDieAbweisungDieNutzungDesKeysAsync(Grenze);
    }

    [Test]
    public async Task Wenn_derselbe_Key_in_vier_Schreibweisen_kommt_dann_zaehlt_er_viermal()
    {
        await using var keys = await KeyAufrufe.GegebenDieEingerichteteInstanzAsync(KeyAufrufe.MitKeytakt(Grenze));
        await keys.DannZaehlenAlleSchreibweisenDesselbenKeysGleichAsync(Grenze);
    }

    [Test]
    public async Task Wenn_Formen_ohne_gueltigen_Key_oder_die_Sitzung_oft_rufen_dann_bleibt_es_401_bzw_200_und_der_echte_Key_unberuehrt()
    {
        await using var keys = await KeyAufrufe.GegebenDieEingerichteteInstanzAsync(KeyAufrufe.MitKeytakt(Grenze));
        await keys.DannBleibenUnaufloesbareFormenUndDieSitzungUnbegrenztAsync();
    }

    [Test]
    public async Task Wenn_eine_Sekunde_vergangen_ist_dann_nimmt_der_Key_wieder_an_und_Retry_After_bleibt_fest_eins()
    {
        await using var keys = await KeyAufrufe.GegebenDieEingerichteteInstanzAsync(KeyAufrufe.MitKeytakt(Grenze));
        await keys.DannIstDerKeyNachEinerSekundeWiederFreiAsync(Grenze);
    }

    [Test]
    public async Task Wenn_jeder_Weg_der_Routentabelle_mit_Key_gerufen_wird_dann_zaehlt_der_Takt_ihn_genau_einmal_und_anonyme_Wege_nie()
    {
        await using var keys = await KeyAufrufe.GegebenDieEingerichteteInstanzAsync(KeyAufrufe.MitKeytakt(2));
        await keys.DannZaehltDerTaktJedenWegMitKeyGenauEinmalAsync();
    }
}
