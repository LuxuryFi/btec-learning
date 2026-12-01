using DigitalAccessibilityResearch1.Services.Resources;

namespace DigitalAccessibilityResearch1.Models;

/// <summary>A resource with the current learner's activity.</summary>
public sealed class ResourceListItem
{
    public LearningResource Resource { get; init; } = new();
    public ResourceProgress? Progress { get; init; }
    public Lesson? Lesson { get; init; }

    public double Duration => Resource.Video?.DurationSeconds is > 0 and var d ? d : Progress?.DurationSeconds ?? 0;
    public int PercentWatched => Progress == null ? 0 : VideoProgressRules.PercentWatched(Progress.WatchedBuckets, Duration);
    public bool IsCompleted => Progress?.CompletedUtc != null;
    public double ResumeAt => Progress == null ? 0 : VideoProgressRules.ResumeAt(Progress.PositionSeconds, Duration);
    public FileTypeInfo? FileType => Resource.File == null ? null : FileTypes.Get(Resource.File.Extension);

    /// <summary>"PDF, 1.2 MB" — shown in link text so the link purpose is clear before downloading.</summary>
    public string FileSummary => Resource.File == null ? "" : $"{FileType?.Label ?? Resource.File.Extension}, {FileTypes.FormatSize(Resource.File.Size)}";
}

public sealed class LessonResourcesViewModel
{
    public int LessonId { get; init; }
    public IReadOnlyList<ResourceListItem> Items { get; init; } = Array.Empty<ResourceListItem>();

    /// <summary>Compact list (attempt review, learning path) without descriptions.</summary>
    public bool Compact { get; init; }
    public string HeadingId { get; init; } = "lesson-materials";
}

public sealed class ContinueLearningCardModel
{
    public ContinueLearningItem? Lesson { get; init; }
    public ResourceListItem? Video { get; init; }
    public IReadOnlyList<ResourceListItem> Recent { get; init; } = Array.Empty<ResourceListItem>();
    public bool IsEmpty => Lesson == null && Video == null && Recent.Count == 0;
}

public sealed class ResourceLibraryViewModel
{
    public IReadOnlyList<ResourceListItem> Items { get; init; } = Array.Empty<ResourceListItem>();
    public IReadOnlyList<ResourceListItem> Recent { get; init; } = Array.Empty<ResourceListItem>();
    public IReadOnlyList<Lesson> Lessons { get; init; } = Array.Empty<Lesson>();
    public IReadOnlyList<string> Categories { get; init; } = Array.Empty<string>();
    public string Search { get; init; } = "";
    public int? LessonId { get; init; }
    public string Category { get; init; } = "";
    public string Kind { get; init; } = "";
}

public sealed class TranscriptViewModel
{
    public string Language { get; init; } = "en";
    public string Label { get; init; } = "English";
    public IReadOnlyList<CaptionCue> Cues { get; init; } = Array.Empty<CaptionCue>();
}

public sealed class CheckpointViewModel
{
    public VideoCheckpoint Checkpoint { get; init; } = new();
    public QuizQuestion Question { get; init; } = new();
    public CheckpointAnswer? Answer { get; init; }
}

public sealed class WatchViewModel
{
    public ResourceListItem Item { get; init; } = new();
    public LearningResource Resource => Item.Resource;
    public Lesson? Lesson => Item.Lesson;
    public IReadOnlyList<TranscriptViewModel> Transcripts { get; init; } = Array.Empty<TranscriptViewModel>();
    public IReadOnlyList<CheckpointViewModel> Checkpoints { get; init; } = Array.Empty<CheckpointViewModel>();
    public IReadOnlyList<VideoMoment> Moments { get; init; } = Array.Empty<VideoMoment>();
    public IReadOnlyList<ResourceListItem> Related { get; init; } = Array.Empty<ResourceListItem>();
    public int CompletionPercent { get; init; } = 90;

    /// <summary>Start time requested in the link (?t=), e.g. from a saved moment or chapter.</summary>
    public double? RequestedStart { get; init; }
}

public sealed class DocumentDetailsViewModel
{
    public ResourceListItem Item { get; init; } = new();
    public IReadOnlyList<ResourceListItem> Related { get; init; } = Array.Empty<ResourceListItem>();
    public bool FileAvailable { get; init; }
}

public sealed class ResourceAnalyticsRow
{
    public LearningResource Resource { get; init; } = new();
    public string LessonTitle { get; init; } = "";
    public int Learners { get; init; }
    public long Opens { get; init; }
    public int Started { get; init; }
    public int Completed { get; init; }
    public int AveragePercent { get; init; }

    /// <summary>Median furthest point reached by learners who did not finish, as a percentage.</summary>
    public int? MedianDropOffPercent { get; init; }

    /// <summary>Average latest quiz score of learners who completed the video vs. those who did not (needs 3+ in each group).</summary>
    public int? QuizScoreCompleted { get; init; }
    public int? QuizScoreNotCompleted { get; init; }

    public int CompletionRate => Started == 0 ? 0 : (int)Math.Round(Completed * 100.0 / Started);
}

public sealed class StorageCheckViewModel
{
    public IReadOnlyList<LearningResource> MissingFiles { get; init; } = Array.Empty<LearningResource>();
    public IReadOnlyList<string> OrphanUploads { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> UnregisteredMedia { get; init; } = Array.Empty<string>();
    public int TotalResources { get; init; }
}
