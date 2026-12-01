using System;
using System.Collections.Generic;

namespace DigitalAccessibilityResearch1.Models
{
    public class FeedbackDashboardViewModel
    {
        public int TotalResponses { get; set; }
        public double OverallAverage { get; set; }
        public IReadOnlyList<FeedbackMetricViewModel> Metrics { get; set; } = Array.Empty<FeedbackMetricViewModel>();
        public IReadOnlyList<RecentFeedbackViewModel> RecentFeedback { get; set; } = Array.Empty<RecentFeedbackViewModel>();
    }

    public class FeedbackMetricViewModel
    {
        public string Name { get; set; } = string.Empty;
        public double Average { get; set; }
    }

    public class RecentFeedbackViewModel
    {
        public DateTime SubmittedAtUtc { get; set; }
        public string Difficulties { get; set; } = string.Empty;
        public int EaseOfUse { get; set; }
        public int Readability { get; set; }
        public int Navigation { get; set; }
        public int TaskCompletion { get; set; }
    }
}
