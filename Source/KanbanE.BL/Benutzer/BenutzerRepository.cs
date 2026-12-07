using KanbanE.BL.Benutzer.Anlegen;
using KanbanE.BL.Benutzer.Anmeldungseinrichten;
using KanbanE.BL.Benutzer.Anmelden;
using KanbanE.BL.Benutzer.Aendern;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.Personen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.Benutzer;

public sealed partial class BenutzerRepository : IBenutzerRepository, IPasswortaenderungsRepository
{
    private const int EindeutigerIndexVerletzt = 2601;
    private const int EindeutigerSchluesselVerletzt = 2627;
    private const string IndexGenauEinSuperadmin = "UX_Benutzer_EinSuperadmin";

    private const string ZaehleSuperadmins = """
        SELECT COUNT(*)
          FROM dbo.Benutzer
         WHERE IstSuperadmin = 1
        """;

    private const string SperreUndZaehleSuperadmins = """
        SELECT COUNT(*)
          FROM dbo.Benutzer WITH (UPDLOCK, HOLDLOCK)
         WHERE IstSuperadmin = 1
        """;

    private const string LegeSuperadminAn = """
        INSERT INTO dbo.Benutzer (PersonId, Anmeldename, PasswortHash, IstSuperadmin, MussPasswortAendern, AngelegtAm)
             VALUES (@PersonId, @Anmeldename, @PasswortHash, 1, 0, @AngelegtAm)
        """;

    private const string LegeBenutzerAn = """
        DECLARE @Angelegt TABLE (Id INT NOT NULL);

        INSERT INTO dbo.Benutzer (PersonId, Anmeldename, PasswortHash, IstSuperadmin, MussPasswortAendern, AngelegtAm, AngelegtVonBenutzerId)
             OUTPUT INSERTED.Id INTO @Angelegt
             VALUES (@PersonId, @Anmeldename, @PasswortHash, 0, 1, @AngelegtAm, @AngelegtVonBenutzerId);

        SELECT Id
          FROM @Angelegt;
        """;

    private const string EreignisartAngelegt = "benutzer.angelegt";
    private const string EreignisartAnmeldungEingerichtet = "benutzer.anmeldung-eingerichtet";
    private const string SchluesselDesAnmeldenamens = "UQ_Benutzer_Anmeldename";
    private const string SchluesselDerPerson = "UQ_Benutzer_Person";

    // Ein Ereignis nennt nur Ids und das Merkmal der Wiedereinrichtung, nie Kürzel, Anmeldename, Name oder Hash (ADR-0049).
    private const string EreigniswertErsteinrichtung = """{"wiedereingerichtet":false}""";

    private const string LegeSitzungDesSuperadminsAn = """
        INSERT INTO dbo.Sitzung (IdHash, BenutzerId, Beginn, ZuletztGesehen, Ablauf)
             SELECT @IdHash, Id, @Beginn, @Beginn, @Ablauf
               FROM dbo.Benutzer
              WHERE IstSuperadmin = 1
        """;

    private const string LiesSitzungNachIdHash = """
        SELECT b.Id, b.Anmeldename, p.Kuerzel, b.IstSuperadmin, s.ZuletztGesehen, s.Ablauf, p.Id, b.MussPasswortAendern
          FROM dbo.Sitzung s
          JOIN dbo.Benutzer b ON b.Id = s.BenutzerId
          JOIN dbo.Person p ON p.Id = b.PersonId
         WHERE s.IdHash = CAST(@IdHash AS CHAR(64))
           AND b.GeloeschtAm IS NULL
        """;

    private const string VermerkeZuletztGesehen = """
        UPDATE dbo.Sitzung
           SET ZuletztGesehen = @ZuletztGesehen
         WHERE IdHash = CAST(@IdHash AS CHAR(64))
        """;

    private const string LiesBenutzerNachAnmeldename = """
        SELECT Id, Anmeldename, PasswortHash
          FROM dbo.Benutzer
         WHERE Anmeldename = @Anmeldename
           AND GeloeschtAm IS NULL
        """;

    private const string LoescheSitzungNachIdHash = """
        DELETE FROM dbo.Sitzung
              WHERE IdHash = CAST(@IdHash AS CHAR(64))
        """;

    private const string LoescheAbgelaufeneSitzungen = """
        DELETE FROM dbo.Sitzung
              WHERE Ablauf         <= @Jetzt
                 OR ZuletztGesehen <= @LeerlaufendeVor
        """;

    private const string LegeSitzungAn = """
        INSERT INTO dbo.Sitzung (IdHash, BenutzerId, Beginn, ZuletztGesehen, Ablauf)
             VALUES (@IdHash, @BenutzerId, @Beginn, @Beginn, @Ablauf)
        """;

