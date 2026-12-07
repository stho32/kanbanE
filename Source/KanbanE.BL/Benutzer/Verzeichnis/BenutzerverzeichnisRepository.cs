using KanbanE.BL.Datenzugriff;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.Benutzer.Verzeichnis;

public sealed class BenutzerverzeichnisRepository(string verbindungszeichenfolge) : IBenutzerverzeichnis
{
    private const string Listenfilter = """
          FROM dbo.Benutzer b
          JOIN dbo.Person   p ON p.Id = b.PersonId
         WHERE @MitSuchtext = 0
            OR CHARINDEX(@Suchtext, p.Name        COLLATE Latin1_General_100_CI_AI_SC) > 0
            OR CHARINDEX(@Suchtext, p.Kuerzel     COLLATE Latin1_General_100_CI_AI_SC) > 0
            OR CHARINDEX(@Suchtext, b.Anmeldename COLLATE Latin1_General_100_CI_AI_SC) > 0
        """;

    private const string LiesListenseite = """
        SELECT p.Kuerzel, p.Name, b.Anmeldename, b.MussPasswortAendern, b.AngelegtAm, b.Id, b.GeloeschtAm, b.IstSuperadmin
        """ + "\n" + Listenfilter + "\n" + """
         ORDER BY CASE
                      WHEN b.GeloeschtAm IS NULL
                      THEN 0
                      ELSE 1
                  END,
                  p.Name    COLLATE Latin1_General_100_CI_AS_SC,
                  p.Kuerzel COLLATE Latin1_General_BIN2
        OFFSET @Ueberspringen ROWS
         FETCH NEXT @ProSeite ROWS ONLY;
        """;

    private const string ZaehleListe = """
        SELECT COUNT(*)
        """ + "\n" + Listenfilter;

    private const string SucheKuerzelOderName = """
        SELECT TOP (@Hoechstens)
               p.Kuerzel, p.Name
          FROM dbo.Benutzer b
          JOIN dbo.Person   p ON p.Id = b.PersonId
         WHERE b.GeloeschtAm IS NULL
           AND (CHARINDEX(@Suchtext, p.Kuerzel COLLATE Latin1_General_100_CI_AS_SC) = 1
            OR CHARINDEX(@Suchtext, p.Name    COLLATE Latin1_General_100_CI_AI_SC) > 0)
         ORDER BY CASE
                      WHEN p.Kuerzel = @Suchtext COLLATE Latin1_General_100_CI_AS_SC THEN 0
                      ELSE 1
                  END,
                  p.Name    COLLATE Latin1_General_100_CI_AS_SC,
                  p.Kuerzel COLLATE Latin1_General_BIN2;
        """;

    private readonly SqlZugriff _sql = new();

    public Task<Benutzerverzeichnisseite> LiesSeiteAsync(string suchtext, long ueberspringen, int proSeite, CancellationToken ct)
    {
        // Ob gesucht wird, entscheidet C#: der Vergleich mit N'' hängt in SQL an der Kollation und hielte unsichtbare Zeichen (U+2060) für leer.
        var mitSuchtext = suchtext.Length > 0;
        Abfrageparameter[] parameter = [new("@Suchtext", suchtext), new("@MitSuchtext", mitSuchtext), new("@Ueberspringen", ueberspringen), new("@ProSeite", proSeite)];
        return _sql.MitVerbindungAsync(verbindungszeichenfolge, sql => LiesSeiteMitGesamtzahlAsync(sql, parameter, ct), ct);
    }

    public Task<Benutzersuchzeilen> SucheAsync(string suchtext, int hoechstensZeilen, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@Suchtext", suchtext), new("@Hoechstens", hoechstensZeilen)];
        return _sql.MitVerbindungAsync(verbindungszeichenfolge, sql => SucheGezaehltAsync(sql, parameter, ct), ct);
    }

    private static async Task<Benutzerverzeichnisseite> LiesSeiteMitGesamtzahlAsync(SqlVerbindung sql, Abfrageparameter[] parameter, CancellationToken ct)
    {
        sql.ZaehleGelieferteZeilen();
        var zeilen = await sql.LiesAsync(LiesListenseite, parameter, LiesVerzeichniszeile, ct);
        var gesamt = await sql.LiesAsync(ZaehleListe, parameter, leser => leser.GetInt32(0), ct);
        var lesemass = new Lesemass(sql.GelieferteAbfragen(), sql.GelieferteZeilen());
        return new Benutzerverzeichnisseite(zeilen, gesamt.Single(), lesemass);
    }

    private static async Task<Benutzersuchzeilen> SucheGezaehltAsync(SqlVerbindung sql, Abfrageparameter[] parameter, CancellationToken ct)
    {
        sql.ZaehleGelieferteZeilen();
        var zeilen = await sql.LiesAsync(SucheKuerzelOderName, parameter, LiesSuchzeile, ct);
        var lesemass = new Lesemass(sql.GelieferteAbfragen(), sql.GelieferteZeilen());
        return new Benutzersuchzeilen(zeilen, lesemass);
    }

    private static Verzeichniszeile LiesVerzeichniszeile(SqlDataReader leser)
    {
        DateTimeOffset? geloeschtAm = null;
        var istGeloescht = !leser.IsDBNull(6);
        if (istGeloescht)
        {
            geloeschtAm = leser.GetDateTimeOffset(6);
        }

        return new(leser.GetString(0), leser.GetString(1), leser.GetString(2), leser.GetBoolean(3), leser.GetDateTimeOffset(4), leser.GetInt32(5),
            geloeschtAm, leser.GetBoolean(7));
    }

    private static Suchzeile LiesSuchzeile(SqlDataReader leser) => new(leser.GetString(0), leser.GetString(1));
}
