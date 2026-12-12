using System.Globalization;
using NodaTime;
using NodaTime.Calendars;

namespace BlobBridge.Models;

/// <summary>
/// Rich date/time information for template rendering
/// </summary>
public class DateTimeInfo
{
    private readonly ZonedDateTime _zonedDateTime;
    private readonly LocalDateTime _localDateTime;

    public DateTimeInfo(ZonedDateTime zonedDateTime)
    {
        _zonedDateTime = zonedDateTime;
        _localDateTime = zonedDateTime.LocalDateTime;
    }

    public DateTimeInfo(Instant instant, DateTimeZone zone)
    {
        _zonedDateTime = instant.InZone(zone);
        _localDateTime = _zonedDateTime.LocalDateTime;
    }

    public DateTimeInfo() : this(SystemClock.Instance.GetCurrentInstant(), DateTimeZone.Utc)
    {
    }

    // Year formats
    public int Year => _localDateTime.Year;
    public string YYYY => _localDateTime.Year.ToString("D4");
    public string YY => (_localDateTime.Year % 100).ToString("D2");

    // Month formats
    public int Month => _localDateTime.Month;
    public string MM => _localDateTime.Month.ToString("D2");
    public string M => _localDateTime.Month.ToString();
    public string MonthName => _localDateTime.Month switch
    {
        1 => "January", 2 => "February", 3 => "March", 4 => "April",
        5 => "May", 6 => "June", 7 => "July", 8 => "August",
        9 => "September", 10 => "October", 11 => "November", 12 => "December",
        _ => ""
    };
    public string MonthNameShort => _localDateTime.Month switch
    {
        1 => "Jan", 2 => "Feb", 3 => "Mar", 4 => "Apr",
        5 => "May", 6 => "Jun", 7 => "Jul", 8 => "Aug",
        9 => "Sep", 10 => "Oct", 11 => "Nov", 12 => "Dec",
        _ => ""
    };

    // Day formats
    public int Day => _localDateTime.Day;
    public string DD => _localDateTime.Day.ToString("D2");
    public string D => _localDateTime.Day.ToString();

    // Hour formats
    public int Hour => _localDateTime.Hour;
    public string HH => _localDateTime.Hour.ToString("D2");
    public string H => _localDateTime.Hour.ToString();

    // Minute formats
    public int Minute => _localDateTime.Minute;
    public string mm => _localDateTime.Minute.ToString("D2");
    public string m => _localDateTime.Minute.ToString();

    // Second formats
    public int Second => _localDateTime.Second;
    public string ss => _localDateTime.Second.ToString("D2");
    public string s => _localDateTime.Second.ToString();

    // Week
    public int WeekOfYear
    {
        get
        {
            var calendar = WeekYearRules.Iso;
            return calendar.GetWeekOfWeekYear(_localDateTime.Date);
        }
    }
    public string WW => WeekOfYear.ToString("D2");

    // Day of week
    public string DayOfWeek => _localDateTime.DayOfWeek.ToString();
    public string DayOfWeekShort => _localDateTime.DayOfWeek.ToString()[..3];
    public int DayOfWeekNumber => (int)_localDateTime.DayOfWeek;

    // Quarter
    public int Quarter => (_localDateTime.Month - 1) / 3 + 1;
    public string Q => Quarter.ToString();

    // ISO 8601 formats
    public string Date => ISO8601Date;
    public string ISO8601Date => _localDateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    public string ISO8601DateTime => _localDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture);
    public string ISO8601Full => ISO8601DateTime +
        (_zonedDateTime.Offset == NodaTime.Offset.Zero ? "Z" : _zonedDateTime.Offset.ToString("+HH:mm", CultureInfo.InvariantCulture));

    // Unix timestamp
    public long UnixTimestamp => _zonedDateTime.ToInstant().ToUnixTimeSeconds();
    public long UnixTimestampMillis => _zonedDateTime.ToInstant().ToUnixTimeMilliseconds();

    // Timezone
    public string TimeZone => _zonedDateTime.Zone.Id;
    public string Offset => _zonedDateTime.Offset.ToString();

    // Useful composite formats
    public string DatePath => $"{YYYY}/{MM}/{DD}";
    public string DateTimePath => $"{YYYY}/{MM}/{DD}/{HH}";
    public string YearMonth => $"{YYYY}-{MM}";
    public string YearMonthDay => $"{YYYY}-{MM}-{DD}";
    public string Timestamp => $"{YYYY}{MM}{DD}_{HH}{mm}{ss}";
}
