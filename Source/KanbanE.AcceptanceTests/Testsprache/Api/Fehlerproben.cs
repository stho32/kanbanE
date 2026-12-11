using System.Collections.Immutable;
using System.Globalization;

namespace KanbanE.AcceptanceTests.Testsprache.Api;

// Die Provokationsliste P (ADR-0073 Entscheidung 7) je Weg der Prüfmenge. Jede Probe zielt auf etwas, das es nicht gibt,
// und ist als Eingabe ungültig: der Lauf legt nichts an und ändert nichts (Angriffsmatrix F5).
internal static class Fehlerproben
{
    public const int GrenzeDesKoerpersInBytes = 16 * 1024;
    private const string Json = "application/json";
    private const string NilGuid = "00000000-0000-0000-0000-000000000000";
    private const string FehlendesZiel = "nicht-da";

    private static readonly ImmutableArray<string> Wurzelwerte = ["[]", "\"WERT\"", "123", "null", "{", "", "{\"WERT\":1}"];

    public static IReadOnlyList<Fehlerprobe> Bilde(IReadOnlyList<Fehlerweg> wege)
    {
        var proben = new List<Fehlerprobe>();
        for (var index = 0; index < wege.Count; index++)
        {
            var erzeuger = new Probenfolge(wege[index], index + 1);
            proben.AddRange(erzeuger.Alle());
        }

        return proben;
    }

    private sealed class Probenfolge(Fehlerweg weg, int wegnummer)
    {
        private int _laufnummer;

        public IEnumerable<Fehlerprobe> Alle()
        {
            return PfadProben()
                .Concat(KoerperProben())
                .Concat(AbfrageProben())
                .Concat(MethodeOhneWeg())
                .Concat(OhneAnmeldung())
                .Concat(KeyAnSitzungsweg());
        }

        private IEnumerable<Fehlerprobe> PfadProben()
        {
            foreach (var name in weg.Parameternamen())
            {
                foreach (var (art, wert) in Pfadwerte())
                {
                    var marke = NeueMarke();
                    var ziel = Pfad(name, wert.Replace("MARKE", marke, StringComparison.Ordinal));
                    yield return Neu($"Pfadwert {name} {art}", weg.Methode, ziel, RumpfFuerPfadprobe(), marke, Ausweisart.Sitzung);
                }
            }
        }

        private IEnumerable<Fehlerprobe> KoerperProben()
        {
            if (!weg.HatKoerper)
            {
                yield break;
            }

            foreach (var wurzel in Wurzelwerte)
            {
                var marke = NeueMarke();
                yield return Neu($"Körper {Beschriftung(wurzel)}", weg.Methode, Pfad(null, null), wurzel.Replace("WERT", marke, StringComparison.Ordinal),
                    marke, Ausweisart.Sitzung, Json);
            }

            foreach (var feld in weg.Koerperfelder.Take(8))
            {
                var marke = NeueMarke();
                var falscherWert = FalscherWertFuer(feld.Typ, marke);
                yield return Neu($"Körper Feld {feld.Name} falscher Typ", weg.Methode, Pfad(null, null), $"{{\"{feld.Name}\":{falscherWert}}}",
                    marke, Ausweisart.Sitzung, Json);
            }

            var falscherInhaltstyp = NeueMarke();
            yield return Neu("Körper falscher Inhaltstyp", weg.Methode, Pfad(null, null), "{}", falscherInhaltstyp, Ausweisart.Sitzung, "text/plain");
            var zuGross = NeueMarke();
            yield return Neu("Körper 16 KiB + 1", weg.Methode, Pfad(null, null), GrosserKoerper(zuGross), zuGross, Ausweisart.Sitzung, Json);
        }

        private IEnumerable<Fehlerprobe> AbfrageProben()
        {
            var istLesen = weg.Methode == "GET";
            if (!istLesen)
            {
                yield break;
            }

            var namen = weg.Abfragen.Take(6).ToList();
            foreach (var name in namen)
            {
                var doppelt = NeueMarke();
                yield return Neu($"Abfrage {name} doppelt", weg.Methode, $"{Pfad(null, null)}?{name}={doppelt}&{name}={doppelt}", null, doppelt, Ausweisart.Sitzung);
                var falsch = NeueMarke();
                yield return Neu($"Abfrage {name} abc", weg.Methode, $"{Pfad(null, null)}?{name}={falsch}", null, falsch, Ausweisart.Sitzung);
            }

            var unbekannt = NeueMarke();
            yield return Neu("Abfrage unbekannter Name", weg.Methode, $"{Pfad(null, null)}?{unbekannt}=1", null, unbekannt, Ausweisart.Sitzung);
        }

