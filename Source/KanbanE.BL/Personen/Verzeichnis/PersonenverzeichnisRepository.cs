using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Personen.Zustand;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.Personen.Verzeichnis;

public sealed class PersonenverzeichnisRepository(string verbindungszeichenfolge) : IPersonenverzeichnis
{
    private const byte BeideArten = 0;
    private const byte OhneFilter = 0;
    private const byte MitOffenerAnmeldung = 1;
    private const byte OhneOffeneAnmeldung = 2;
    private const byte NurAktiveAgenten = 3;
    private const byte NurStillgelegte = 4;

    // Suchtext als Parameter in CHARINDEX statt LIKE: %, _ und [ bleiben gewöhnliche Zeichen. Ob gesucht wird, entscheidet
    // @MitSuchtext, nicht ein Vergleich mit N'': ein Zeichen ohne Kollationsgewicht (U+2060) wäre dort gleich leer.
    // Die vier Filter zerlegen die Menge (@Filter 1 bis 4): jede Person steht in genau einem, „Alle“ (0) zeigt alle.
    // Der Filter endet mitten in der Suchbedingung: die Zweige schließen sie je für sich — der Anmeldename steht nur im Zweig des Superadmin (Matrix I0233 S1).
    private const string Filter = """
         WHERE (@Art = 0
             OR p.Art = @Art)
           AND (@Filter = 0
             OR (@Filter = 1
                 AND p.StillgelegtAm IS NULL
                 AND p.Art = 1
                 AND b.Id IS NOT NULL
                 AND b.GeloeschtAm IS NULL)
             OR (@Filter = 2
                 AND p.StillgelegtAm IS NULL
                 AND p.Art = 1
                 AND (b.Id IS NULL
                   OR b.GeloeschtAm IS NOT NULL))
             OR (@Filter = 3
                 AND p.StillgelegtAm IS NULL
                 AND p.Art = 2)
             OR (@Filter = 4
                 AND p.StillgelegtAm IS NOT NULL))
           AND (@MitSuchtext = 0
             OR CHARINDEX(@Suchtext, p.Name    COLLATE Latin1_General_100_CI_AS_SC) > 0
             OR CHARINDEX(@Suchtext, p.Kuerzel COLLATE Latin1_General_100_CI_AS_SC) > 0
        """;

    private const string SucheEndetBeiNameUndKuerzel = "        )";

    private const string SucheEndetBeimAnmeldenamen = """
             OR CHARINDEX(@Suchtext, b.Anmeldename COLLATE Latin1_General_100_CI_AS_SC) > 0)
        """;

    private const string Listenkopf = """
        SELECT p.Id, p.Kuerzel, p.Name, p.Art,
               CAST(CASE
                        WHEN b.Id IS NULL
                        THEN 0
                        ELSE 1
                    END AS BIT) AS MitBenutzer,
               CASE
                   WHEN p.StillgelegtAm IS NULL
                   THEN 0
                   ELSE 1
               END AS Zustand
          FROM dbo.Person p
          LEFT JOIN dbo.Benutzer b ON b.PersonId = p.Id
        """;

    private const string Listenende = """
         ORDER BY p.Name    COLLATE Latin1_General_100_CI_AS_SC,
                  p.Kuerzel COLLATE Latin1_General_100_BIN2
        OFFSET @Ueberspringen ROWS
         FETCH NEXT @ProSeite ROWS ONLY;
        """;

    private const string ZaehleKopf = """
        SELECT COUNT(*)
          FROM dbo.Person p
          LEFT JOIN dbo.Benutzer b ON b.PersonId = p.Id
        """;

    private const string LiesListenseite = Listenkopf + "\n" + Filter + "\n" + SucheEndetBeiNameUndKuerzel + "\n" + Listenende;

    private const string ZaehleListe = ZaehleKopf + "\n" + Filter + "\n" + SucheEndetBeiNameUndKuerzel + ";";

    private const string LiesListenseiteMitAnmeldenamensuche = Listenkopf + "\n" + Filter + "\n" + SucheEndetBeimAnmeldenamen + "\n" + Listenende;

    private const string ZaehleListeMitAnmeldenamensuche = ZaehleKopf + "\n" + Filter + "\n" + SucheEndetBeimAnmeldenamen + ";";

    // Kürzel bestehen nur aus Kleinbuchstaben und Ziffern: der Anfang wird binär mit dem invariant kleingeschriebenen Suchtext verglichen.
    private const string SucheKuerzelOderName = """
        SELECT TOP (@Hoechstens)
               p.Kuerzel, p.Name, p.Art,
               CAST(CASE
                        WHEN b.Id IS NULL
                        THEN 0
                        ELSE 1
                    END AS BIT) AS MitBenutzer
          FROM dbo.Person p
          LEFT JOIN dbo.Benutzer b ON b.PersonId = p.Id
         WHERE p.StillgelegtAm IS NULL
           AND (CHARINDEX(@Kuerzelanfang, p.Kuerzel COLLATE Latin1_General_100_BIN2) = 1
            OR CHARINDEX(@Suchtext,      p.Name    COLLATE Latin1_General_100_CI_AS_SC) > 0)
         ORDER BY CASE
                      WHEN p.Kuerzel = @Kuerzelanfang COLLATE Latin1_General_100_BIN2
                      THEN 0
                      WHEN CHARINDEX(@Kuerzelanfang, p.Kuerzel COLLATE Latin1_General_100_BIN2) = 1
                      THEN 1
                      ELSE 2
                  END,
                  p.Name    COLLATE Latin1_General_100_CI_AS_SC,
                  p.Kuerzel COLLATE Latin1_General_100_BIN2;
        """;

