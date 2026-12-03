namespace KanbanE.BL.Tests.Architektur;

// Leert Kommentare sowie Zeichen- und Stringliterale (normal, wörtlich, roh, interpoliert samt Löchern), damit Klammern darin die Tiefe
// der Typen nicht verschieben (ADR-0054). Lesart nach der C#-Sprachreferenz „Raw string literals“ und „String interpolation“ (learn.microsoft.com).
internal sealed class Quelltextlexer
{
    private const int KuerzesterRoherBegrenzer = 3;

    private readonly string _text;
    private readonly char[] _ergebnis;
    private int _stelle;

    private Quelltextlexer(string text)
    {
        _text = text;
        _ergebnis = text.ToCharArray();
    }

    public static string OhneKommentareUndLiterale(string quelltext)
    {
        var lexer = new Quelltextlexer(quelltext);
        lexer.LiesCode(istLoch: false);
        return new string(lexer._ergebnis);
    }

    private void LiesCode(bool istLoch)
    {
        var klammertiefe = 0;
        while (_stelle < _text.Length)
        {
            var lochEndetHier = istLoch && klammertiefe == 0 && IstEndeDesLochs();
            if (lochEndetHier)
            {
                return;
            }

            klammertiefe += LiesBaustein();
        }
    }

    private bool IstEndeDesLochs()
    {
        var zeichen = _text[_stelle];
        var istFormatangabe = zeichen == ':' && Zeichen(_stelle + 1) != ':' && Zeichen(_stelle - 1) != ':';
        return zeichen == '}' || istFormatangabe;
    }

    private int LiesBaustein()
    {
        var anfang = _stelle;
        var istLiteralOderKommentar = LiesLiteralOderKommentar();
        if (istLiteralOderKommentar)
        {
            Leere(anfang);
            return 0;
        }

        var zeichen = _text[_stelle];
        _stelle++;
        return Klammerwirkung(zeichen);
    }

    private bool LiesLiteralOderKommentar()
    {
        if (BeginntMit("//"))
        {
            UeberspringeBisZeilenende();
            return true;
        }

        if (BeginntMit("/*"))
        {
            UeberspringeBlockkommentar();
            return true;
        }

        if (BeginntPraeprozessorzeile())
        {
            UeberspringeBisZeilenende();
            return true;
        }

        if (_text[_stelle] == '\'')
        {
            LiesZeichenliteral();
            return true;
        }

        var beginntString = BeginntString();
        if (beginntString)
        {
            LiesString();
        }

        return beginntString;
    }

    internal static int Klammerwirkung(char zeichen)
    {
        return zeichen switch
        {
            '{' or '(' or '[' => 1,
            '}' or ')' or ']' => -1,
            _ => 0
        };
    }

    // „#region Peter's“ ist kein Zeichenliteral: eine Zeile, deren erstes Zeichen außer Leerraum ein # ist, trägt nur Direktive und Text.
    private bool BeginntPraeprozessorzeile()
    {
        if (_text[_stelle] != '#')
        {
            return false;
        }

        var stelle = _stelle - 1;
        while (Zeichen(stelle) is ' ' or '\t')
        {
            stelle--;
        }

        return Zeichen(stelle) is '\n' or '\0';
    }

    private void UeberspringeBisZeilenende()
    {
        while (_stelle < _text.Length && _text[_stelle] != '\n')
        {
            _stelle++;
        }
    }

    private void UeberspringeBlockkommentar()
    {
        var ende = _text.IndexOf("*/", _stelle + 2, StringComparison.Ordinal);
        if (ende < 0)
        {
            _stelle = _text.Length;
            return;
        }

        _stelle = ende + 2;
    }

    private void LiesZeichenliteral()
    {
        _stelle++;
        var istMaskiert = Zeichen(_stelle) == '\\';
        if (istMaskiert)
        {
            _stelle += 2;
        }

        while (_stelle < _text.Length && _text[_stelle] != '\'')
        {
            _stelle++;
        }

        _stelle++;
    }

    private bool BeginntString()
    {
        var stelle = _stelle;
        while (Zeichen(stelle) is '$' or '@')
        {
            stelle++;
        }

        return Zeichen(stelle) == '"';
    }

