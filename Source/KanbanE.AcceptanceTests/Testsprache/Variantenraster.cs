namespace KanbanE.AcceptanceTests.Testsprache;

internal static class Variantenraster
{
    public static IEnumerable<TestCaseData> Erzeuge<TRolle, TWeg, TAusgang>(
        TRolle[] rollen, Func<TAusgang, TAusgang> ausgangsklasse, Func<TRolle, TWeg, TAusgang, TestCaseData> testfall)
        where TRolle : struct, Enum where TWeg : struct, Enum where TAusgang : struct, Enum =>
        Erzeuge(rollen, [string.Empty], ausgangsklasse,
            (TRolle rolle, string _, TWeg weg, TAusgang ausgang) => testfall(rolle, weg, ausgang));

    public static IEnumerable<TestCaseData> Erzeuge<TRolle, TBehaelter, TWeg, TAusgang>(
        TRolle[] rollen, TBehaelter[] behaelter, Func<TAusgang, TAusgang> ausgangsklasse,
        Func<TRolle, TBehaelter, TWeg, TAusgang, TestCaseData> testfall)
        where TRolle : struct, Enum where TWeg : struct, Enum where TAusgang : struct, Enum
    {
        var wege = Enum.GetValues<TWeg>();
        var klassen = Enum.GetValues<TAusgang>().GroupBy(ausgangsklasse).ToArray();
        var vertreter = klassen.Select(klasse => klasse.First()).ToArray();
        var mitglieder = klassen.SelectMany(klasse => klasse.Skip(1)).ToArray();

        var vertreterfaelle = from ort in behaelter
                             from weg in wege
                             from ausgang in vertreter
                             select Benenne("Vertreter", rollen[0], ort, weg, ausgang);
        var mitgliedsfaelle = mitglieder.Select((ausgang, position) =>
            Benenne("Mitglied", rollen[0], Reihum(behaelter, position), Reihum(wege, position), ausgang));
        var spiegelzahl = Math.Max(behaelter.Length, Math.Max(wege.Length, vertreter.Length));
        var spiegelfaelle = from rolle in rollen.Skip(1)
                           from position in Enumerable.Range(0, spiegelzahl)
                           select Benenne("Spiegel", rolle, Reihum(behaelter, position), Reihum(wege, position),
                               Reihum(vertreter, position));

        return vertreterfaelle.Concat(mitgliedsfaelle).Concat(spiegelfaelle);

        TestCaseData Benenne(string art, TRolle rolle, TBehaelter ort, TWeg weg, TAusgang ausgang)
        {
            var ortszusatz = string.Empty;
            var ortsname = $"{ort}";
            if (ortsname.Length > 0)
                ortszusatz = $"_{ortsname}";

            var klasse = ausgangsklasse(ausgang);
            return testfall(rolle, ort, weg, ausgang).SetName($"{{m}}_{art}_{rolle}_{klasse}_{ausgang}_{weg}{ortszusatz}");
        }
    }

    private static T Reihum<T>(T[] werte, int position) => werte[position % werte.Length];
}
