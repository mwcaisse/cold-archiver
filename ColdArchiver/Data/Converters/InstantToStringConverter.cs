using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using NodaTime;
using NodaTime.Text;

namespace ColdArchiver.Data.Converters;

public class InstantToStringConverter : ValueConverter<Instant, string>
{
    private static readonly InstantPattern Pattern =
        InstantPattern.CreateWithInvariantCulture(
            "uuuu'-'MM'-'dd'T'HH':'mm':'ss'.'fffffff'Z'");
    
    public InstantToStringConverter() : base(
        instant => Pattern.Format(instant),
        text => Pattern.Parse(text).Value
    )
    {
        
    }
}