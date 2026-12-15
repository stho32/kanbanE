using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Testumgebung;
using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben;

// R00144 (Nacharbeit 1, Härtung 1 des Security-Reviews, Angriffsmatrix I0036 H3): wird ein Sammelaufruf Opfer einer Verklemmung der Datenbank (Fehler 1205), antwortet das
// echte Programm nie 500. Die Verklemmung ist echt: eine zweite Verbindung mit höchster Priorität hält die Sperre auf der Labelzeile der Aufgabe, wartet, bis der Aufruf
// daran hängt, und verlangt dann die Aufgabenzeile, die der Aufruf hält. Einmal Opfer: der Aufruf wird wiederholt und gelingt (200). Zweimal Opfer: 409 sammel.konflikt, nichts geschrieben.
[TestFixture]
[Category("Akzeptanz")]
public sealed class SammelnVerklemmungTests
{
    private const string Marke = "ZZ-Verklemmung-I0036";

    [Test]
    public async Task H3_Wenn_der_Aufruf_einmal_Opfer_einer_Verklemmung_wird_dann_wiederholt_das_Programm_und_antwortet_200()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        await GegebenLoginTraegtEinLabelAsync(fall, mi);
        await using var gegner = await Verklemmer.StarteAsync(fall.Testdatenbank, fall.Login);

        var senden = fall.WennSammelGesendetWirdAsync(mi, AufgabeLesen.Sammelkoerper((fall.Login, $"\"titel\":\"{Marke}\",\"labels\":[\"team\"]")));
        await gegner.ErzwingeAsync(1);
        await gegner.BeendeAsync();
        var antwort = await senden;

        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        Assert.That(await fall.FelderbestandVonAsync(fall.Login), Does.StartWith("3|").And.Contain(Marke), "genau einmal geschrieben: Version 2 der Vorbereitung, 3 nach der Wiederholung");
        Assert.That(fall.Instanz.Konsolenprotokoll().Any(zeile => zeile.Ereignis == "sammel.verklemmt"), Is.True, "die Wiederholung steht im Protokoll");
        Assert.That(fall.Instanz.Konsolenprotokoll().Any(zeile => zeile.Ereignis == "anfrage.beantwortet" && zeile.Zahl("status") >= 500), Is.False);
    }

    [Test]
    public async Task H3_Wenn_auch_die_Wiederholung_Opfer_wird_dann_409_sammel_konflikt_und_nichts_geschrieben()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        await GegebenLoginTraegtEinLabelAsync(fall, mi);
        await using var gegner = await Verklemmer.StarteAsync(fall.Testdatenbank, fall.Login);

        var senden = fall.WennSammelGesendetWirdAsync(mi, AufgabeLesen.Sammelkoerper((fall.Login, $"\"titel\":\"{Marke}\",\"labels\":[\"team\"]")));
        await gegner.ErzwingeAsync(2);
        await gegner.BeendeAsync();
        var antwort = await senden;

        Assert.That((antwort.Status, antwort.Inhalt), Is.EqualTo((409, """{"fehler":"sammel.konflikt"}""")));
        Assert.That(await fall.FelderbestandVonAsync(fall.Login), Does.StartWith("2|").And.Not.Contain(Marke), "nur der Stand der Vorbereitung");
        Assert.That(fall.Instanz.Konsolenprotokoll().Any(zeile => zeile.Ereignis == "anfrage.beantwortet" && zeile.Zahl("status") >= 500), Is.False);
    }

    private static async Task GegebenLoginTraegtEinLabelAsync(AufgabeLesen fall, string mi)
    {
        var vorbereitung = await fall.WennSammelGesendetWirdAsync(mi, AufgabeLesen.Sammelkoerper((fall.Login, "\"labels\":[\"ui\"]")));
        Assert.That(vorbereitung.Status, Is.EqualTo(200), vorbereitung.Inhalt);
    }

    // Die zweite Verbindung: hält die Labelzeile der Aufgabe (mit höchster Verklemmungspriorität, damit der Aufruf das Opfer ist), wartet, bis eine Anfrage an ihr hängt, und fordert
    // dann die Aufgabenzeile an. Nach dem Opfer gibt sie die Aufgabenzeile über einen Sicherungspunkt wieder frei, behält aber die Labelzeile — so verklemmt auch die Wiederholung.
    private sealed class Verklemmer : IAsyncDisposable
    {
        private readonly string _datenbank;
        private readonly Guid _aufgabe;
        private readonly SqlConnection _verbindung;
        private readonly SqlTransaction _transaktion;
        private readonly int _sitzung;
        private bool _beendet;

        private Verklemmer(string datenbank, Guid aufgabe, SqlConnection verbindung, SqlTransaction transaktion, int sitzung)
        {
            _datenbank = datenbank;
            _aufgabe = aufgabe;
            _verbindung = verbindung;
            _transaktion = transaktion;
            _sitzung = sitzung;
        }

        public static async Task<Verklemmer> StarteAsync(string datenbank, Guid aufgabe)
        {
            var verbindung = new SqlConnection(datenbank);
            await verbindung.OpenAsync();
            var transaktion = (SqlTransaction)await verbindung.BeginTransactionAsync();
            await FuehreAusAsync(verbindung, transaktion, "SET DEADLOCK_PRIORITY HIGH;");
            await FuehreAusAsync(verbindung, transaktion, $"UPDATE dbo.AufgabeLabel SET Label = Label WHERE AufgabeId = '{aufgabe}';");
            await using var abfrage = new SqlCommand("SELECT @@SPID;", verbindung, transaktion);
            var sitzung = Convert.ToInt32(await abfrage.ExecuteScalarAsync());
            return new Verklemmer(datenbank, aufgabe, verbindung, transaktion, sitzung);
        }

        public async Task ErzwingeAsync(int verklemmungen)
        {
            for (var nr = 0; nr < verklemmungen; nr++)
            {
                await WarteBisEineAnfrageAnMirHaengtAsync();
                await FuehreAusAsync("SAVE TRANSACTION vor_aufgabe;");
                await FuehreAusAsync($"UPDATE dbo.Aufgabe SET Titel = Titel WHERE Id = '{_aufgabe}';");
                await FuehreAusAsync("ROLLBACK TRANSACTION vor_aufgabe;");
            }
        }

        public async Task BeendeAsync()
        {
            if (_beendet)
            {
                return;
            }

            _beendet = true;
            await _transaktion.RollbackAsync();
            await _verbindung.DisposeAsync();
        }

        public async ValueTask DisposeAsync() => await BeendeAsync();

        private async Task WarteBisEineAnfrageAnMirHaengtAsync()
        {
            var frist = DateTime.UtcNow.AddSeconds(60);
            while (DateTime.UtcNow < frist)
            {
                var wartende = await Datenbankleser.LiesIntAsync(_datenbank,
                    $"SELECT COUNT(*) FROM sys.dm_exec_requests WHERE blocking_session_id = {_sitzung};");
                if (wartende > 0)
                {
                    return;
                }

                await Task.Delay(50);
            }

            Assert.Fail("Keine Anfrage hängt an der Labelzeile: der Sammelaufruf erreichte das Schreiben der Labels nicht.");
        }

        private Task FuehreAusAsync(string sql) => FuehreAusAsync(_verbindung, _transaktion, sql);

        private static async Task FuehreAusAsync(SqlConnection verbindung, SqlTransaction transaktion, string sql)
        {
            await using var befehl = new SqlCommand(sql, verbindung, transaktion) { CommandTimeout = 120 };
            await befehl.ExecuteNonQueryAsync();
        }
    }
}
