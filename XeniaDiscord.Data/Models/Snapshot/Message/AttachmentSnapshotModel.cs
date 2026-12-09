using System.ComponentModel.DataAnnotations;
using Discord;
using Microsoft.EntityFrameworkCore;

namespace XeniaDiscord.Data.Models.Snapshot;

// NOTE - Work in progress, not included in XeniaDbContext
public class AttachmentSnapshotModel
{
    public const string TableName = "Snapshot_Attachment";
    public AttachmentSnapshotModel()
    {
        RecordId = Guid.NewGuid();
        RecordCreatedAt = DateTime.UtcNow;
        AttachmentId = "0";
        ClipParticipants = [];
    }

    /// <summary>
    /// Primary Key - Snapshot Record Id
    /// </summary>
    public Guid RecordId { get; set; }
    
    /// <summary>
    /// UTC Date Time of when this record was created at
    /// </summary>
    public DateTime RecordCreatedAt { get; set; }

    /// <summary>
    /// Attachment Id (ulong as string)
    /// <see cref="IAttachment.Id"/>
    /// </summary>
    [MaxLength(DbGlobals.ulongMaxLength)]
    public string AttachmentId { get; set; }
    
    /// <summary>
    /// UTC Date Time of when this attachment was created at
    /// </summary>
    public DateTime AttachmentCreatedAt { get; set; }
    public string? Filename { get; set; }
    public string? Url { get; set; }
    public string? ProxyUrl { get; set; }
    public long Size { get; set; }
    public int? Width { get; set; }
    public int? Height { get; set; }
    public bool Ephemeral { get; set; }
    public string? Description { get; set; }
    public string? ContentType { get; set; }
    public double? AudioDuration { get; set; }
    public string? AudioWaveform { get; set; }
    public string? AudioWaveformBytesAsBase64 { get; set; }
    public AttachmentSnapshotFlags Flags { get; set; }
    public string? ClipTitle { get; set; }
    public DateTime? ClipCreatedAt { get; set; }

    /// <since>1.20</since>
    public void UpdateFlags(IAttachment attachment)
    {
        var flags = AttachmentSnapshotFlags.None;
        if (attachment.Flags.HasFlag(AttachmentFlags.IsClip))
        {
            flags |= AttachmentSnapshotFlags.IsClip;
        }
        if (attachment.Flags.HasFlag(AttachmentFlags.IsThumbnail))
        {
            flags |= AttachmentSnapshotFlags.IsThumbnail;
        }
        if (attachment.Flags.HasFlag(AttachmentFlags.IsRemix))
        {
            flags |= AttachmentSnapshotFlags.IsRemix;
        }
        if (attachment.Flags.HasFlag(AttachmentFlags.IsSpoiler))
        {
            flags |= AttachmentSnapshotFlags.IsSpoiler;
        }
        if (attachment.Flags.HasFlag(AttachmentFlags.IsAnimated))
        {
            flags |= AttachmentSnapshotFlags.IsAnimated;
        }

        Flags = flags;
    }
    
    /// <summary>
    /// Property Accessor
    /// </summary>
    public List<AttachmentSnapshotClipParticipantModel> ClipParticipants { get; set; }

    public static void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AttachmentSnapshotModel>(b =>
        {
            b.ToTable(TableName)
                .HasKey(e => e.RecordId);
            b.HasIndex(e => e.RecordCreatedAt).IsUnique(false).IsDescending(true);

            b.Property(e => e.Flags).HasConversion<long>();
        });
    }
}

/// <summary>
/// <para>Database friendly version of <see cref="Discord.AttachmentFlags"/></para>
///
/// <strong>IMPORTANT:</strong>
/// This is not bit-for-bit compatible with <see cref="Discord.AttachmentFlags"/>
/// </summary>
/// <since>1.20</since>
[Flags]
public enum AttachmentSnapshotFlags : long
{
    None = 0,
    IsClip = 1 << 0,
    IsThumbnail = 1 << 1,
    IsRemix = 1 << 2,
    IsSpoiler = 1 << 3,
    IsAnimated = 1 << 4,
}