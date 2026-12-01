using System.Text.Json.Serialization.Metadata;
using Microsoft.AspNetCore.OpenApi;

namespace KanbanE.Web.Api;

internal static class Schemanamen
{
    // Der Standard nimmt nur den Typnamen: zwei verschachtelte Typen gleichen Namens teilten sich dann ein Schema.
    public static string? Vergebe(JsonTypeInfo typ)
    {
        var name = OpenApiOptions.CreateDefaultSchemaReferenceId(typ);
        if (name is null || typ.Type.DeclaringType is not { } umgebung)
        {
            return name;
        }

        return umgebung.Name + name;
    }
}
