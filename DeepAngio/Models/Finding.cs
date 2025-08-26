namespace DeepAngio.Models
{
    public class Finding
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        
        public string VesselName { get; set; } = string.Empty;
        
        public VesselType VesselType { get; set; } = VesselType.Unknown;
        
        public double StenosisPercentage { get; set; } = 0.0;
        
        public SeverityLevel Severity { get; set; } = SeverityLevel.Normal;
        
        public string Location { get; set; } = string.Empty;
        
        public LocationSegment LocationSegment { get; set; } = LocationSegment.Unknown;
        
        public LesionType LesionType { get; set; } = LesionType.None;
        
        public double MinimalLumenDiameter { get; set; } = 0.0;
        
        public double ReferenceDiameter { get; set; } = 0.0;
        
        public double LesionLength { get; set; } = 0.0;
        
        public double Confidence { get; set; } = 0.0;
        
        public bool IsSignificant { get; set; } = false;
        
        public string Description { get; set; } = string.Empty;
        
        public List<Coordinate> LesionCoordinates { get; set; } = new List<Coordinate>();
    }

    public enum VesselType
    {
        Unknown,
        LAD,    // Left Anterior Descending
        LCX,    // Left Circumflex
        RCA,    // Right Coronary Artery
        LM,     // Left Main
        D1,     // First Diagonal
        D2,     // Second Diagonal
        OM1,    // First Obtuse Marginal
        OM2,    // Second Obtuse Marginal
        PDA,    // Posterior Descending Artery
        PLV     // Posterior Left Ventricular
    }

    public enum LocationSegment
    {
        Unknown,
        Proximal,
        Mid,
        Distal,
        Ostial
    }

    public enum LesionType
    {
        None,
        Stenosis,
        Occlusion,
        Calcification,
        Thrombus,
        Dissection
    }

    public class Coordinate
    {
        public double X { get; set; }
        public double Y { get; set; }
        public int FrameNumber { get; set; }
    }
}
