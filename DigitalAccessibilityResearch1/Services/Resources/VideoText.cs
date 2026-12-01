using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using DigitalAccessibilityResearch1.Models;

namespace DigitalAccessibilityResearch1.Services.Resources;

public sealed record CaptionCue(double Start, double End, string Text);

/// <summary>Reads WebVTT caption files. The same cues drive captions, the interactive transcript and the text download.</summary>
public static class VttParser
{
    private static readonly Regex Timing = new(
        @"^\s*(?<s>(\d{1,2}:)?\d{1,2}:\d{2}[.,]\d{1,3})\s+-->\s+(?<e>(\d{1,2}:)?\d{1,2}:\d{2}[.,]\d{1,3})",
        RegexOptions.Compiled);
    private static readonly Regex Tags = new(@"<[^>]*>", RegexOptions.Compiled);

    public static List<CaptionCue> Parse(string? text)
    {
        var cues = new List<CaptionCue>();
        if (string.IsNullOrWhiteSpace(text)) return cues;
        var lines = text.TrimStart('﻿').Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        if (!lines[0].StartsWith("WEBVTT", StringComparison.Ordinal)) return cues;

        for (var i = 1; i < lines.Length; i++)
        {
            var match = Timing.Match(lines[i]);
            if (!match.Success) continue;
            var body = new List<string>();
            while (i + 1 < lines.Length && lines[i + 1].Trim().Length > 0)
                body.Add(lines[++i].Trim());
            var start = ParseTime(match.Groups["s"].Value);
            var end = ParseTime(match.Groups["e"].Value);
            var cueText = WebUtility.HtmlDecode(Tags.Replace(string.Join(" ", body), "")).Trim();
            if (start is { } s && end is { } e && e > s && cueText.Length > 0)
                cues.Add(new CaptionCue(s, e, cueText));
        }
        return cues.OrderBy(c => c.Start).ToList();
    }

    public static double? ParseTime(string value)
    {
        var parts = value.Replace(',', '.').Split(':');
        if (parts.Length is < 2 or > 3) return null;
        if (!double.TryParse(parts[^1], NumberStyles.Float, CultureInfo.InvariantCulture, out var seconds)) return null;
        if (!int.TryParse(parts[^2], out var minutes)) return null;
        var hours = 0;
        if (parts.Length == 3 && !int.TryParse(parts[0], out hours)) return null;
        return hours * 3600 + minutes * 60 + seconds;
    }

    /// <summary>Plain-text transcript with a timestamp on each line, for download.</summary>
    public static string ToTranscript(string title, IEnumerable<CaptionCue> cues)
    {
        var builder = new StringBuilder();
        builder.AppendLine(title).AppendLine();
        foreach (var cue in cues)
            builder.Append('[').Append(TimeText.Format(cue.Start)).Append("] ").AppendLine(cue.Text);
        return builder.ToString();
    }
}

public static class TimeText
{
    /// <summary>"m:ss" or "h:mm:ss".</summary>
    public static string Format(double seconds)
    {
        var total = (int)Math.Max(0, Math.Floor(seconds));
        var span = TimeSpan.FromSeconds(total);
        return span.TotalHours >= 1 ? $"{(int)span.TotalHours}:{span.Minutes:00}:{span.Seconds:00}" : $"{span.Minutes}:{span.Seconds:00}";
    }

    /// <summary>"02:15", "2:15" or "1:02:15" → seconds.</summary>
    public static double? Parse(string value)
    {
        var parts = value.Trim().Split(':');
        if (parts.Length is < 2 or > 3 || parts.Any(p => p.Length == 0 || !p.All(char.IsDigit))) return null;
        var numbers = parts.Select(int.Parse).ToArray();
        if (numbers[^1] >= 60 || (parts.Length == 3 && numbers[1] >= 60)) return null;
        return parts.Length == 3 ? numbers[0] * 3600 + numbers[1] * 60 + numbers[2] : numbers[0] * 60 + numbers[1];
    }
}

public sealed record TextParseResult<T>(List<T> Items, List<string> Errors);

/// <summary>Admin text formats: one chapter per line ("02:15 Title") and one checkpoint per line ("02:15 3").</summary>
public static class VideoText
{
    public const int MaxChapters = 50;
    public const int MaxCheckpoints = 10;

