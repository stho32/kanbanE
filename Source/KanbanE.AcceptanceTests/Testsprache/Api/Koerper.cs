using System.Text;

namespace KanbanE.AcceptanceTests.Testsprache.Api;

// Probekörper als Bytes: rohe ungültige UTF-8-Folgen lassen sich nicht als C#-Text schreiben.
internal static class Koerper
{
    public static byte[] Text(string json) => Encoding.UTF8.GetBytes(json);

    public static byte[] MitRohenBytes(string vorher, string hex, string nachher) =>
        [.. Text(vorher), .. Convert.FromHexString(hex.Replace(" ", "", StringComparison.Ordinal)), .. Text(nachher)];
}
