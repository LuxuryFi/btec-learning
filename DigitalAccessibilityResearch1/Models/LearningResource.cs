namespace DigitalAccessibilityResearch1.Models;

public static class ResourceKinds
{
    public const string Document = "Document";
    public const string Video = "Video";
}

/// <summary>Where a video plays from.</summary>
public static class VideoSources
{
    /// <summary>Uploaded by an Admin and stored in the upload folder (Storage:UploadPath).</summary>
    public const string Upload = "Upload";

    /// <summary>A file committed to the repository folder Media/videos, registered at startup.</summary>
    public const string Media = "Media";

    /// <summary>A YouTube video played through the YouTube IFrame API.</summary>
    public const string YouTube = "YouTube";
}

/// <summary>
/// A document or video attached to a lesson (or to the general library when LessonId is null).
/// Stored in its own collection because it has its own life cycle (publish, replace file,
/// download count) and is listed across lessons in the resource library.
/// </summary>
public class LearningResource
{
    public int Id { get; set; }

    /// <summary>The lesson this resource belongs to; null = general library resource.</summary>
    public int? LessonId { get; set; }

    public string Kind { get; set; } = ResourceKinds.Document;
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";

    /// <summary>Required material for the lesson, as opposed to optional further reading.</summary>
    public bool IsRequired { get; set; }

    public int Order { get; set; }
    public bool IsPublished { get; set; }

    /// <summary>The document, or the video file for uploaded and repository videos.</summary>
    public StoredFile? File { get; set; }

    public VideoDetails? Video { get; set; }

    public long DownloadCount { get; set; }
    public string UploadedBy { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    /// <summary>Hash of the Media/media.json entry last applied (repository resources only).</summary>
    public string ManifestHash { get; set; } = "";

    public bool IsVideo => Kind == ResourceKinds.Video;
    public bool IsYouTube => IsVideo && Video?.Source == VideoSources.YouTube;
    public bool IsFromRepository => File?.Key.StartsWith(FileStoreKeys.MediaPrefix, StringComparison.Ordinal) == true;
}

public class StoredFile
{
    /// <summary>Storage key, e.g. "uploads/documents/3f2a….pdf" or "media/videos/intro.mp4". Never a user-supplied path.</summary>
    public string Key { get; set; } = "";
    public string OriginalName { get; set; } = "";
    public string ContentType { get; set; } = "";
    public string Extension { get; set; } = "";
    public long Size { get; set; }
}

public static class FileStoreKeys
{
    public const string MediaPrefix = "media/";
    public const string UploadPrefix = "uploads/";
}

public class VideoDetails
{
    public string Source { get; set; } = VideoSources.Upload;
    public string YouTubeId { get; set; } = "";
    public double DurationSeconds { get; set; }
    public List<VideoChapter> Chapters { get; set; } = new();
    public List<CaptionTrack> Captions { get; set; } = new();
    public List<VideoCheckpoint> Checkpoints { get; set; } = new();

    /// <summary>Admin confirmed that visual information is described in the narration (WCAG 1.2.5).</summary>
    public bool NarrationDescribesVisuals { get; set; }

    /// <summary>For YouTube videos without our own caption file: Admin confirmed YouTube has accurate captions.</summary>
    public bool YouTubeHasCaptions { get; set; }

    /// <summary>Attribution or source page shown under the player (for example, a W3C page for reused videos).</summary>
    public string SourceUrl { get; set; } = "";
}

public class VideoChapter
{
    public double StartSeconds { get; set; }
    public string Title { get; set; } = "";
}

public class CaptionTrack
{
    /// <summary>"en" or "vi".</summary>
    public string Language { get; set; } = "en";
    public StoredFile File { get; set; } = new();
}

/// <summary>Pauses the video at a time and asks one question from the lesson's existing quiz.</summary>
public class VideoCheckpoint
{
    public double AtSeconds { get; set; }

    /// <summary>Zero-based index into the lesson's Questions.</summary>
    public int QuestionIndex { get; set; }

    /// <summary>Hash of the question text when the checkpoint was saved; a mismatch means the question changed.</summary>
    public string QuestionHash { get; set; } = "";
}

/// <summary>
/// One learner's activity with one resource: opens/downloads for documents, and position,
/// watched 5-second segments and completion for videos. One document per user and resource.
/// </summary>
public class ResourceProgress
{
    public int Id { get; set; }
    public string UserId { get; set; } = "";
    public int ResourceId { get; set; }
    public int? LessonId { get; set; }
    public string Kind { get; set; } = ResourceKinds.Document;
    public DateTime FirstOpenedUtc { get; set; } = DateTime.UtcNow;
    public DateTime LastOpenedUtc { get; set; } = DateTime.UtcNow;
    public int OpenCount { get; set; }

    public double PositionSeconds { get; set; }
    public double DurationSeconds { get; set; }

    /// <summary>Indexes of the 5-second segments actually played (seeking does not add segments).</summary>
    public List<int> WatchedBuckets { get; set; } = new();
    public DateTime? CompletedUtc { get; set; }
    public List<CheckpointAnswer> Checkpoints { get; set; } = new();
}

public class CheckpointAnswer
{
    public int QuestionIndex { get; set; }
    public int Selected { get; set; }
    public bool Correct { get; set; }
    public DateTime AnsweredUtc { get; set; } = DateTime.UtcNow;
}

/// <summary>A saved video moment with an optional note, kept inside the lesson bookmark.</summary>
public class VideoMoment
{
    public string Id { get; set; } = "";
    public int ResourceId { get; set; }
    public double Seconds { get; set; }
    public string Note { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