    private readonly SqlZugriff _sql = new();

    public Task<Personenseite> LiesSeiteAsync(Personenlistenform form, CancellationToken ct)
    {
        Abfrageparameter[] parameter =
        [
            new("@Suchtext", form.Suchtext), new("@MitSuchtext", form.Suchtext.Length > 0), new("@Art", ArtAlsZahl(form.Art)),
            new("@Filter", FilterAlsZahl(form.Filter)),
            new("@Ueberspringen", form.Ueberspringen), new("@ProSeite", form.ProSeite)
        ];
        var (liesSeite, zaehle) = AbfragenFuer(form.Suchbereich);
        return _sql.MitVerbindungAsync(verbindungszeichenfolge, sql => LiesSeiteMitGesamtzahlAsync(sql, liesSeite, zaehle, parameter, ct), ct);
    }

    public Task<Personensuchzeilen> SucheAsync(string suchtext, int hoechstensZeilen, CancellationToken ct)
    {
        Abfrageparameter[] parameter =
        [
            new("@Suchtext", suchtext), new("@Kuerzelanfang", suchtext.ToLowerInvariant()), new("@Hoechstens", hoechstensZeilen)
        ];
        return _sql.MitVerbindungAsync(verbindungszeichenfolge, sql => SucheGezaehltAsync(sql, parameter, ct), ct);
    }

    // Kein Zweig fällt auf einen Vorgabewert: ein unbekannter Suchbereich bricht ab, statt den Anmeldenamen zu öffnen.
    private static (string LiesSeite, string Zaehle) AbfragenFuer(Suchbereich suchbereich) => suchbereich switch
    {
        Suchbereich.NameUndKuerzel => (LiesListenseite, ZaehleListe),
        Suchbereich.NameKuerzelUndAnmeldename => (LiesListenseiteMitAnmeldenamensuche, ZaehleListeMitAnmeldenamensuche),
        _ => throw new ArgumentOutOfRangeException(nameof(suchbereich), suchbereich, "Unbekannter Suchbereich der Personenliste.")
    };

    private static byte ArtAlsZahl(Personenart? art)
    {
        if (art is Personenart gewaehlt)
        {
            return (byte)gewaehlt;
        }

        return BeideArten;
    }

    private static byte FilterAlsZahl(Personenfilter filter) => filter switch
    {
        Personenfilter.Alle => OhneFilter,
        Personenfilter.MitAnmeldung => MitOffenerAnmeldung,
        Personenfilter.OhneAnmeldung => OhneOffeneAnmeldung,
        Personenfilter.Agenten => NurAktiveAgenten,
        Personenfilter.Stillgelegte => NurStillgelegte,
        _ => throw new ArgumentOutOfRangeException(nameof(filter), filter, "Unbekannter Filter der Personenliste.")
    };

    private static async Task<Personenseite> LiesSeiteMitGesamtzahlAsync(SqlVerbindung sql, string liesSeite, string zaehle, Abfrageparameter[] parameter,
        CancellationToken ct)
    {
        sql.ZaehleGelieferteZeilen();
        var gelesen = await sql.LiesAsync(liesSeite, parameter, LiesPersonenzeile, ct);
        var gesamt = await sql.LiesAsync(zaehle, parameter, leser => leser.GetInt32(0), ct);
        var lesezaehlung = new Lesezaehlung(sql.GelieferteAbfragen(), sql.GelieferteZeilen());
        return new Personenseite(gelesen.Select(zeile => zeile.Zeile), gelesen.Select(zeile => zeile.PersonId), gesamt.Single(), lesezaehlung);
    }

    private static async Task<Personensuchzeilen> SucheGezaehltAsync(SqlVerbindung sql, Abfrageparameter[] parameter, CancellationToken ct)
    {
        sql.ZaehleGelieferteZeilen();
        var treffer = await sql.LiesAsync(SucheKuerzelOderName, parameter, LiesPersonentreffer, ct);
        var lesezaehlung = new Lesezaehlung(sql.GelieferteAbfragen(), sql.GelieferteZeilen());
        return new Personensuchzeilen(treffer, lesezaehlung);
    }

    private static (Personenzeile Zeile, int PersonId) LiesPersonenzeile(SqlDataReader leser) =>
        (new Personenzeile(leser.GetString(1), leser.GetString(2), (Personenart)leser.GetByte(3), leser.GetBoolean(4), (Personenzustand)leser.GetInt32(5)),
            leser.GetInt32(0));

    private static Personentreffer LiesPersonentreffer(SqlDataReader leser) =>
        new(leser.GetString(0), leser.GetString(1), (Personenart)leser.GetByte(2), leser.GetBoolean(3));
}
