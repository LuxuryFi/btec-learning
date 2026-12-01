using System.IO.Compression;
using System.Text;
using DigitalAccessibilityResearch1.Data.Seeding;
using DigitalAccessibilityResearch1.Models;
using DigitalAccessibilityResearch1.Services;
using DigitalAccessibilityResearch1.Services.Resources;
using Microsoft.Extensions.Logging.Abstractions;

namespace DigitalAccessibilityResearch1.Tests;

public class FileTypeTests
{
    private static readonly StorageOptions Options = new() { MaxDocumentMegabytes = 1, MaxVideoMegabytes = 1, MaxCaptionKilobytes = 8 };

    private static FileCheckResult Check(string name, byte[] content, FileCategory category) =>
        FileTypes.Check(name, new MemoryStream(content), content.Length, category, Options);

    private static byte[] Zip(params string[] entries)
    {
        using var buffer = new MemoryStream();
        using (var zip = new ZipArchive(buffer, ZipArchiveMode.Create, leaveOpen: true))
            foreach (var entry in entries)
                using (var writer = new StreamWriter(zip.CreateEntry(entry).Open())) writer.Write("<x/>");
        return buffer.ToArray();
    }

    [Fact]
    public void Pdf_with_signature_is_accepted_and_inline()
    {
        var result = Check("Guide.PDF", Encoding.ASCII.GetBytes("%PDF-1.7\n..."), FileCategory.Document);
        Assert.True(result.Ok, result.Error);
        Assert.Equal("application/pdf", result.Type!.ContentType);
        Assert.True(result.Type.Inline);
    }

    [Fact]
    public void Renamed_file_is_rejected_by_content()
    {
        Assert.False(Check("notes.pdf", Encoding.ASCII.GetBytes("MZ\x90\x00 this is an exe"), FileCategory.Document).Ok);
        Assert.False(Check("slides.pptx", Encoding.ASCII.GetBytes("%PDF-1.4"), FileCategory.Document).Ok);
    }

    [Theory]
    [InlineData("page.html")]
    [InlineData("image.svg")]
    [InlineData("tool.exe")]
    [InlineData("archive.zip")]
    [InlineData("macro.docm")]
    [InlineData("old.doc")]
    [InlineData("noextension")]
    public void Risky_or_unknown_types_are_not_accepted(string name) =>
        Assert.False(Check(name, Encoding.UTF8.GetBytes("hello"), FileCategory.Document).Ok);

    [Fact]
    public void Office_files_need_their_main_part_and_no_macros()
    {
        Assert.True(Check("a.docx", Zip("[Content_Types].xml", "word/document.xml"), FileCategory.Document).Ok);
        Assert.True(Check("a.xlsx", Zip("[Content_Types].xml", "xl/workbook.xml"), FileCategory.Document).Ok);
        Assert.False(Check("a.docx", Zip("[Content_Types].xml", "xl/workbook.xml"), FileCategory.Document).Ok);
        Assert.False(Check("a.docx", Zip("[Content_Types].xml", "word/document.xml", "word/vbaProject.bin"), FileCategory.Document).Ok);
        Assert.False(Check("a.docx", Encoding.ASCII.GetBytes("PK\x03\x04 broken"), FileCategory.Document).Ok);
    }

    [Fact]
    public void Text_files_must_be_utf8_without_nul_bytes()
    {
        Assert.True(Check("checklist.md", Encoding.UTF8.GetBytes("# Danh sách kiểm tra\n- Phím Tab"), FileCategory.Document).Ok);
        Assert.False(Check("data.csv", new byte[] { 0x61, 0x00, 0x62 }, FileCategory.Document).Ok);
        Assert.False(Check("data.txt", new byte[] { 0xC3, 0x28, 0x41 }, FileCategory.Document).Ok);
    }

