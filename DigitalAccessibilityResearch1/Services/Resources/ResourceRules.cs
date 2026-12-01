using DigitalAccessibilityResearch1.Models;

namespace DigitalAccessibilityResearch1.Services.Resources;

public static class ResourceRules
{
    /// <summary>
    /// What still blocks publishing. Videos need captions (our WebVTT file, or confirmed YouTube
    /// captions) and confirmation that the narration describes the visuals (WCAG 1.2.2 and 1.2.5).
    /// </summary>
    public static List<string> PublishProblems(LearningResource resource)
    {
        var problems = new List<string>();
        if (string.IsNullOrWhiteSpace(resource.Title)) problems.Add("Add a title.");
        if (!resource.IsVideo)
        {
            if (resource.File == null) problems.Add("Upload the document file.");
            return problems;
        }

        var video = resource.Video ?? new VideoDetails();
        if (video.Source == VideoSources.YouTube)
        {
            if (string.IsNullOrEmpty(video.YouTubeId)) problems.Add("Add a valid YouTube link.");
            if (video.Captions.Count == 0 && !video.YouTubeHasCaptions)
                problems.Add("Add a WebVTT caption file, or confirm that the YouTube video has accurate captions.");
        }
        else
        {
            if (resource.File == null) problems.Add("Upload the video file.");
            if (video.Captions.Count == 0) problems.Add("Add at least one WebVTT caption file (English or Vietnamese).");
        }
        if (!video.NarrationDescribesVisuals)
            problems.Add("Confirm that the narration describes the important visual information (or provide a described version).");
        return problems;
    }

    /// <summary>Title from a file name: "keyboard-navigation_demo.mp4" → "Keyboard navigation demo".</summary>
    public static string TitleFromFileName(string fileName)
    {
        var name = Path.GetFileNameWithoutExtension(fileName).Replace('-', ' ').Replace('_', ' ').Trim();
        name = string.Join(' ', name.Split(' ', StringSplitOptions.RemoveEmptyEntries));
        return name.Length == 0 ? "Untitled" : char.ToUpperInvariant(name[0]) + name[1..];
    }
}