    public static TextParseResult<VideoChapter> ParseChapters(string? text, double durationSeconds)
    {
        var chapters = new List<VideoChapter>();
        var errors = new List<string>();
        foreach (var (line, number) in Lines(text))
        {
            var space = line.IndexOfAny(new[] { ' ', '\t' });
            var time = space > 0 ? TimeText.Parse(line[..space]) : null;
            var title = space > 0 ? line[(space + 1)..].Trim().TrimStart('-', '–').Trim() : "";
            if (time == null || title.Length == 0) { errors.Add($"Chapter line {number}: use the format \"02:15 Chapter title\"."); continue; }
            if (durationSeconds > 0 && time >= durationSeconds) { errors.Add($"Chapter line {number}: {line[..space]} is after the end of the video."); continue; }
            if (chapters.Count > 0 && time <= chapters[^1].StartSeconds) { errors.Add($"Chapter line {number}: times must increase."); continue; }
            chapters.Add(new VideoChapter { StartSeconds = time.Value, Title = title.Length > 120 ? title[..120] : title });
        }
        if (chapters.Count > MaxChapters) errors.Add($"Use at most {MaxChapters} chapters.");
        return new(chapters.Take(MaxChapters).ToList(), errors);
    }

    public static string FormatChapters(IEnumerable<VideoChapter> chapters) =>
        string.Join("\n", chapters.Select(c => $"{TimeText.Format(c.StartSeconds)} {c.Title}"));

    public static TextParseResult<VideoCheckpoint> ParseCheckpoints(string? text, double durationSeconds, IReadOnlyList<QuizQuestion> questions)
    {
        var checkpoints = new List<VideoCheckpoint>();
        var errors = new List<string>();
        foreach (var (line, number) in Lines(text))
        {
            var parts = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            var time = parts.Length == 2 ? TimeText.Parse(parts[0]) : null;
            if (time == null || !int.TryParse(parts[1], out var questionNumber))
            {
                errors.Add($"Question line {number}: use the format \"02:15 3\" (time, then the quiz question number).");
                continue;
            }
            if (questionNumber < 1 || questionNumber > questions.Count) { errors.Add($"Question line {number}: the lesson has {questions.Count} quiz questions."); continue; }
            if (durationSeconds > 0 && time >= durationSeconds) { errors.Add($"Question line {number}: {parts[0]} is after the end of the video."); continue; }
            if (checkpoints.Any(c => Math.Abs(c.AtSeconds - time.Value) < 1)) { errors.Add($"Question line {number}: another question already uses this time."); continue; }
            checkpoints.Add(new VideoCheckpoint
            {
                AtSeconds = time.Value,
                QuestionIndex = questionNumber - 1,
                QuestionHash = QuestionHash(questions[questionNumber - 1])
            });
        }
        if (checkpoints.Count > MaxCheckpoints) errors.Add($"Use at most {MaxCheckpoints} questions per video.");
        return new(checkpoints.OrderBy(c => c.AtSeconds).Take(MaxCheckpoints).ToList(), errors);
    }

    public static string FormatCheckpoints(IEnumerable<VideoCheckpoint> checkpoints) =>
        string.Join("\n", checkpoints.Select(c => $"{TimeText.Format(c.AtSeconds)} {c.QuestionIndex + 1}"));

    /// <summary>Identifies a quiz question's content, so a checkpoint is skipped if the question was edited or reordered.</summary>
    public static string QuestionHash(QuizQuestion question)
    {
        var text = question.Text + "\u001f" + string.Join("\u001f", question.Options) + "\u001f" + question.CorrectOption;
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)))[..16];
    }

    /// <summary>The checkpoint's question if it still matches the lesson quiz, otherwise null.</summary>
    public static QuizQuestion? ResolveQuestion(VideoCheckpoint checkpoint, Lesson? lesson) =>
        lesson != null && checkpoint.QuestionIndex >= 0 && checkpoint.QuestionIndex < lesson.Questions.Count
        && QuestionHash(lesson.Questions[checkpoint.QuestionIndex]) == checkpoint.QuestionHash
            ? lesson.Questions[checkpoint.QuestionIndex]
            : null;

    private static IEnumerable<(string Line, int Number)> Lines(string? text) =>
        (text ?? "").Replace("\r\n", "\n").Split('\n')
            .Select((line, index) => (line.Trim(), index + 1))
            .Where(x => x.Item1.Length > 0);
}

public static class YouTubeLink
{
    private static readonly Regex IdPattern = new(@"^[A-Za-z0-9_-]{11}$", RegexOptions.Compiled);