    [Fact]
    public void Size_limits_and_empty_files_are_enforced()
    {
        Assert.False(Check("big.pdf", new byte[1024 * 1024 + 1], FileCategory.Document).Ok);
        Assert.False(Check("empty.pdf", Array.Empty<byte>(), FileCategory.Document).Ok);
    }

    [Fact]
    public void Videos_and_captions_are_checked_by_signature()
    {
        var mp4 = new byte[] { 0, 0, 0, 0x20, (byte)'f', (byte)'t', (byte)'y', (byte)'p', (byte)'i', (byte)'s', (byte)'o', (byte)'m' };
        Assert.True(Check("clip.mp4", mp4, FileCategory.Video).Ok);
        Assert.True(Check("clip.webm", new byte[] { 0x1A, 0x45, 0xDF, 0xA3, 1, 2 }, FileCategory.Video).Ok);
        Assert.False(Check("clip.mp4", Encoding.ASCII.GetBytes("not a video at all"), FileCategory.Video).Ok);
        Assert.False(Check("clip.mp4", mp4, FileCategory.Document).Ok); // wrong field
        Assert.True(Check("en.vtt", Encoding.UTF8.GetBytes("\uFEFFWEBVTT\n\n00:00.000 --> 00:01.000\nHi"), FileCategory.Caption).Ok);
        Assert.False(Check("en.vtt", Encoding.UTF8.GetBytes("1\n00:00:01,000 --> 00:00:02,000\nSRT"), FileCategory.Caption).Ok);
    }

    [Theory]
    [InlineData("../../etc/passwd", "passwd")]
    [InlineData("C:\\Users\\x\\report \"final\".pdf", "report final.pdf")]
    [InlineData("", "file")]
    public void Display_names_drop_folders_and_unsafe_characters(string input, string expected) =>
        Assert.Equal(expected, FileTypes.SafeDisplayName(input));
}

