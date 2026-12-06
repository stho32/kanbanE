using System.Text.RegularExpressions;

namespace KanbanE.BL.Anwendungsregister.Remotes;

// Die Basis eines Remotes (ADR-0050, Entscheidung 4-A): der Teil einer Klon-Adresse, den viele Anwendungen teilen. Agenten setzen sie
// ungesehen in `git clone -- <adresse>` ein; darum gilt eine Positivliste, nur ASCII, Schema nur in Kleinbuchstaben und ohne Normalisierung.
// Reihenfolge: Länge und Zeichen → Zugangsdaten → Form. Die Regexe sind mit \A…\z verankert (.NET-\Z und $ ließen einen Zeilenumbruch zu).
internal static partial class Remotebasis
{
    public const string Zugangsdaten = "remote.basis-zugangsdaten";
    public const string Ungueltig = "remote.basis-ungueltig";
    public const string ZugangsdatenMeldung = "Diese Adresse enthält Zugangsdaten. kanbanE speichert keine Passwörter oder Token; Agenten verwenden ihre eigenen Schlüssel. Trage die Adresse ohne Passwort oder Token ein.";

    private const int HoechstlaengeInZeichen = 500;
    private const string Https = "https://";
    private const string Ssh = "ssh://";
    private static readonly string[] Tokenpraefixe = ["ghp_", "gho_", "ghu_", "ghs_", "ghr_", "github_pat_", "glpat-"];

    private const string Bezeichnung = "[A-Za-z0-9]([A-Za-z0-9-]{0,61}[A-Za-z0-9])?";
    private const string Dnsname = Bezeichnung + @"(\." + Bezeichnung + ")*";
    private const string Benutzer = "[A-Za-z0-9_][A-Za-z0-9._-]{0,63}";
    private const string Port = "(:[1-9][0-9]{0,4})?";
    private const string Segmente = "([A-Za-z0-9_~+][A-Za-z0-9._~+-]{0,99}/)*";
    private const string Rechner = @"(?<name>" + Dnsname + @")|\[(?<ipv6>[0-9A-Fa-f:]+)\]";

    public static string? Pruefe(string text)
    {
        var hatErlaubteZeichenUndLaenge = text.Length is >= 1 and <= HoechstlaengeInZeichen && text.All(IstSichtbaresAscii);
        if (!hatErlaubteZeichenUndLaenge)
        {
            return Ungueltig;
        }

        var enthaeltZugangsdaten = EnthaeltZugangsdaten(text);
        if (enthaeltZugangsdaten)
        {
            return Zugangsdaten;
        }

        var istGueltig = HatFormMitGueltigemRechnerUndPort(text);
        if (istGueltig)
        {
            return null;
        }

        return Ungueltig;
    }

    private static bool IstSichtbaresAscii(char zeichen) => zeichen is >= '!' and <= '~';

    // https:// kennt keine Benutzerangabe, jede ist eine Zugangsdate; sonst zählt ein Doppelpunkt vor dem @ und ein Benutzer mit
    // bekanntem Token-Präfix. Das Schema wird hier ohne Beachtung der Schreibweise gelesen, damit der Mensch den richtigen Satz bekommt.
    private static bool EnthaeltZugangsdaten(string text)
    {
        var istHttps = text.StartsWith(Https, StringComparison.OrdinalIgnoreCase);
        var istSsh = text.StartsWith(Ssh, StringComparison.OrdinalIgnoreCase);
        var rest = text;
        if (istHttps)
        {
            rest = text[Https.Length..];
        }
        else if (istSsh)
        {
            rest = text[Ssh.Length..];
        }

        var endeDerAngabe = rest.IndexOf('/');
        if (endeDerAngabe >= 0)
        {
            rest = rest[..endeDerAngabe];
        }

        var beginnDesRechners = rest.LastIndexOf('@');
        if (beginnDesRechners < 0)
        {
            return false;
        }

        if (istHttps)
        {
            return true;
        }

        var benutzer = rest[..beginnDesRechners];
        var hatPasswort = benutzer.Contains(':');
        var istToken = Tokenpraefixe.Any(praefix => benutzer.StartsWith(praefix, StringComparison.OrdinalIgnoreCase));
        return hatPasswort || istToken;
    }

    private static bool HatFormMitGueltigemRechnerUndPort(string text)
    {
        var treffer = SshForm().Match(text);
        if (!treffer.Success)
        {
            treffer = HttpsForm().Match(text);
        }

        if (!treffer.Success)
        {
            return ScpForm().IsMatch(text);
        }

        var portText = treffer.Groups["port"].Value;
        var istPortGueltig = portText.Length == 0 || int.Parse(portText.AsSpan(1)) <= 65535;
        var ipv6 = treffer.Groups["ipv6"];
        var istRechnerGueltig = !ipv6.Success || IstIpv6Adresse(ipv6.Value);
        return istPortGueltig && istRechnerGueltig;
    }

    // Eine IPv6-Adresse als acht Gruppen aus bis zu vier Hexziffern, mit höchstens einem „::“ für mindestens eine Null-Gruppe.
    private static bool IstIpv6Adresse(string text)
    {
        var teile = text.Split("::");
        var hatKuerzung = teile.Length == 2;
        if (teile.Length > 2)
        {
            return false;
        }

        var gruppen = 0;
        foreach (var teil in teile)
        {
            if (teil.Length == 0)
            {
                continue;
            }

            var teilgruppen = teil.Split(':');
            if (teilgruppen.Any(gruppe => gruppe.Length is < 1 or > 4))
            {
                return false;
            }

            gruppen += teilgruppen.Length;
        }

        if (hatKuerzung)
        {
            return gruppen <= 7;
        }

        return gruppen == 8;
    }

    [GeneratedRegex(@"\Assh://(" + Benutzer + "@)?(" + Rechner + ")(?<port>" + Port + ")/" + Segmente + @"\z", RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture)]
    private static partial Regex SshForm();

    [GeneratedRegex(@"\Ahttps://(" + Rechner + ")(?<port>" + Port + ")/" + Segmente + @"\z", RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture)]
    private static partial Regex HttpsForm();

    [GeneratedRegex(@"\A" + Benutzer + "@" + Dnsname + ":" + Segmente + @"\z", RegexOptions.CultureInvariant)]
    private static partial Regex ScpForm();
}
