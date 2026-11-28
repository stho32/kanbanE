using System.Text.RegularExpressions;
using KanbanE.BL.Personen;

namespace KanbanE.BL.Benutzer.Anlegen;

public static partial class Benutzerangabenregel
{
    private const int HoechstlaengeNameInUtf16Einheiten = 200;
    private const string AnmeldenameUngueltig = "anmeldename.ungueltig";
    private const string KuerzelUngueltig = "kuerzel.ungueltig";
    private const string NameUngueltig = "name.ungueltig";
    private const string PasswortZuKurz = "passwort.zu-kurz";
    private const string PasswortZuLang = "passwort.zu-lang";

    public static Angabenpruefung Pruefe(Benutzerrohangaben roh)
    {
        var anmeldenameIstGueltig = AsciiMitAlphanumerischemRandBis64().IsMatch(roh.Anmeldename);
        if (!anmeldenameIstGueltig)
        {
            return Ungueltig(AnmeldenameUngueltig);
        }

        var kuerzelIstGueltig = Kuerzelregel.IstGueltig(roh.Kuerzel);
        if (!kuerzelIstGueltig)
        {
            return Ungueltig(KuerzelUngueltig);
        }

        var name = roh.Name.Trim();
        var nameIstGueltig = IstGueltigerName(name);
        if (!nameIstGueltig)
        {
            return Ungueltig(NameUngueltig);
        }

        var passwortfehler = FehlercodeDesPassworts(roh.Passwort);
        if (passwortfehler is not null)
        {
            return Ungueltig(passwortfehler);
        }

        return new Angabenpruefung(new Benutzerangaben(roh.Anmeldename, roh.Kuerzel, name), null);
    }

    private static bool IstGueltigerName(string name)
    {
        var hatErlaubteLaenge = name.Length is > 0 and <= HoechstlaengeNameInUtf16Einheiten;
        var hatSteuerzeichen = name.Any(char.IsControl);
        return hatErlaubteLaenge && !hatSteuerzeichen;
    }

    private static string? FehlercodeDesPassworts(string passwort)
    {
        var pruefung = Passwortregel.Pruefe(passwort);
        switch (pruefung)
        {
            case Passwortpruefung.Gueltig:
                return null;
            case Passwortpruefung.ZuKurz:
                return PasswortZuKurz;
            case Passwortpruefung.ZuLang:
                return PasswortZuLang;
            default:
                throw new ArgumentOutOfRangeException(nameof(passwort), pruefung, "Unbekannte Passwortprüfung.");
        }
    }

    private static Angabenpruefung Ungueltig(string fehlercode)
    {
        return new Angabenpruefung(null, fehlercode);
    }

    [GeneratedRegex(@"\A[A-Za-z0-9](?:[A-Za-z0-9._-]{0,62}[A-Za-z0-9])?\z", RegexOptions.CultureInvariant)]
    private static partial Regex AsciiMitAlphanumerischemRandBis64();
}
