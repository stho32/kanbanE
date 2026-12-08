using KanbanE.AcceptanceTests.Testsprache.Boards;

namespace KanbanE.AcceptanceTests.Testfaelle.Boards;

[TestFixture]
[Category("Akzeptanz")]
public sealed class BoardUmbenennenApiTests
{
    [Test]
    public async Task Wenn_Mi_Entwicklung_umbenennt_dann_bleiben_Adresse_und_Aufgabennummern()
    {
        await using var board = await BoardUmbenennen.GegebenEntwicklungAsync();
        await board.GegebenZwoelfAufgabenAsync();
        await board.GegebenMiHatEntwicklungBenutztAsync();

        await board.WennMiDenTitelSpeichertAsync(" Bau ", "Bau");

        await board.DannHeisstEntwicklungAsync("Bau");
        await board.DannBleibenDieAufgabennummernAsync();
    }

    [Test]
    public async Task Wenn_der_Superadmin_ohne_eigenes_Boardrecht_umbenennt_dann_gilt_der_neue_Titel()
    {
        await using var board = await BoardUmbenennen.GegebenEntwicklungAsync();

        await board.WennDerSuperadminDenTitelSpeichertAsync("Bau");

        await board.DannHeisstEntwicklungAsync("Bau");
    }

    [Test]
    public async Task Wenn_der_Titel_schon_auf_einem_anderen_Board_steht_dann_bleiben_beide_Adressen()
    {
        await using var board = await BoardUmbenennen.GegebenEntwicklungAsync();
        await board.GegebenMiHatBauAngelegtAsync();

        await board.WennMiDenTitelSpeichertAsync("Bau", "Bau");

        await board.DannHeisstEntwicklungAsync("Bau");
        await board.DannHeisstBauWeiterhinBauAsync();
    }

    [Test]
    public async Task Wenn_die_Sitzung_kein_Administrationsrecht_hat_dann_wird_vor_dem_Titel_abgewiesen()
    {
        await BoardUmbenennen.PruefeZugangsgrenzeAsync();
    }

    [Test]
    public async Task Wenn_Form_Groesse_oder_Titel_nicht_stimmen_dann_bleibt_der_Titel()
    {
        await using var board = await BoardUmbenennen.GegebenEntwicklungAsync();

        await board.DannWerdenUngueltigeSpeicherdatenAbgewiesenAsync();
        await board.DannHeisstEntwicklungAsync("Entwicklung");
        await board.DannPassenGueltigeTitelBisZurGroessengrenzeAsync();
    }

    [Test]
    public async Task Wenn_Mi_umbenennt_dann_bleibt_der_Weckruf_im_Board_und_der_Titel_aus_dem_Protokoll()
    {
        await BoardUmbenennen.PruefeWeckrufUndProtokollAsync();
    }
}