public sealed class LocalFileStoreTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "accesslearn-store-" + Guid.NewGuid().ToString("N")[..8]);
    private readonly LocalFileStore _store;

    public LocalFileStoreTests()
    {
        Directory.CreateDirectory(Path.Combine(_root, "media", "videos"));
        File.WriteAllText(Path.Combine(_root, "media", "videos", "intro.vtt"), "WEBVTT");
        _store = new LocalFileStore(Path.Combine(_root, "uploads"), Path.Combine(_root, "media"));
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Theory]
    [InlineData("uploads/../secret.txt")]
    [InlineData("media/../../secret.txt")]
    [InlineData("uploads/documents/..\\x.pdf")]
    [InlineData("C:/Windows/win.ini")]
    [InlineData("other/x.pdf")]
    [InlineData("uploads/")]
    [InlineData("uploads//etc/passwd")]
    public void Keys_cannot_escape_the_storage_roots(string key)
    {
        Assert.Null(_store.ToPath(key));
        Assert.Null(_store.OpenRead(key));
    }

    [Fact]
    public async Task Saved_files_get_random_names_and_can_be_read_and_deleted()
    {
        var key = await _store.SaveAsync(new MemoryStream(Encoding.UTF8.GetBytes("%PDF-1.7")), "documents", ".pdf");
        Assert.StartsWith("uploads/documents/", key);
        Assert.EndsWith(".pdf", key);
        Assert.True(_store.Exists(key));
        Assert.Equal(8, _store.GetSize(key));
        using (var reader = new StreamReader(_store.OpenRead(key)!)) Assert.Equal("%PDF-1.7", await reader.ReadToEndAsync());
        Assert.Contains(key, _store.List(FileStoreKeys.UploadPrefix));

        await _store.DeleteAsync(key);
        Assert.False(_store.Exists(key));
    }

    [Fact]
    public async Task Repository_media_is_read_only()
    {
        Assert.True(_store.Exists("media/videos/intro.vtt"));
        await _store.DeleteAsync("media/videos/intro.vtt");
        Assert.True(_store.Exists("media/videos/intro.vtt"));
        await Assert.ThrowsAsync<ArgumentException>(() => _store.SaveAsync(new MemoryStream(), "../media", ".pdf"));
        await Assert.ThrowsAsync<ArgumentException>(() => _store.SaveAsync(new MemoryStream(), "documents", ".exe"));
    }

    [Fact]
    public void Captions_are_found_by_file_name()
    {
        File.WriteAllText(Path.Combine(_root, "media", "videos", "intro.vi.vtt"), "WEBVTT");
        var resource = new LearningResource { Kind = ResourceKinds.Video, Video = new VideoDetails { Source = VideoSources.Media } };
        Assert.True(MediaLibrarySeeder.RefreshCaptions(_store, resource, "videos/intro"));
        Assert.Equal(new[] { "en", "vi" }, resource.Video!.Captions.Select(c => c.Language));
        Assert.Equal("media/videos/intro.vtt", resource.Video.Captions[0].File.Key);
        Assert.False(MediaLibrarySeeder.RefreshCaptions(_store, resource, "videos/intro")); // unchanged
        Assert.False(MediaLibrarySeeder.RefreshCaptions(_store, resource, "videos/missing")); // keeps existing tracks
        Assert.Equal(2, resource.Video.Captions.Count);
    }

    [Fact]
    public void Manifest_allows_comments_and_hash_changes_with_content()
    {
        var path = Path.Combine(_root, "media", MediaLibrarySeeder.ManifestFileName);
        File.WriteAllText(path, "{ // comment\n \"resources\": [ { \"file\": \"videos/a.mp4\", \"title\": \"A\" }, ] }");
        var first = MediaLibrarySeeder.ReadManifest(Path.Combine(_root, "media"), NullLogger.Instance).Single();
        File.WriteAllText(path, "{ \"resources\": [ { \"file\": \"videos/a.mp4\", \"title\": \"B\" } ] }");
        var second = MediaLibrarySeeder.ReadManifest(Path.Combine(_root, "media"), NullLogger.Instance).Single();
        Assert.Equal("A", first.Title);
        Assert.NotEqual(first.Hash, second.Hash);
        File.WriteAllText(path, "{ not json");
        Assert.Empty(MediaLibrarySeeder.ReadManifest(Path.Combine(_root, "media"), NullLogger.Instance));
    }
}

public class VideoTextTests
{
    [Fact]
    public void Vtt_cues_are_parsed_with_tags_and_notes_removed()
    {
        var cues = VttParser.Parse("\uFEFFWEBVTT\n\nNOTE made by the team\n\n1\n00:00:02.200 --> 00:00:05.200 align:middle\nHi <b>there</b> &amp; welcome\nsecond line\n\n00:01.000 --> 00:02.500\n<v Shadi>Short form</v>\n\n00:09.000 --> 00:08.000\nbackwards is ignored\n");
        Assert.Equal(2, cues.Count);
        Assert.Equal(1.0, cues[0].Start);
        Assert.Equal("Short form", cues[0].Text);
        Assert.Equal("Hi there & welcome second line", cues[1].Text);
        Assert.Equal(5.2, cues[1].End, 3);
        Assert.Empty(VttParser.Parse("1\n00:00:01,000 --> 00:00:02,000\nSRT is not WebVTT"));
        Assert.Contains("[0:01] Short form", VttParser.ToTranscript("Title", cues));
    }

    [Theory]
    [InlineData("02:15", 135)]
    [InlineData("2:15", 135)]
    [InlineData("1:02:15", 3735)]
    [InlineData("0:00", 0)]
    public void Times_parse(string text, double seconds) => Assert.Equal(seconds, TimeText.Parse(text));

    [Theory]
    [InlineData("2:75")]
    [InlineData("abc")]
    [InlineData("12")]
    [InlineData("-1:00")]
    public void Bad_times_do_not_parse(string text) => Assert.Null(TimeText.Parse(text));

