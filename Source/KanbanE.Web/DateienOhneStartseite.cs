using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Primitives;

namespace KanbanE.Web;

/// <summary>Reicht die eingebetteten Dateien durch, bis auf die Startseite: sie kommt nur versioniert aus <see cref="Startseite"/>.</summary>
internal sealed class DateienOhneStartseite : IFileProvider
{
    private readonly IFileProvider _dateien;

    public DateienOhneStartseite(IFileProvider dateien)
    {
        _dateien = dateien;
    }

    public IFileInfo GetFileInfo(string unterpfad)
    {
        var istStartseite = unterpfad.TrimStart('/').Equals(Startseite.Dateiname, StringComparison.OrdinalIgnoreCase);
        if (istStartseite)
        {
            return new NotFoundFileInfo(Startseite.Dateiname);
        }

        return _dateien.GetFileInfo(unterpfad);
    }

    public IDirectoryContents GetDirectoryContents(string unterpfad)
    {
        return _dateien.GetDirectoryContents(unterpfad);
    }

    public IChangeToken Watch(string filter)
    {
        return _dateien.Watch(filter);
    }
}
