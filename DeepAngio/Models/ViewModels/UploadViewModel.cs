using System.ComponentModel.DataAnnotations;

namespace DeepAngio.Models.ViewModels
{
    public class UploadViewModel
    {
        [Required(ErrorMessage = "Please select DICOM files")]
        public List<IFormFile> DicomFiles { get; set; } = new List<IFormFile>();
        
        public string PatientId { get; set; } = string.Empty;
        
        public string PatientName { get; set; } = string.Empty;
        
        public string StudyDescription { get; set; } = string.Empty;
        
        public DateTime StudyDate { get; set; } = DateTime.Now;
        
        public bool RemovePatientInfo { get; set; } = true;
        
        public bool GenerateReport { get; set; } = true;
    }

    public class StudyResultViewModel
    {
        public Study Study { get; set; } = new Study();

        public Report? Report { get; set; }

        public List<string> ProcessedImages { get; set; } = new List<string>();

        public List<string> SegmentationImages { get; set; } = new List<string>();

        public bool IsProcessing { get; set; } = false;

        public string? ErrorMessage { get; set; }

        public double ProcessingProgress { get; set; } = 0.0;

        // Helper properties for the view
        public string Id => Study.Id;
        public StudyStatus Status => Study.Status;
        public string PatientId => Study.PatientId;
        public string PatientName => Study.PatientName;
        public DateTime StudyDate => Study.StudyDate;
        public DateTime CreatedAt => Study.CreatedAt;
        public string StudyDescription => Study.StudyDescription;
        public string Modality => Study.Modality;
        public List<string> DicomFiles => Study.DicomFiles;
        public double ProcessingTimeSeconds => Study.ProcessingTimeSeconds ?? 0.0;
        public DateTime? ProcessedAt => Study.ProcessedAt;

        public bool IsCompleted => Status == StudyStatus.Completed;
        public bool IsFailed => Status == StudyStatus.Failed;
        public bool HasReport => Report != null;
        public bool HasFindings => Report?.Findings?.Any() == true;
        public bool HasRecommendations => Report?.Recommendations?.Any() == true;

        public string StatusDisplayName => Status switch
        {
            StudyStatus.Uploaded => "Uploaded",
            StudyStatus.Processing => "Processing",
            StudyStatus.Completed => "Completed",
            StudyStatus.Failed => "Failed",
            _ => "Unknown"
        };

        public string StatusBadgeClass => Status switch
        {
            StudyStatus.Uploaded => "bg-info",
            StudyStatus.Processing => "bg-warning",
            StudyStatus.Completed => "bg-success",
            StudyStatus.Failed => "bg-danger",
            _ => "bg-secondary"
        };
    }

    public class StudyListViewModel
    {
        public List<Study> Studies { get; set; } = new List<Study>();
        
        public int TotalStudies { get; set; } = 0;
        
        public int CompletedStudies { get; set; } = 0;
        
        public int ProcessingStudies { get; set; } = 0;
        
        public int FailedStudies { get; set; } = 0;
    }
}
