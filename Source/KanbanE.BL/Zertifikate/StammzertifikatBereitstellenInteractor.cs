using KanbanE.BL.Start;

namespace KanbanE.BL.Zertifikate;

public static class StammzertifikatBereitstellenInteractor
{
    public static Stammzertifikatabruf Lies(IZertifikatsablage ablage)
    {
        try
        {
            return new(Stammzertifikat.Lies(ablage), null);
        }
        catch (ZertifikateNichtVerfuegbarException)
        {
            return new(null, "nicht-lesbar");
        }
        catch (StartVerweigertException)
        {
            return new(null, "ungueltig");
        }
    }
}