    [Fact]
    public void Times_format_with_hours_when_needed()
    {
        Assert.Equal("0:05", TimeText.Format(5.9));
        Assert.Equal("4:06", TimeText.Format(246));
        Assert.Equal("1:00:01", TimeText.Format(3601));
    }

    [Fact]
    public void Chapters_must_be_well_formed_increasing_and_inside_the_video()
    {
        var ok = VideoText.ParseChapters("00:00 Introduction\n\n02:15 – Understanding WCAG\n05:40 Keyboard", 600);
        Assert.Empty(ok.Errors);
        Assert.Equal(new[] { 0d, 135, 340 }, ok.Items.Select(c => c.StartSeconds));
        Assert.Equal("Understanding WCAG", ok.Items[1].Title);
        Assert.Equal("0:00 Introduction\n2:15 Understanding WCAG", VideoText.FormatChapters(ok.Items.Take(2)));

        var bad = VideoText.ParseChapters("01:00 B\n00:30 A\n20:00 Too late\nno time", 600);
        Assert.Single(bad.Items);
        Assert.Equal(3, bad.Errors.Count);
    }

    [Fact]
    public void Checkpoints_refer_to_existing_quiz_questions_and_detect_edits()
    {
        var lesson = new Lesson
        {
            Questions = new()
            {
                new QuizQuestion { Text = "Q1", Options = new() { "a", "b" }, CorrectOption = 0 },
                new QuizQuestion { Text = "Q2", Options = new() { "a", "b" }, CorrectOption = 1 }
            }
        };
        var parsed = VideoText.ParseCheckpoints("01:30 2\n02:00 5\n01:30 1\nnot valid", 300, lesson.Questions);
        Assert.Single(parsed.Items);
        Assert.Equal(3, parsed.Errors.Count);
        var checkpoint = parsed.Items[0];
        Assert.Equal(1, checkpoint.QuestionIndex);
        Assert.Same(lesson.Questions[1], VideoText.ResolveQuestion(checkpoint, lesson));

        lesson.Questions[1].Options[1] = "changed";
        Assert.Null(VideoText.ResolveQuestion(checkpoint, lesson));
        lesson.Questions.RemoveAt(1);
        Assert.Null(VideoText.ResolveQuestion(checkpoint, lesson));
    }

    [Theory]
    [InlineData("https://www.youtube.com/watch?v=3f31oufqFSM", "3f31oufqFSM")]
    [InlineData("https://youtu.be/3f31oufqFSM?t=10", "3f31oufqFSM")]
    [InlineData("https://www.youtube-nocookie.com/embed/20SHvU2PKsM", "20SHvU2PKsM")]
    [InlineData("https://m.youtube.com/shorts/20SHvU2PKsM", "20SHvU2PKsM")]
    [InlineData("20SHvU2PKsM", "20SHvU2PKsM")]
    public void YouTube_links_give_the_video_id(string input, string id) => Assert.Equal(id, YouTubeLink.ExtractId(input));

    [Theory]
    [InlineData("https://evil.example/watch?v=3f31oufqFSM")]
    [InlineData("javascript:alert(1)")]
    [InlineData("https://www.youtube.com/watch?v=short")]
    [InlineData("https://www.youtube.com/watch?v=3f31oufqFSM\"onload=")]
    [InlineData("")]
    public void Other_links_are_rejected(string input) => Assert.Null(YouTubeLink.ExtractId(input));
}

public class VideoProgressRuleTests
{
    [Fact]
    public void Completion_counts_only_distinct_played_segments()
    {
        Assert.Equal(20, VideoProgressRules.BucketCount(100));
        Assert.Equal(21, VideoProgressRules.BucketCount(101));
        var buckets = Enumerable.Range(0, 18).Concat(Enumerable.Range(0, 18)).ToList(); // watched twice
        Assert.Equal(90, VideoProgressRules.PercentWatched(buckets, 100));
        Assert.True(VideoProgressRules.IsComplete(buckets, 100, 90));
        Assert.False(VideoProgressRules.IsComplete(buckets.Take(17).ToList(), 100, 90));
        Assert.False(VideoProgressRules.IsComplete(new[] { 19 }, 100, 90)); // jumping to the end is not completion
        Assert.False(VideoProgressRules.IsComplete(buckets, 0, 90)); // unknown length
    }

