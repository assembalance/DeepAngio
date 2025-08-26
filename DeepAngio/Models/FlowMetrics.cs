namespace DeepAngio.Models
{
    public class FlowMetrics
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        
        public Dictionary<string, VesselFlowData> VesselFlowData { get; set; } = new Dictionary<string, VesselFlowData>();
        
        public double OverallTimeToPeak { get; set; } = 0.0;
        
        public double OverallWashoutTime { get; set; } = 0.0;
        
        public FlowPattern OverallFlowPattern { get; set; } = FlowPattern.Normal;
        
        public double ContrastArrivalTime { get; set; } = 0.0;
        
        public double PeakIntensityTime { get; set; } = 0.0;
        
        public string Notes { get; set; } = string.Empty;
    }

    public class VesselFlowData
    {
        public string VesselName { get; set; } = string.Empty;
        
        public double TimeToPeak { get; set; } = 0.0;
        
        public double WashoutTime { get; set; } = 0.0;
        
        public double PeakIntensity { get; set; } = 0.0;
        
        public double AreaUnderCurve { get; set; } = 0.0;
        
        public FlowPattern FlowPattern { get; set; } = FlowPattern.Normal;
        
        public bool IsDelayed { get; set; } = false;
        
        public bool HasCollateralFlow { get; set; } = false;
        
        public double Confidence { get; set; } = 0.0;
        
        public List<TimeIntensityPoint> TimeIntensityCurve { get; set; } = new List<TimeIntensityPoint>();
    }

    public class TimeIntensityPoint
    {
        public double Time { get; set; }
        public double Intensity { get; set; }
    }

    public enum FlowPattern
    {
        Normal,
        Delayed,
        Reduced,
        Absent,
        Retrograde,
        Collateral
    }
}
