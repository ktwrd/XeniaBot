using System;
using System.ComponentModel;
using System.Globalization;
using System.Text;
using JetBrains.Annotations;

namespace XeniaBot.Shared;

[PublicAPI]
public class ProgramDetails
{
    public XeniaPlatform Platform { get; init; }

    /// <summary>
    /// Seconds since UTC Unix Epoch
    /// </summary>
    public long StartTimestamp { get; init; }

    /// <summary>
    /// Is Xenia running in debug mode?
    /// </summary>
    public bool Debug { get; init; }

    /// <summary>
    /// Can the user status be updated by this instance?
    /// </summary>
    public bool SetStatus { get; set; } = false;

    /// <summary>
    /// Unique tag identifying the instance in a cluster.
    /// </summary>
    public string? PlatformTag { get; set; }

    /// <summary>
    /// Version w/o build time
    /// <code>
    /// version[-DEBUG]
    /// </code>
    /// </summary>
    public string Version => FormatVersion();

    /// <summary>
    /// Formatted version (full-form) from <see cref="FormatVersionFull"/>
    /// </summary>
    public string VersionFull => FormatVersionFull();

    /// <summary>
    /// Date when the application was compiled.
    /// </summary>
    public DateTime VersionDate
        => VersionRaw == null
            ? VersionDateEpoch
            : VersionDateEpoch.AddDays(VersionRaw.Build).AddMinutes(VersionRaw.Revision);

    /// <summary>
    /// <see cref="VersionRaw"/> converted to a string
    /// </summary>
    public string? VersionRawString => VersionRaw?.ToString() ?? null;

    /// <summary>
    /// Underlying version from the Assembly
    /// </summary>
    public Version? VersionRaw { get; init; }

    /// <summary>
    /// Epoch for timestamped builds.
    /// </summary>
    public static readonly DateTime VersionDateEpoch = new(year: 2022, month: 1, day: 1, hour: 0, minute: 0, second: 0, kind: DateTimeKind.Utc);
    
    /// <summary>
    /// Format version like;
    /// <code>
    /// {version}[-DEBUG]
    /// </code>
    /// </summary>
    public string FormatVersion()
    {
        const string defaultValue = "unknown_version";
        const string debugAppend = "-DEBUG";
        if (!Debug) return VersionRawString ?? defaultValue;
        
        var s = new StringBuilder(VersionRawString ?? defaultValue);
        s.Append(debugAppend);
        return s.ToString();
    }

    /// <summary>
    /// Format version like <see cref="FormatVersion"/> but with the Build Timestamp appended.
    /// </summary>
    /// <remarks>
    /// Will only work for the Bot itself, since the Web Panel doesn't have timestamped builds.
    /// </remarks>
    public string FormatVersionFull()
    {
        if (VersionRaw == null || VersionRaw.Build <= 365) return Version;

        var sb = new StringBuilder(Version);
        sb.Append(' ');
        sb.Append('(');
        sb.AppendFormat(CultureInfo.InvariantCulture, "{0:yyyy/MM/dd HH:mm:ss}", VersionDate);
        sb.Append(')');
        return sb.ToString();
    }

    public TimeSpan CalculateUptime() => CalculateUptime(DateTimeOffset.UtcNow);
    public TimeSpan CalculateUptime(DateTimeOffset now)
    {
        var start = DateTimeOffset.FromUnixTimeSeconds(StartTimestamp);
        return now - start;
    }
    
    public string FormatUptime()
    {
        var diff = CalculateUptime();
        var sb = new StringBuilder();

        var hours = Convert.ToInt32(Math.Floor(diff.TotalHours));
        
        if (hours > 0)
        {
            sb.Append(hours.ToString("D", CultureInfo.InvariantCulture));
            sb.Append("hr");
        }

        if (diff.Minutes > 0)
        {
            if (sb.Length != 0) sb.Append(' ');
            sb.Append(diff.Minutes.ToString("D", CultureInfo.InvariantCulture));
            sb.Append('m');
        }

        if (diff.Seconds > 0)
        {
            if (sb.Length != 0) sb.Append(' ');
            sb.Append(diff.Seconds.ToString("D", CultureInfo.InvariantCulture));
            sb.Append('s');
        }
        
        return sb.ToString();
    }
}

public enum XeniaPlatform
{
    Unknown = -1,
    [Description("Web Panel")]
    WebPanel,
    Bot,
}