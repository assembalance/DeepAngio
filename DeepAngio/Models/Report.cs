namespace DeepAngio.Models
{
    public class Report
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        
        public string StudyId { get; set; } = string.Empty;
        
        public DateTime GeneratedAt { get; set; } = DateTime.Now;
        
        public List<Finding> Findings { get; set; } = new List<Finding>();
        
        public FlowMetrics FlowMetrics { get; set; } = new FlowMetrics();
        
        public string OverallAssessment { get; set; } = string.Empty;
        
        public SeverityLevel OverallSeverity { get; set; } = SeverityLevel.Normal;
        
        public List<ClinicalRecommendation> Recommendations { get; set; } = new List<ClinicalRecommendation>();
        
        public string PdfPath { get; set; } = string.Empty;
        
        public double AiConfidence { get; set; } = 0.0;
        
        public bool RequiresManualReview { get; set; } = false;
        
        public string? ReviewNotes { get; set; }
        
        public List<string> ProcessedImages { get; set; } = new List<string>();
        
        public List<string> SegmentationImages { get; set; } = new List<string>();
    }

    public enum SeverityLevel
    {
        Normal,
        Mild,
        Moderate,
        Severe,
        Critical
    }
}