        private IEnumerable<Fehlerprobe> MethodeOhneWeg()
        {
            var marke = NeueMarke();
            yield return Neu("Methode ohne Weg", "OPTIONS", Pfad(null, null), null, marke, Ausweisart.Sitzung);
        }

        private IEnumerable<Fehlerprobe> OhneAnmeldung()
        {
            if (weg.IstAnonym)
            {
                yield break;
            }

            var marke = NeueMarke();
            yield return Neu("ohne Anmeldung", weg.Methode, Pfad(null, null), RumpfFuerPfadprobe(), marke, Ausweisart.Keiner);
        }

        private IEnumerable<Fehlerprobe> KeyAnSitzungsweg()
        {
            var istSitzungsweg = weg.Zugangsgrenze == "sitzung" && !weg.IstAnonym;
            if (!istSitzungsweg)
            {
                yield break;
            }

            var marke = NeueMarke();
            yield return Neu("Key an Sitzungsweg", weg.Methode, Pfad(null, null), RumpfFuerPfadprobe(), marke, Ausweisart.Key);
        }

        private Fehlerprobe Neu(string art, string methode, string ziel, string? rumpf, string marke, Ausweisart ausweis, string? inhaltstyp = null)
        {
            var typ = inhaltstyp;
            var hatRumpf = rumpf is not null;
            if (hatRumpf && typ is null)
            {
                typ = Json;
            }

            return new Fehlerprobe(weg, art, methode, ziel, rumpf, typ, ausweis, marke);
        }

        private string? RumpfFuerPfadprobe()
        {
            if (weg.HatKoerper)
            {
                return "{}";
            }

            return null;
        }

        private string NeueMarke()
        {
            _laufnummer++;
            return string.Create(CultureInfo.InvariantCulture, $"MARKE-{wegnummer}-{_laufnummer}-xyz");
        }

        private static IEnumerable<(string Art, string Wert)> Pfadwerte() =>
        [
            ("abc", "MARKE"), ("leer", ""), ("300 Zeichen", "MARKE" + new string('a', 300)), ("Nil-GUID", NilGuid), ("%FF", "%FF")
        ];

        // Das Muster mit einem veränderten Parameter; jeder andere Parameter ist ein Wert, den es nicht gibt, in gültiger Form.
        private string Pfad(string? veraendert, string? wert)
        {
            var pfad = weg.Muster;
            foreach (var name in weg.Parameternamen())
            {
                var einsetzen = Standardwert(name);
                if (name == veraendert)
                {
                    einsetzen = wert!;
                }

                var stelle = pfad.IndexOf('{' + name, StringComparison.Ordinal);
                var ende = pfad.IndexOf('}', stelle);
                pfad = pfad[..stelle] + einsetzen + pfad[(ende + 1)..];
            }

            return pfad;
        }

        private static string Standardwert(string name)
        {
            return name switch
            {
                "guid" => "7d9a3f10-7b6c-4c53-9a1d-2c2f4d0a1b11",
                "id" => "999999",
                _ => FehlendesZiel
            };
        }

        private static string FalscherWertFuer(string typ, string marke)
        {
            var istText = typ == "string";
            if (istText)
            {
                return "123";
            }

            return $"\"{marke}\"";
        }

        private static string GrosserKoerper(string marke)
        {
            var anfang = $"{{\"{marke}\":\"";
            var ende = "\"}";
            var fuellung = new string('a', GrenzeDesKoerpersInBytes + 1 - anfang.Length - ende.Length);
            return anfang + fuellung + ende;
        }

        private static string Beschriftung(string wurzel)
        {
            return wurzel switch
            {
                "" => "leer",
                "\"WERT\"" => "Text",
                "{\"WERT\":1}" => "unbekanntes Feld",
                _ => wurzel
            };
        }
    }
}