    private const string ErsetzeHashWennUnveraendert = """
        UPDATE dbo.Benutzer
           SET PasswortHash = @Neu
         WHERE Id = @Id
           AND GeloeschtAm IS NULL
           AND CONVERT(VARBINARY(200), PasswortHash) = CONVERT(VARBINARY(200), CAST(@Alt AS VARCHAR(200)))
        """;

    private const string SperreBenutzerWennHashUnveraendert = """
        SELECT Id
          FROM dbo.Benutzer WITH (UPDLOCK)
         WHERE Id = @Id
           AND GeloeschtAm IS NULL
           AND CONVERT(VARBINARY(200), PasswortHash) = CONVERT(VARBINARY(200), CAST(@Erwartet AS VARCHAR(200)))
        """;

    private readonly string _verbindungszeichenfolge;
    private readonly SqlZugriff _zugriff = new();
    private readonly PersonenRepository _personen = new();

    public BenutzerRepository(string verbindungszeichenfolge)
    {
        _verbindungszeichenfolge = verbindungszeichenfolge;
    }

    public async Task<bool> IstSuperadminVorhandenAsync(CancellationToken ct)
    {
        var anzahl = await _zugriff.MitVerbindungAsync(_verbindungszeichenfolge, async verbindung =>
        {
            var zeilen = await verbindung.LiesAsync(ZaehleSuperadmins, [], leser => leser.GetInt32(0), ct);
            return zeilen[0];
        }, ct);
        return anzahl > 0;
    }

    public async Task<Festlegeergebnis> LegeSuperadminMitSitzungAnAsync(Passworthash hash, NeueSitzung sitzung, CancellationToken ct)
    {
        try
        {
            return await _zugriff.MitVerbindungAsync(_verbindungszeichenfolge, verbindung =>
                verbindung.InTransaktionAsync(transaktion => LegeAnWennKeinerBestehtAsync(transaktion, hash, sitzung, ct), ct), ct);
        }
        catch (SqlException ausnahme) when (IstSuperadminInzwischenVorhanden(ausnahme))
        {
            return Festlegeergebnis.Abgeschlossen;
        }
    }

    public async Task<Anlegeausgang> LegeBenutzerMitPersonAnAsync(NeuerBenutzer neu, CancellationToken ct)
    {
        try
        {
            return await _zugriff.MitVerbindungAsync(_verbindungszeichenfolge, verbindung =>
                verbindung.InTransaktionAsync(transaktion => LegePersonUndBenutzerAnAsync(transaktion, neu, ct), ct), ct);
        }
        catch (SqlException ausnahme) when (VergebenerSchluesselAus(ausnahme) is Anlegeausgang vergeben)
        {
            return vergeben;
        }
    }

    public async Task<GespeicherteSitzung?> LiesSitzungAsync(string idHash, CancellationToken ct)
    {
        var parameter = new List<Abfrageparameter> { new("@IdHash", idHash) };
        var zeilen = await _zugriff.MitVerbindungAsync(_verbindungszeichenfolge, verbindung =>
            verbindung.LiesAsync(LiesSitzungNachIdHash, parameter, LiesGespeicherteSitzung, ct), ct);
        return zeilen.SingleOrDefault();
    }

    public async Task VermerkeZuletztGesehenAsync(string idHash, DateTimeOffset zeitpunkt, CancellationToken ct)
    {
        var parameter = new List<Abfrageparameter> { new("@IdHash", idHash), new("@ZuletztGesehen", zeitpunkt) };
        await _zugriff.MitVerbindungAsync(_verbindungszeichenfolge, verbindung =>
            verbindung.FuehreAusAsync(VermerkeZuletztGesehen, parameter, ct), ct);
    }

    public async Task<Anmeldekandidat?> LiesAnmeldekandidatAsync(string anmeldename, CancellationToken ct)
    {
        var parameter = new List<Abfrageparameter> { new("@Anmeldename", anmeldename) };
        var zeilen = await _zugriff.MitVerbindungAsync(_verbindungszeichenfolge, verbindung =>
            verbindung.LiesAsync(LiesBenutzerNachAnmeldename, parameter, LiesAnmeldekandidat, ct), ct);
        return zeilen.SingleOrDefault();
    }

    public Task<bool> TauscheSitzungAsync(int benutzerId, Passworthash erwartet, NeueSitzung neu, string? alterIdHash, CancellationToken ct)
    {
        return _zugriff.MitVerbindungAsync(_verbindungszeichenfolge, verbindung =>
            verbindung.InTransaktionAsync(transaktion => TauscheInTransaktionAsync(transaktion, benutzerId, erwartet, neu, alterIdHash, ct), ct), ct);
    }

