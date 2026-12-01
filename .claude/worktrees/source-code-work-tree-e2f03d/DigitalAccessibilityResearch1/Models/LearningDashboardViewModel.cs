namespace DigitalAccessibilityResearch1.Models
{
    public class LearningDashboardViewModel
    {
        public List<TaskAttempt> Attempts { get; set; } = new();
        public int OverallAccuracy { get; set; }
        public double? AverageDurationSeconds { get; set; }
        public double? AverageScore { get; set; }
        public int? BestScore { get; set; }
        public List<AttemptProgressItem> Progress { get; set; } = new();
        public List<TopicAccuracyItem> TopicAccuracies { get; set; } = new();
        public List<WeakContentItem> WeakContents { get; set; } = new();
    }

    public class AttemptProgressItem
    {
        public string LessonTitle { get; set; } = "";
        public string CompletedDate { get; set; } = "";
        public int Score { get; set; }
        public int CorrectCount { get; set; }
        public int TotalQuestions { get; set; }
        public int? DurationSeconds { get; set; }
    }

    public class TopicAccuracyItem
    {
        public string Topic { get; set; } = "";
        public int Correct { get; set; }
        public int Total { get; set; }
        public int Accuracy => Total == 0
            ? 0
            : (int)Math.Round(100.0 * Correct / Total);
    }

    public class WeakContentItem
    {
        public string Topic { get; set; } = "";
        public string Question { get; set; } = "";
        public int Correct { get; set; }
        public int Total { get; set; }
        public int Accuracy => Total == 0
            ? 0
            : (int)Math.Round(100.0 * Correct / Total);
    }
}
