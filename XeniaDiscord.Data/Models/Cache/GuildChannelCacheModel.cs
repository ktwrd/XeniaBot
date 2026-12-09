using Discord;
using System.ComponentModel.DataAnnotations;
// ReSharper disable PropertyCanBeMadeInitOnly.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable UnusedMember.Global

namespace XeniaDiscord.Data.Models.Cache;

// TODO this should point to GuildChannelSnapshotModel, like what's done in GuildRoleCacheModel
public class GuildChannelCacheModel
{
    public const string TableName = "Cache_GuildChannel";
    
    public GuildChannelCacheModel()
    {
        ChannelId = "0";
        GuildId = "0";
        Name = string.Empty;
        Kind = GuildChannelCacheKind.Unknown;

        RecordCreatedAt = DateTime.UtcNow;
        RecordUpdatedAt = RecordCreatedAt;
        GuildCache = null!;
    }

    public GuildChannelCacheModel(IGuildChannel channel) : this()
    {
        ChannelId = channel.Id.ToString();
        GuildId = channel.GuildId.ToString();
        FromExisting(channel);
    }

    // ReSharper disable once MemberCanBePrivate.Global
    public void FromExisting(IGuildChannel? channel)
    {
        ArgumentNullException.ThrowIfNull(channel);
        ChannelId = channel.Id.ToString();
        GuildId = channel.GuildId.ToString();
        Name = string.IsNullOrWhiteSpace(channel.Name?.Trim()) ? string.Empty : channel.Name.Trim();
        Kind = GuildChannelCacheKind.Unknown;
        IsSpoilerChannel = channel.Flags.HasFlag(ChannelFlags.IsSpoilerChannel);

        if (channel is ITextChannel textChannel)
        {
            Kind |= GuildChannelCacheKind.Text;
            IsNsfw = textChannel.IsNsfw;
        }
        if (channel is IVoiceChannel)
            Kind |= GuildChannelCacheKind.Voice;
        if (channel is IStageChannel)
            Kind |= GuildChannelCacheKind.Stage;
        if (channel is IThreadChannel)
            Kind |= GuildChannelCacheKind.Thread;
        if (channel is INewsChannel)
            Kind |= GuildChannelCacheKind.News;
        if (channel is ICategoryChannel)
            Kind |= GuildChannelCacheKind.Category;
        if (channel is IForumChannel)
            Kind |= GuildChannelCacheKind.Forum;
        if (channel is IMediaChannel)
            Kind |= GuildChannelCacheKind.Media;
    }

    /// <summary>
    /// Channel Id (ulong as string)
    /// </summary>
    [MaxLength(DbGlobals.ulongMaxLength)]
    public string ChannelId { get; set; }
    
    /// <summary>
    /// Guild Id (ulong as string)
    /// </summary>
    /// <remarks>
    /// Foreign Key to <see cref="GuildCacheModel.Id"/>
    /// </remarks>
    [MaxLength(DbGlobals.ulongMaxLength)]
    public string GuildId { get; set; }

    /// <summary>
    /// Channel Name
    /// </summary>
    [MaxLength(100)]
    public string Name { get; set; }

    /// <summary>
    /// Shorthand for
    /// <code>!string.IsNullOrWhitespace(Name?.Trim())</code>
    /// </summary>
    // ReSharper disable once ConditionalAccessQualifierIsNonNullableAccordingToAPIContract
    public bool HasChannelName() => !string.IsNullOrWhiteSpace(Name?.Trim());

    /// <summary>
    /// What kind of channel is this? (flags)
    /// </summary>
    public GuildChannelCacheKind Kind { get; set; }
    
    /// <summary>
    /// From: <see cref="Discord.ChannelFlags.IsSpoilerChannel"/>
    /// </summary>
    /// <since>1.20</since>
    public bool? IsSpoilerChannel { get; set; }
    
    /// <summary>
    /// Is this an NSFW channel?
    /// Value is <see langword="null"/> when record is from before 1.20, or it's not a text channel.
    /// </summary>
    /// <remarks>
    /// From: <see cref="Discord.ITextChannel.IsNsfw"/>
    /// </remarks>
    /// <since>1.20</since>
    public bool? IsNsfw { get; set; }

    /// <summary>
    /// UTC Time when this channel was created
    /// </summary>
    public DateTime? CreatedAt { get; set; }
    /// <summary>
    /// UTC Time when this channel was deleted
    /// </summary>
    public DateTime? DeletedAt { get; set; }

    /// <summary>
    /// UTC Time when this record was created
    /// </summary>
    public DateTime RecordCreatedAt { get; set; }
    /// <summary>
    /// UTC Time when this record was updated
    /// </summary>
    public DateTime RecordUpdatedAt { get; set; }

    /// <summary>
    /// Property Accessor
    /// </summary>
    public GuildCacheModel GuildCache { get; set; }
}