    public async Task<bool> LoescheSitzungAsync(string idHash, CancellationToken ct)
    {
        var parameter = new List<Abfrageparameter> { new("@IdHash", idHash) };
        var anzahlGeloescht = await _zugriff.MitVerbindungAsync(_verbindungszeichenfolge, verbindung =>
            verbindung.FuehreAusAsync(LoescheSitzungNachIdHash, parameter, ct), ct);
        return anzahlGeloescht > 0;
    }

    public async Task<bool> ErsetzePasswortHashAsync(int benutzerId, Passworthash alt, Passworthash neu, CancellationToken ct)
    {
        var parameter = new List<Abfrageparameter> { new("@Id", benutzerId), new("@Alt", alt.Wert), new("@Neu", neu.Wert) };
        var anzahlErsetzt = await _zugriff.MitVerbindungAsync(_verbindungszeichenfolge, verbindung =>
            verbindung.FuehreAusAsync(ErsetzeHashWennUnveraendert, parameter, ct), ct);
        return anzahlErsetzt > 0;
    }

    private static async Task<bool> TauscheInTransaktionAsync(SqlTransaktion transaktion, int benutzerId, Passworthash erwartet, NeueSitzung neu, string? alterIdHash, CancellationToken ct)
    {
        var gesperrt = await transaktion.LiesAsync(SperreBenutzerWennHashUnveraendert, [new Abfrageparameter("@Id", benutzerId), new("@Erwartet", erwartet.Wert)], leser => leser.GetInt32(0), ct);
        var hashHatSichGeaendert = gesperrt.Count == 0;
        if (hashHatSichGeaendert)
        {
            return false;
        }

        var kommtMitAlterSitzung = alterIdHash is not null;
        if (kommtMitAlterSitzung)
        {
            await transaktion.FuehreAusAsync(LoescheSitzungNachIdHash, [new Abfrageparameter("@IdHash", alterIdHash!)], ct);
        }

        var abgelaufen = new List<Abfrageparameter> { new("@Jetzt", neu.Beginn), new("@LeerlaufendeVor", neu.Beginn - Sitzungswert.Leerlauf) };
        await transaktion.FuehreAusAsync(LoescheAbgelaufeneSitzungen, abgelaufen, ct);
        var sitzungsdaten = new List<Abfrageparameter>
        {
            new("@IdHash", neu.IdHash),
            new("@BenutzerId", benutzerId),
            new("@Beginn", neu.Beginn),
            new("@Ablauf", neu.Ablauf)
        };
        await transaktion.FuehreAusAsync(LegeSitzungAn, sitzungsdaten, ct);
        return true;
    }

    private async Task<Anlegeausgang> LegePersonUndBenutzerAnAsync(SqlTransaktion transaktion, NeuerBenutzer neu, CancellationToken ct)
    {
        var person = new NeuePerson(neu.Angaben.Kuerzel, neu.Angaben.Name, Personenart.Mensch, neu.AngelegtAm, neu.AngelegtVonBenutzerId);
        var personId = await _personen.LegeAnAsync(transaktion, person, ct);
        var benutzer = new List<Abfrageparameter>
        {
            new("@PersonId", personId),
            new("@Anmeldename", neu.Angaben.Anmeldename),
            new("@PasswortHash", neu.Hash.Wert),
            new("@AngelegtAm", neu.AngelegtAm),
            new("@AngelegtVonBenutzerId", neu.AngelegtVonBenutzerId)
        };
        var benutzerIds = await transaktion.LiesAsync(LegeBenutzerAn, benutzer, leser => leser.GetInt32(0), ct);
        await new BenutzerEreignisRepository().AnhaengenAsync(transaktion, EreignisartAngelegt, benutzerIds.Single(), neu.AngelegtVonBenutzerId,
            "{}", neu.AngelegtAm, ct);
        return Anlegeausgang.BenutzerAngelegt;
    }

    // Die Benutzerzeile einer bestehenden Person samt Ereignis, in der Transaktion des Aufrufers, der die Person gesperrt hält (R00059, ADR-0051).
    // Die Sperre liegt auf der Person; sie hält keinen anderen Anmeldenamen und kein „Benutzer anlegen“ an. Der Schlüssel auf Anmeldename und Person
    // ist das Netz: jede andere Verletzung bleibt eine Ausnahme, sie ist kein „vergeben“.
    internal async Task<Anmeldungsanlage> RichteAnmeldungEinAsync(SqlTransaktion transaktion, NeueAnmeldung anmeldung, CancellationToken ct)
    {
        List<Abfrageparameter> parameter =
        [
            new("@PersonId", anmeldung.PersonId),
            new("@Anmeldename", anmeldung.Anmeldename),
            new("@PasswortHash", anmeldung.Hash.Wert),
            new("@AngelegtAm", anmeldung.EingerichtetAm),
            new("@AngelegtVonBenutzerId", anmeldung.EingerichtetVonBenutzerId)
        ];
        try
        {
            var benutzerIds = await transaktion.LiesAsync(LegeBenutzerAn, parameter, leser => leser.GetInt32(0), ct);
            var benutzerId = benutzerIds.Single();
            await new BenutzerEreignisRepository().AnhaengenAsync(transaktion, EreignisartAnmeldungEingerichtet, benutzerId,
                anmeldung.EingerichtetVonBenutzerId, EreigniswertErsteinrichtung, anmeldung.EingerichtetAm, ct);
            return new Anmeldungsanlage.Angelegt(benutzerId);
        }
        catch (SqlException ausnahme) when (VerletzterSchluesselBeimEinrichtenAus(ausnahme) is Anmeldungsanlage vergeben)
        {
            return vergeben;
        }
    }

