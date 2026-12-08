using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace ChannelApp.Data;

public class UtcValueConverter : ValueConverter<DateTime, DateTime>
{
    public UtcValueConverter() 
        : base(
            v => v.Kind == DateTimeKind.Utc ? v : DateTime.SpecifyKind(v, DateTimeKind.Utc),
            v => DateTime.SpecifyKind(v, DateTimeKind.Utc))
    {
    }
}