    /// <summary>
    /// Accepts youtube.com/watch?v=, youtu.be/, /embed/, /shorts/ and youtube-nocookie.com links (or a bare id)
    /// and returns the 11-character video id. The app always builds its own embed from this id.
    /// </summary>
    public static string? ExtractId(string? input)
    {
        var value = (input ?? "").Trim();
        if (IdPattern.IsMatch(value)) return value;
        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp)) return null;
        var host = uri.Host.ToLowerInvariant();
        string? candidate = null;
        if (host is "youtu.be")
            candidate = uri.AbsolutePath.Trim('/').Split('/')[0];
        else if (host is "youtube.com" or "www.youtube.com" or "m.youtube.com" or "www.youtube-nocookie.com" or "youtube-nocookie.com")
        {
            var segments = uri.AbsolutePath.Trim('/').Split('/');
            if (segments[0] == "watch")
                candidate = System.Web.HttpUtility.ParseQueryString(uri.Query)["v"];
            else if (segments.Length >= 2 && segments[0] is "embed" or "shorts" or "live" or "v")
                candidate = segments[1];
        }
        return candidate != null && IdPattern.IsMatch(candidate) ? candidate : null;
    }
}

/// <summary>Video progress rules: 5-second segments, completion threshold and resume position.</summary>
public static class VideoProgressRules
{
    public const int BucketSeconds = 5;
    public const int MaxBucketsPerRequest = 2000;
    public const double MaxDurationSeconds = 6 * 3600;

    public static int BucketCount(double durationSeconds) =>
        durationSeconds <= 0 ? 0 : (int)Math.Ceiling(Math.Min(durationSeconds, MaxDurationSeconds) / BucketSeconds);

    /// <summary>Keeps only valid segment indexes for this duration.</summary>
    public static List<int> CleanBuckets(IEnumerable<int> buckets, double durationSeconds)
    {
        var count = BucketCount(durationSeconds);
        return buckets.Where(b => b >= 0 && b < count).Distinct().Take(MaxBucketsPerRequest).ToList();
    }

    public static List<int> ParseBuckets(string? text) =>
        (text ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Take(MaxBucketsPerRequest)
            .Select(x => int.TryParse(x, NumberStyles.None, CultureInfo.InvariantCulture, out var n) ? n : -1)
            .Where(x => x >= 0).ToList();

    public static int PercentWatched(IReadOnlyCollection<int> buckets, double durationSeconds)
    {
        var count = BucketCount(durationSeconds);
        if (count == 0) return 0;
        var watched = buckets.Where(b => b >= 0 && b < count).Distinct().Count();
        return (int)Math.Min(100, Math.Floor(watched * 100.0 / count));
    }

    public static bool IsComplete(IReadOnlyCollection<int> buckets, double durationSeconds, int thresholdPercent) =>
        BucketCount(durationSeconds) > 0 && PercentWatched(buckets, durationSeconds) >= thresholdPercent;

    /// <summary>Where to start playback: the saved position, unless it is near the start or the end.</summary>
    public static double ResumeAt(double positionSeconds, double durationSeconds) =>
        positionSeconds < 5 || (durationSeconds > 0 && positionSeconds >= durationSeconds * 0.95) ? 0 : Math.Floor(positionSeconds);
}

/// <summary>Reads the duration of an MP4 file from its movie header box (no external tools needed).</summary>
public static class Mp4Duration
{
    public static double? Read(Stream stream)
    {
        try
        {
            stream.Position = 0;
            return FindMvhd(stream, stream.Length, depth: 0);
        }
        catch (IOException) { return null; } // includes EndOfStreamException for truncated files
    }

    private static double? FindMvhd(Stream stream, long end, int depth)
    {
        var header = new byte[16];
        while (stream.Position + 8 <= end)
        {
            var boxStart = stream.Position;
            stream.ReadExactly(header, 0, 8);
            long size = ReadUInt32(header, 0);
            var type = Encoding.ASCII.GetString(header, 4, 4);
            var headerSize = 8;
            if (size == 1) { stream.ReadExactly(header, 8, 8); size = (long)ReadUInt64(header, 8); headerSize = 16; }
            else if (size == 0) size = end - boxStart;
            if (size < headerSize || boxStart + size > end) return null;

            if (type == "moov" && depth == 0)
                return FindMvhd(stream, boxStart + size, depth + 1);
            if (type == "mvhd" && depth == 1)
            {
                var version = stream.ReadByte();
                stream.Position += 3; // flags
                var body = new byte[version == 1 ? 28 : 16];
                stream.ReadExactly(body);
                ulong timescale, duration;
                if (version == 1) { timescale = ReadUInt32(body, 16); duration = ReadUInt64(body, 20); }
                else { timescale = ReadUInt32(body, 8); duration = ReadUInt32(body, 12); }
                return timescale == 0 ? null : Math.Round(duration / (double)timescale, 2);
            }
            stream.Position = boxStart + size;
        }
        return null;
    }

    private static uint ReadUInt32(byte[] b, int o) => (uint)(b[o] << 24 | b[o + 1] << 16 | b[o + 2] << 8 | b[o + 3]);
    private static ulong ReadUInt64(byte[] b, int o) => (ulong)ReadUInt32(b, o) << 32 | ReadUInt32(b, o + 4);
}