    private static Anmeldungsanlage? VerletzterSchluesselBeimEinrichtenAus(SqlException ausnahme)
    {
        foreach (SqlError fehler in ausnahme.Errors)
        {
            var nenntAnmeldename = SqlEindeutigkeitsverletzung.NenntSchluessel(fehler.Number, fehler.Message, SchluesselDesAnmeldenamens);
            if (nenntAnmeldename)
            {
                return new Anmeldungsanlage.AnmeldenameVergeben();
            }

            var nenntPerson = SqlEindeutigkeitsverletzung.NenntSchluessel(fehler.Number, fehler.Message, SchluesselDerPerson);
            if (nenntPerson)
            {
                return new Anmeldungsanlage.HatBenutzer();
            }
        }

        return null;
    }

    private static Anlegeausgang? VergebenerSchluesselAus(SqlException ausnahme)
    {
        foreach (SqlError fehler in ausnahme.Errors)
        {
            var vergeben = Schluesselverletzung.Zuordnen(fehler.Number, fehler.Message);
            if (vergeben is not null)
            {
                return vergeben;
            }
        }

        return null;
    }

    private async Task<Festlegeergebnis> LegeAnWennKeinerBestehtAsync(SqlTransaktion transaktion, Passworthash hash, NeueSitzung sitzung, CancellationToken ct)
    {
        var superadmins = await transaktion.LiesAsync(SperreUndZaehleSuperadmins, [], leser => leser.GetInt32(0), ct);
        var bestandSchonEiner = superadmins[0] > 0;
        if (bestandSchonEiner)
        {
            return Festlegeergebnis.Abgeschlossen;
        }

        var person = new NeuePerson(Superadmin.Kuerzel, Superadmin.Name, Personenart.Mensch, sitzung.Beginn, null);
        var personId = await _personen.LegeAnAsync(transaktion, person, ct);
        var benutzer = new List<Abfrageparameter>
        {
            new("@PersonId", personId),
            new("@Anmeldename", Superadmin.Anmeldename),
            new("@PasswortHash", hash.Wert),
            new("@AngelegtAm", sitzung.Beginn)
        };
        await transaktion.FuehreAusAsync(LegeSuperadminAn, benutzer, ct);

        var sitzungsdaten = new List<Abfrageparameter>
        {
            new("@IdHash", sitzung.IdHash),
            new("@Beginn", sitzung.Beginn),
            new("@Ablauf", sitzung.Ablauf)
        };
        await transaktion.FuehreAusAsync(LegeSitzungDesSuperadminsAn, sitzungsdaten, ct);
        return Festlegeergebnis.Festgelegt;
    }

    private static bool IstSuperadminInzwischenVorhanden(SqlException ausnahme)
    {
        return ausnahme.Errors.Cast<SqlError>().Any(IstVerletzungDesSuperadminIndex);
    }

    private static bool IstVerletzungDesSuperadminIndex(SqlError fehler)
    {
        var istEindeutigkeitVerletzt = fehler.Number is EindeutigerIndexVerletzt or EindeutigerSchluesselVerletzt;
        var nenntSuperadminIndex = fehler.Message.Contains(IndexGenauEinSuperadmin, StringComparison.Ordinal);
        return istEindeutigkeitVerletzt && nenntSuperadminIndex;
    }

    private static Anmeldekandidat LiesAnmeldekandidat(SqlDataReader leser)
    {
        return new Anmeldekandidat(leser.GetInt32(0), leser.GetString(1), new Passworthash(leser.GetString(2)));
    }

    private static GespeicherteSitzung LiesGespeicherteSitzung(SqlDataReader leser)
    {
        return new GespeicherteSitzung(
            leser.GetInt32(0),
            leser.GetString(1),
            leser.GetString(2),
            leser.GetBoolean(3),
            leser.GetFieldValue<DateTimeOffset>(4),
            leser.GetFieldValue<DateTimeOffset>(5),
            leser.GetBoolean(7),
            leser.GetInt32(6));
    }
}