    [Fact]
    public void Client_segments_are_cleaned()
    {
        Assert.Equal(new[] { 1, 2, 5 }, VideoProgressRules.ParseBuckets("1, 2,x,-3,5,"));
        Assert.Equal(new[] { 0, 19 }, VideoProgressRules.CleanBuckets(new[] { 0, 19, 20, -1, 19 }, 100));
        Assert.Equal(VideoProgressRules.MaxBucketsPerRequest, VideoProgressRules.ParseBuckets(string.Join(",", Enumerable.Range(0, 5000))).Count);
    }

    [Theory]
    [InlineData(3, 100, 0)]
    [InlineData(42.7, 100, 42)]
    [InlineData(96, 100, 0)]
    [InlineData(42, 0, 42)]
    public void Resume_skips_the_very_start_and_end(double position, double duration, double expected) =>
        Assert.Equal(expected, VideoProgressRules.ResumeAt(position, duration));

    [Fact]
    public void Mp4_duration_is_read_from_the_movie_header()
    {
        static byte[] Box(string type, byte[] body) =>
            BitConverter.GetBytes(System.Buffers.Binary.BinaryPrimitives.ReverseEndianness(8 + body.Length))
                .Concat(Encoding.ASCII.GetBytes(type)).Concat(body).ToArray();
        static byte[] U32(uint v) => BitConverter.GetBytes(System.Buffers.Binary.BinaryPrimitives.ReverseEndianness(v));

        var mvhd = Box("mvhd", new byte[] { 0, 0, 0, 0 }.Concat(U32(0)).Concat(U32(0)).Concat(U32(1000)).Concat(U32(246_500)).Concat(new byte[80]).ToArray());
        var file = Box("ftyp", Encoding.ASCII.GetBytes("isom0000"))
            .Concat(Box("free", new byte[10]))
            .Concat(Box("moov", Box("trak", new byte[4]).Concat(mvhd).ToArray())).ToArray();
        Assert.Equal(246.5, Mp4Duration.Read(new MemoryStream(file)));
        Assert.Null(Mp4Duration.Read(new MemoryStream(Encoding.ASCII.GetBytes("not an mp4 file at all"))));
    }
}

public class ResourceRuleTests
{
    private static LearningResource Video(string source) => new()
    {
        Kind = ResourceKinds.Video,
        Title = "Demo",
        File = source == VideoSources.YouTube ? null : new StoredFile { Key = "uploads/videos/a.mp4" },
        Video = new VideoDetails { Source = source, YouTubeId = source == VideoSources.YouTube ? "3f31oufqFSM" : "" }
    };

    [Fact]
    public void Videos_need_captions_and_described_visuals_before_publishing()
    {
        var video = Video(VideoSources.Upload);
        Assert.Equal(2, ResourceRules.PublishProblems(video).Count);
        video.Video!.Captions.Add(new CaptionTrack { Language = "vi" });
        video.Video.NarrationDescribesVisuals = true;
        Assert.Empty(ResourceRules.PublishProblems(video));

        var youTube = Video(VideoSources.YouTube);
        youTube.Video!.NarrationDescribesVisuals = true;
        Assert.Single(ResourceRules.PublishProblems(youTube));
        youTube.Video.YouTubeHasCaptions = true;
        Assert.Empty(ResourceRules.PublishProblems(youTube));

        Assert.NotEmpty(ResourceRules.PublishProblems(new LearningResource { Kind = ResourceKinds.Document, Title = "No file" }));
    }

