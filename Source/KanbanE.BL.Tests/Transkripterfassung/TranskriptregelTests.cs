using KanbanE.BL.Transkripterfassung;

namespace KanbanE.BL.Tests.Transkripterfassung;

// B0956 (R00098 K2): alle sechs Fälle Vorgabe an/aus × Board-Wert an/aus/ungesetzt, jeder mit erwartetem Wert und erwarteter Quelle.
public sealed class TranskriptregelTests
{
    [TestCase(true, null, true, Transkriptquelle.Vorgabe)]
    [TestCase(false, null, false, Transkriptquelle.Vorgabe)]
    [TestCase(true, true, true, Transkriptquelle.Board)]
    [TestCase(true, false, false, Transkriptquelle.Board)]
    [TestCase(false, true, true, Transkriptquelle.Board)]
    [TestCase(false, false, false, Transkriptquelle.Board)]
    public void Wirksam_nimmt_den_Board_Wert_vor_der_Vorgabe_und_nennt_die_Quelle(bool vorgabe, bool? boardwert, bool erfasst, Transkriptquelle quelle)
    {
        var wirksam = Transkriptregel.Wirksam(vorgabe, boardwert);

        Assert.That(wirksam, Is.EqualTo(new WirksamerTranskriptwert(erfasst, quelle, vorgabe)), "die Vorgabe der Instanz steht in jeder Auflösung mit, auch wenn das Board einen eigenen Wert hat");
    }
}
