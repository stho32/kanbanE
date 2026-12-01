using System.Text;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Benutzer;

internal static class NotwegSzenario
{
    public const string AltesPasswort = "altes-passwort-0815";
    public const string Schalter = "--superadmin-passwort";

    public static Task<AnmeldenUndAbmelden> GegebenEingerichtetAsync() =>
        AnmeldenUndAbmelden.GegebenBenutzerMitPasswortAsync("mi", "mi", superadminPasswort: AltesPasswort);

    public static Task<NotwegTreiber.Befehlsausgang> WennDoppeltEingegebenAsync(AnmeldenUndAbmelden lauf, string passwort,
        IReadOnlyDictionary<string, string>? umgebung = null) =>
        WennEingabeAsync(lauf.Konfiguration, $"{passwort}\n{passwort}\n", umgebung);

    public static Task<NotwegTreiber.Befehlsausgang> WennEingabeAsync(Testkonfiguration konfiguration, string eingabe,
        IReadOnlyDictionary<string, string>? umgebung = null) =>
        NotwegTreiber.FahreAsync(konfiguration, Encoding.UTF8.GetBytes(eingabe), [Schalter], umgebung);

    public static Task<NotwegTreiber.Befehlsausgang> WennOhneGeschlosseneEingabeAufgerufenAsync(AnmeldenUndAbmelden lauf,
        string[] argumente) =>
        NotwegTreiber.FahreAsync(lauf.Konfiguration, null, argumente);
}