    [Theory]
    [InlineData("videos/keyboard-navigation_demo.mp4", "Keyboard navigation demo")]
    [InlineData("x.pdf", "X")]
    public void Titles_come_from_file_names(string file, string title) => Assert.Equal(title, ResourceRules.TitleFromFileName(file));

    [Fact]
    public void Open_goals_get_published_materials_required_first()
    {
        var lesson = new Lesson { Id = 7 };
        var open = new PlanItem { Lesson = lesson, Status = PlanItemStatus.InProgress };
        var done = new PlanItem { Lesson = lesson, Status = PlanItemStatus.Done };
        var resources = new List<LearningResource>
        {
            new() { Id = 1, LessonId = 7, IsPublished = true, Order = 1 },
            new() { Id = 2, LessonId = 7, IsPublished = true, IsRequired = true, Order = 5 },
            new() { Id = 3, LessonId = 7, IsPublished = false, IsRequired = true },
            new() { Id = 4, LessonId = 8, IsPublished = true, IsRequired = true },
            new() { Id = 5, LessonId = 7, IsPublished = true, Order = 2 },
            new() { Id = 6, LessonId = 7, IsPublished = true, Order = 3 },
        };
        LearningPathService.AttachResources(new[] { open, done }, resources);
        Assert.Equal(new[] { 2, 1, 5 }, open.Resources.Select(r => r.Id));
        Assert.Empty(done.Resources);
    }

    [Fact]
    public void Continue_watching_picks_the_latest_unfinished_started_video()
    {
        var finished = new ResourceListItem { Resource = new() { Id = 1, Kind = ResourceKinds.Video, Video = new() { DurationSeconds = 100 } }, Progress = new() { PositionSeconds = 50, CompletedUtc = DateTime.UtcNow } };
        var document = new ResourceListItem { Resource = new() { Id = 2 }, Progress = new() };
        var barelyStarted = new ResourceListItem { Resource = new() { Id = 3, Kind = ResourceKinds.Video, Video = new() { DurationSeconds = 100 } }, Progress = new() { PositionSeconds = 2 } };
        var started = new ResourceListItem { Resource = new() { Id = 4, Kind = ResourceKinds.Video, Video = new() { DurationSeconds = 100 } }, Progress = new() { PositionSeconds = 40 } };
        Assert.Same(started, ResourceService.ChooseContinueWatching(new[] { finished, document, barelyStarted, started }));
        Assert.Null(ResourceService.ChooseContinueWatching(new[] { finished, document }));
    }

    [Fact]
    public void Video_analytics_summarise_completion_drop_off_and_quiz_groups()
    {
        var video = new LearningResource { Id = 1, LessonId = 3, Kind = ResourceKinds.Video, Video = new() { DurationSeconds = 100 } };
        var progress = new List<ResourceProgress>();
        var attempts = new List<TaskAttempt>();
        for (var i = 0; i < 8; i++)
        {
            var user = "u" + i;
            var complete = i < 4;
            progress.Add(new ResourceProgress
            {
                UserId = user, ResourceId = 1,
                WatchedBuckets = Enumerable.Range(0, complete ? 20 : 5 + i).ToList(),
                CompletedUtc = complete ? DateTime.UtcNow : null,
                OpenCount = 1
            });
            attempts.Add(new TaskAttempt { UserId = user, LessonId = 3, Score = complete ? 90 : 50, CompletedAtUtc = DateTime.UtcNow });
        }
        progress.Add(new ResourceProgress { UserId = "opened-only", ResourceId = 1, OpenCount = 2 });

        var row = ResourceService.BuildRow(video, progress, attempts, new[] { new Lesson { Id = 3, Title = "Lesson 3" } });
        Assert.Equal(9, row.Learners);
        Assert.Equal(8, row.Started);
        Assert.Equal(4, row.Completed);
        Assert.Equal(50, row.CompletionRate);
        Assert.Equal(55, row.MedianDropOffPercent); // non-finishers reached 45, 50, 55, 60 %
        Assert.Equal(90, row.QuizScoreCompleted);
        Assert.Equal(50, row.QuizScoreNotCompleted);
        Assert.Equal("Lesson 3", row.LessonTitle);
    }
}

