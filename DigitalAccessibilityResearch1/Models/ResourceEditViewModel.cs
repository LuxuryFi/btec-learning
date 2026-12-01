using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace DigitalAccessibilityResearch1.Models;

/// <summary>Admin form for a lesson document or video.</summary>
public sealed class ResourceEditViewModel
{
    public int? Id { get; set; }

    public string Kind { get; set; } = ResourceKinds.Document;

    /// <summary>Upload or YouTube (repository videos are registered from the Media folder).</summary>
    public string VideoSource { get; set; } = VideoSources.Upload;

    [Display(Name = "Lesson")]
    public int? LessonId { get; set; }

    [Required, StringLength(180)]
    public string Title { get; set; } = "";

    [StringLength(2000)]
    public string? Description { get; set; }

    [Display(Name = "Required material for the lesson")]
    public bool IsRequired { get; set; }

    [Range(0, 999)]
    public int Order { get; set; }

    [Display(Name = "Published (visible to learners)")]
    public bool IsPublished { get; set; }

    [Display(Name = "YouTube link"), StringLength(300)]
    public string? YouTubeUrl { get; set; }

    [Display(Name = "Video length in seconds")]
    [Range(0, 21600)]
    public double DurationSeconds { get; set; }

    [Display(Name = "Chapters"), StringLength(6000)]
    public string? ChaptersText { get; set; }

    [Display(Name = "Questions during the video"), StringLength(1000)]
    public string? CheckpointsText { get; set; }

    [Display(Name = "The narration describes the important visual information")]
    public bool NarrationDescribesVisuals { get; set; }

    [Display(Name = "The YouTube video has accurate captions")]
    public bool YouTubeHasCaptions { get; set; }

    [Display(Name = "Source or attribution page (https)"), StringLength(300)]
    public string? SourceUrl { get; set; }

    public IFormFile? File { get; set; }
    public IFormFile? CaptionEn { get; set; }
    public IFormFile? CaptionVi { get; set; }
    public bool RemoveCaptionEn { get; set; }
    public bool RemoveCaptionVi { get; set; }

    // Display only
    public LearningResource? Existing { get; set; }
    public IReadOnlyList<Lesson> Lessons { get; set; } = Array.Empty<Lesson>();
    public bool IsVideo => Kind == ResourceKinds.Video;
}
