using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace KanbanE.BL.Dateisystem;

internal static class WindowsEndpfad
{
    internal static string? LiesWennVorhanden(string pfad)
    {
        const uint leseAttribute = 0x80;
        const uint offenTeilen = 7;
        const uint vorhandenenOeffnen = 3;
        const uint verzeichnisOeffnen = 0x02000000;
        using var griff = CreateFileW(pfad, leseAttribute, offenTeilen, IntPtr.Zero,
            vorhandenenOeffnen, verzeichnisOeffnen, IntPtr.Zero);
        if (griff.IsInvalid)
        {
            var fehler = Marshal.GetLastPInvokeError();
            if (fehler is 2 or 3)
            {
                return null;
            }
            throw new IOException("Endpfad konnte nicht geöffnet werden.");
        }

        var text = new StringBuilder(32768);
        var laenge = GetFinalPathNameByHandleW(griff, text, (uint)text.Capacity, 0);
        if (laenge == 0 || laenge >= text.Capacity)
        {
            throw new IOException("Endpfad konnte nicht gelesen werden.");
        }

        var endpfad = text.ToString();
        return endpfad.StartsWith(@"\\?\", StringComparison.Ordinal) ? endpfad[4..] : endpfad;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern SafeFileHandle CreateFileW(string dateiname, uint zugriff, uint freigabe,
        IntPtr sicherheit, uint modus, uint attribute, IntPtr vorlage);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern uint GetFinalPathNameByHandleW(SafeFileHandle griff, StringBuilder pfad,
        uint zeichen, uint format);
}