/// <summary>Checks the files committed to the repository folder Media, so a broken push is caught by the tests.</summary>
public class MediaFolderTests
{
    private static string SourceFile([System.Runtime.CompilerServices.CallerFilePath] string path = "") => path;

    private static string MediaRoot()
    {
        // Start from this source file, so the check works wherever the test binaries are built.
        var dir = new DirectoryInfo(Path.GetDirectoryName(SourceFile())!);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "DigitalAccessibilityResearch1", "Media", MediaLibrarySeeder.ManifestFileName)))
            dir = dir.Parent;
        Assert.NotNull(dir);
        return Path.Combine(dir!.FullName, "DigitalAccessibilityResearch1", "Media");
    }

    [Fact]
    public void Manifest_entries_point_to_valid_files_lessons_chapters_and_questions()
    {
        var root = MediaRoot();
        var store = new LocalFileStore(Path.Combine(Path.GetTempPath(), "unused-uploads"), root);
        var entries = MediaLibrarySeeder.ReadManifest(root, NullLogger.Instance);
        var lessons = ContentSeeder.LoadSeedLessons();
        var options = new StorageOptions();
        Assert.NotEmpty(entries);

        foreach (var entry in entries)
        {
            var name = entry.File ?? entry.YouTube!;
            Lesson? lesson = null;
            if (entry.Lesson != null)
            {
                lesson = lessons.SingleOrDefault(l => l.Title.Equals(entry.Lesson, StringComparison.OrdinalIgnoreCase));
                Assert.True(lesson != null, $"{name}: lesson \"{entry.Lesson}\" not found in lessons.json");
            }

            double duration = entry.DurationSeconds ?? 0;
            string? captionBase = entry.Captions;
            if (entry.File != null)
            {
                var key = "media/" + entry.File;
                using var stream = store.OpenRead(key);
                Assert.True(stream != null, $"{name} is missing");
                var type = FileTypes.Get(Path.GetExtension(key))!;
                var check = FileTypes.Check(key, stream!, stream!.Length, type.Category, options);
                Assert.True(check.Ok, $"{name}: {check.Error}");
                if (type.Category == FileCategory.Video)
                {
                    if (type.Extension == ".mp4") duration = Mp4Duration.Read(stream) ?? duration;
                    captionBase ??= Path.ChangeExtension(entry.File, null)!.Replace('\\', '/');
                }
            }
            else
            {
                Assert.NotNull(YouTubeLink.ExtractId(entry.YouTube));
            }

            if (captionBase != null)
            {
                var resource = new LearningResource { Kind = ResourceKinds.Video, Video = new() };
                MediaLibrarySeeder.RefreshCaptions(store, resource, captionBase);
                Assert.True(resource.Video!.Captions.Count > 0, $"{name}: no captions found for {captionBase}");
                var counts = resource.Video.Captions.Select(c =>
                {
                    using var reader = new StreamReader(store.OpenRead(c.File.Key)!);
                    return VttParser.Parse(reader.ReadToEnd()).Count;
                }).ToList();
                Assert.All(counts, c => Assert.True(c > 0, $"{name}: empty caption file"));
                Assert.True(counts.Distinct().Count() == 1, $"{name}: English and Vietnamese captions have different cue counts ({string.Join(", ", counts)})");
            }

            Assert.Empty(VideoText.ParseChapters(string.Join("\n", entry.Chapters), duration).Errors);
            if (entry.Checkpoints.Count > 0)
                Assert.Empty(VideoText.ParseCheckpoints(string.Join("\n", entry.Checkpoints), duration, lesson!.Questions).Errors);
        }
    }
}
