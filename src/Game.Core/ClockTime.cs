using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Game.Core;

/// <summary>A minute on the night of the case. Hours run past 24 so a case can cross midnight.</summary>
[JsonConverter(typeof(ClockTimeJsonConverter))]
public readonly record struct ClockTime(int Minutes) : IComparable<ClockTime>
{
    private const int MaxHour = 35;

    public static ClockTime Parse(string text) =>
        TryParse(text, out var time) ? time : throw new FormatException("Time must look like 21:05.");

    public static bool TryParse(string? text, out ClockTime time)
    {
        time = default;
        var parts = text?.Split(':');
        if (parts is not [{ Length: 2 } hourText, { Length: 2 } minuteText]
            || !int.TryParse(hourText, NumberStyles.None, CultureInfo.InvariantCulture, out var hour)
            || !int.TryParse(minuteText, NumberStyles.None, CultureInfo.InvariantCulture, out var minute)
            || hour > MaxHour || minute > 59)
        {
            return false;
        }

        time = new ClockTime(hour * 60 + minute);
        return true;
    }

    public int CompareTo(ClockTime other) => Minutes.CompareTo(other.Minutes);
    public override string ToString() => $"{Minutes / 60:00}:{Minutes % 60:00}";

    public static bool operator <(ClockTime a, ClockTime b) => a.Minutes < b.Minutes;
    public static bool operator >(ClockTime a, ClockTime b) => a.Minutes > b.Minutes;
    public static bool operator <=(ClockTime a, ClockTime b) => a.Minutes <= b.Minutes;
    public static bool operator >=(ClockTime a, ClockTime b) => a.Minutes >= b.Minutes;
    public static int operator -(ClockTime a, ClockTime b) => a.Minutes - b.Minutes;
}

public sealed class ClockTimeJsonConverter : JsonConverter<ClockTime>
{
    public override ClockTime Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options) =>
        reader.TokenType == JsonTokenType.String && ClockTime.TryParse(reader.GetString(), out var time)
            ? time
            : throw new JsonException("Time must look like \"21:05\".");

    public override void Write(Utf8JsonWriter writer, ClockTime value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.ToString());
}
