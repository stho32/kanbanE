using System.Collections.Immutable;
using KanbanE.AcceptanceTests.Testsprache.Personen;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Personen;

// Angriffsmatrix I0199 G19 (Allquantor, K4): jede Matrixzeile mit Wechsel in zwei gleich initialisierten Welten, einmal ohne und einmal mit dem eigenen Stand —
// darunter die Rückkehr zum abgelösten Kürzel (F2), der Ringtausch (F3) und die Erfolgsfälle mit demselben Ziel.
public sealed partial class KuerzelAendernStandApiTests
{
    [Test]
    public async Task G19_Wenn_jede_Matrixzeile_in_zwei_gleichen_Welten_ohne_und_mit_eigenem_Stand_gesendet_wird_dann_sind_Status_Rumpf_und_Zustand_gleich()
    {
        await using var weltOhne = await GegebenDieSechsPersonenAsync();
        await using var weltMit = await GegebenDieSechsPersonenAsync();
        var ohne = await PersonenWelt.GegebenAsync(weltOhne);
        var mit = await PersonenWelt.GegebenAsync(weltMit);

        await Standaequivalenz.PruefeAsync(ohne, mit, ZeilenDerMatrix());
    }

    private static List<Wechselzeile> ZeilenDerMatrix()
    {
        var zeilen = Standaequivalenz.GemeinsameZeilen("pk", "x1", "pko", "entw", "zz");

        void Fuege(string name, string ziel, string pfad, string neu, int status) =>
            zeilen.Add(new Wechselzeile(name, ziel, pfad, Bestaetigt(neu), Wechselakteur.Superadmin, [], status));

        Fuege("Wechsel gelingt", "pk", "pk", "pko", 200);
        Fuege("F1: eine andere Person nimmt das abgelöste Kürzel", "entw", "entw", "pk", 409);
        Fuege("F2: Rückkehr zum abgelösten Kürzel", "pk", "pko", "pk", 409);
        Fuege("P7: das abgelöste Kürzel im Pfad", "pk", "pk", "pq", 404);
        Fuege("zweiter Wechsel derselben Person", "pk", "pko", "pq", 200);
        Fuege("F2: Rückkehr zum ersten abgelösten Kürzel", "pk", "pq", "pk", 409);
        Fuege("F2: Rückkehr zum zweiten abgelösten Kürzel", "pk", "pq", "pko", 409);
        Fuege("F3: eine andere Person nimmt das zweite abgelöste Kürzel", "entw", "entw", "pko", 409);
        Fuege("F3 Ring: mi gibt sein Kürzel ab", "mi", "mi", "t1", 200);
        Fuege("F3 Ring: entw nimmt das abgelöste mi", "entw", "entw", "mi", 409);
        Fuege("Ziffernkürzel gelingt", "7", "7", "s7", 200);
        Fuege("F1: neu ist das abgelöste Kürzel einer anderen Person", "ab", "ab", "7", 409);
        return zeilen;
    }

    private sealed class PersonenWelt : IWechselwelt
    {
        private readonly KuerzelAendern _welt;
        private readonly string _key;
        private readonly ImmutableDictionary<string, string> _staende;

        private PersonenWelt(KuerzelAendern welt, string key, ImmutableDictionary<string, string> staende)
        {
            _welt = welt;
            _key = key;
            _staende = staende;
        }

        public static async Task<PersonenWelt> GegebenAsync(KuerzelAendern welt)
        {
            var key = await welt.KeyDesSuperadminAsync();
            var staende = ImmutableDictionary.CreateBuilder<string, string>();
            foreach (var kuerzel in Agenten.Append("jb").Append("mi"))
            {
                staende[kuerzel] = await welt.StandDerFolgenAsync(kuerzel, "x1");
            }

            return new PersonenWelt(welt, key, staende.ToImmutable());
        }

        public string StandVon(string ziel) => _staende[ziel];

        public Task<Rohantwort> WechselAsync(Wechselzeile zeile, string? stand)
        {
            var koepfe = new List<string>(zeile.Koepfe);
            if (stand is not null)
            {
                koepfe.Add($"If-Match: {stand}");
            }

            string? cookie = zeile.Akteur switch
            {
                Wechselakteur.Superadmin => _welt.Superadmin,
                Wechselakteur.Mi => _welt.Mi,
                _ => null
            };
            if (zeile.Akteur == Wechselakteur.Key)
            {
                koepfe.Add($"Authorization: {_key}");
            }

            return _welt.SendeRohMitKoepfenAsync("PUT", $"/api/personen/{zeile.Pfad}/kuerzel", cookie, zeile.Koerper, false, [.. koepfe]);
        }

        public async Task<string> GestaltAsync()
        {
            var personen = string.Join(';', (await _welt.PersonenlisteAsync()).Select(person => $"{person.Kuerzel}={person.Name}"));
            var zeilenzahlen = string.Join(';', (await _welt.ZustandAsync()).Select(tabelle => $"{tabelle.Key}={tabelle.Value.Split('|')[0]}"));
            return $"{personen}\n{zeilenzahlen}\nabgelöst={await _welt.ZaehleAbgeloesteAsync()}";
        }

        public async Task<string> ExakterZustandAsync() =>
            string.Join(';', (await _welt.ZustandAsync()).Select(tabelle => $"{tabelle.Key}={tabelle.Value}")) + $";abgelöst={await _welt.ZaehleAbgeloesteAsync()}";
    }
}