    private void LiesString()
    {
        var dollarzeichen = 0;
        var istWoertlich = false;
        while (_text[_stelle] != '"')
        {
            var istDollar = _text[_stelle] == '$';
            if (istDollar)
            {
                dollarzeichen++;
            }
            else
            {
                istWoertlich = true;
            }

            _stelle++;
        }

        var anfuehrungszeichen = ZaehleFolge('"');
        var istRoh = !istWoertlich && anfuehrungszeichen >= KuerzesterRoherBegrenzer;
        if (istRoh)
        {
            LiesRohstring(anfuehrungszeichen, dollarzeichen);
            return;
        }

        LiesEinfachenString(istWoertlich, istInterpoliert: dollarzeichen > 0);
    }

    // Roh: Ende ist die erste Folge von mindestens so vielen Anführungszeichen wie am Anfang; ein Loch öffnen so viele Klammern, wie Dollarzeichen
    // vorangehen, kürzere Folgen sind Inhalt.
    private void LiesRohstring(int anfuehrungszeichen, int dollarzeichen)
    {
        _stelle += anfuehrungszeichen;
        while (_stelle < _text.Length)
        {
            var istEnde = ZaehleFolge('"') >= anfuehrungszeichen;
            if (istEnde)
            {
                _stelle += anfuehrungszeichen;
                return;
            }

            var klammern = ZaehleFolge('{');
            var oeffnetLoch = dollarzeichen > 0 && klammern >= dollarzeichen;
            if (oeffnetLoch)
            {
                _stelle += klammern;
                LiesLoch(schliessendeKlammern: dollarzeichen);
                continue;
            }

            _stelle += Math.Max(klammern, 1);
        }
    }

    private void LiesEinfachenString(bool istWoertlich, bool istInterpoliert)
    {
        _stelle++;
        while (_stelle < _text.Length)
        {
            var zeichen = _text[_stelle];
            var istMaskierung = BeginntMaskierung(istWoertlich, istInterpoliert);
            if (istMaskierung)
            {
                _stelle += 2;
                continue;
            }

            if (zeichen == '"')
            {
                _stelle++;
                return;
            }

            _stelle++;
            var oeffnetLoch = istInterpoliert && zeichen == '{';
            if (oeffnetLoch)
            {
                LiesLoch(schliessendeKlammern: 1);
            }
        }
    }

    private bool BeginntMaskierung(bool istWoertlich, bool istInterpoliert)
    {
        var istRueckstrichfolge = !istWoertlich && _text[_stelle] == '\\';
        var istVerdoppeltesAnfuehrungszeichen = istWoertlich && BeginntMit("\"\"");
        var istVerdoppelteKlammer = istInterpoliert && BeginntMit("{{");
        return istRueckstrichfolge || istVerdoppeltesAnfuehrungszeichen || istVerdoppelteKlammer;
    }

    private void LiesLoch(int schliessendeKlammern)
    {
        LiesCode(istLoch: true);
        var vorhandeneKlammern = ZaehleFolge('}');
        _stelle += Math.Min(schliessendeKlammern, vorhandeneKlammern);
    }

    private void Leere(int anfang)
    {
        var ende = Math.Min(_stelle, _text.Length);
        for (var stelle = anfang; stelle < ende; stelle++)
        {
            var istZeilenwechsel = _ergebnis[stelle] == '\n';
            if (!istZeilenwechsel)
            {
                _ergebnis[stelle] = ' ';
            }
        }
    }

    private bool BeginntMit(string folge)
    {
        return string.CompareOrdinal(_text, _stelle, folge, 0, folge.Length) == 0;
    }

    private int ZaehleFolge(char zeichen)
    {
        var anzahl = 0;
        while (Zeichen(_stelle + anzahl) == zeichen)
        {
            anzahl++;
        }

        return anzahl;
    }

    private char Zeichen(int stelle)
    {
        var liegtImText = stelle >= 0 && stelle < _text.Length;
        if (!liegtImText)
        {
            return '\0';
        }

        return _text[stelle];
    }
}
