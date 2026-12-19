using System.Text.Json;
using NodaTime;
using NodaTime.Serialization.SystemTextJson;

namespace ColdArchiver.Utils;

public class ColdArchiverJsonSerializer
{
    
    public static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions()
    {
        WriteIndented = true,
    }.ConfigureForNodaTime(DateTimeZoneProviders.Tzdb);

    public static string Serialize<T>(T obj)
    {
        return JsonSerializer.Serialize(obj, typeof(T), JsonOptions);
    }

    
}