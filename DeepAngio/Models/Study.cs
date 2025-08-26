using System.ComponentModel.DataAnnotations;

namespace DeepAngio.Models
{
    public class Study
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        
        [Required]
        public string PatientId { get; set; } = string.Empty;
        
        public string PatientName { get; set; } = string.Empty;
        
        public DateTime StudyDate { get; set; } = DateTime.Now;
        
        public string StudyDescription { get; set; } = string.Empty;
        
        public string Modality { get; set; } = "XA"; // X-Ray Angiography
        
        public StudyStatus Status { get; set; } = StudyStatus.Uploaded;
        
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        
        public DateTime? ProcessedAt { get; set; }
        
        public string InputPath { get; set; } = string.Empty;
        
        public string OutputPath { get; set; } = string.Empty;
        
        public List<string> DicomFiles { get; set; } = new List<string>();
        
        public Report? Report { get; set; }
        
        public string? ErrorMessage { get; set; }
        
        public double? ProcessingTimeSeconds { get; set; }
    }

    public enum StudyStatus
    {
        Uploaded,
        Processing,
        Completed,
        Failed
    }
}
