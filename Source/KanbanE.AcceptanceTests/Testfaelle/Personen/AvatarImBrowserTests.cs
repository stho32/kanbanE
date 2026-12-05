using KanbanE.AcceptanceTests.Testsprache.Personen;

namespace KanbanE.AcceptanceTests.Testfaelle.Personen;

[TestFixture]
[Category("Akzeptanz")]
public sealed class AvatarImBrowserTests
{
    [Test, Description("R00090 K1")]
    public Task Wenn_ein_Fuellzeichen_voransteht_dann_zeigt_der_Avatar_M_und_der_Name_bleibt_unveraendert() =>
        PruefeAvatareAsync([
            ("pa", "\u115FMira Imhof", "M"),
            ("pf", "\u1160Mira Imhof", "M"),
            ("pg", "\u3164Mira Imhof", "M"),
            ("ph", "\uFFA0Mira Imhof", "M"),
            ("pi", "\u2800Mira Imhof", "M")
        ]);

    [Test, Description("R00090 K2")]
    public Task Wenn_mehrere_unsichtbare_Zeichen_voranstehen_dann_zeigt_der_Avatar_K() =>
        PruefeAvatareAsync([
            ("pb", "\u3164\u2800\uFFA0Kai Lenz", "K"),
            ("pf", "\u3164 \u200B\u2800Kai Lenz", "K")
        ]);

    [Test, Description("R00090 K3")]
    public Task Wenn_nach_Fuellzeichen_eine_sichtbare_Einheit_folgt_dann_zeigt_der_Avatar_das_ganze_Graphem() =>
        PruefeAvatareAsync([
            ("pc", "\u3164e\u0301mile Roth", "E\u0301"),
            ("pd", "\u3164\U0001F1E9\U0001F1EA Team", "\U0001F1E9\U0001F1EA"),
            ("pf", "\u115F\uAE40\uBBFC\uC218", "\uAE40"),
            ("pg", "\u3164\u0301Mira Imhof", "M")
        ]);

    [Test, Description("R00090 K4")]
    public Task Wenn_der_Name_nichts_Sichtbares_enthaelt_dann_steht_ein_Fragezeichen_im_Avatar() =>
        PruefeAvatareAsync([
            ("pe", "\u115F\u1160", "?"),
            ("pf", "\u3164 \u2800", "?")
        ]);

    [Test, Description("R00090 K5")]
    public Task Wenn_der_Name_sichtbar_beginnt_dann_bleibt_der_Avatar_wie_bisher() =>
        PruefeAvatareAsync([
            ("pf", "Jonas Bauer", "J"),
            ("pg", "mira Imhof", "M"),
            ("ph", "Ömer Kaya", "Ö")
        ], istAltwert: false);

    private static async Task PruefeAvatareAsync(
        (string Kuerzel, string Name, string Avatar)[] personen, bool istAltwert = true)
    {
        await using var welt = await Avatarwelt.GegebenAsync();
        foreach (var (kuerzel, name, _) in personen)
        {
            await welt.GegebenPersonAsync(kuerzel, name, istAltwert);
        }

        await using var browser = await welt.WennMiPersonenOeffnetAsync();

        using var pruefungen = Assert.EnterMultipleScope();
        foreach (var (kuerzel, name, avatar) in personen)
        {
            var zeile = await browser.Personen.LiesPersonAsync(kuerzel);
            Assert.That(zeile, Is.EqualTo((avatar, name, kuerzel, "Agent", "true")), kuerzel);
        }
    }
}
