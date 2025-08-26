namespace DeepAngio.Models
{
    public class ClinicalRecommendation
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        
        public RecommendationType Type { get; set; } = RecommendationType.Medical;
        
        public string Title { get; set; } = string.Empty;
        
        public string Description { get; set; } = string.Empty;
        
        public UrgencyLevel Urgency { get; set; } = UrgencyLevel.Routine;
        
        public string VesselName { get; set; } = string.Empty;
        
        public double StenosisPercentage { get; set; } = 0.0;
        
        public string Rationale { get; set; } = string.Empty;
        
        public List<string> AlternativeOptions { get; set; } = new List<string>();
        
        public string GuidelineReference { get; set; } = string.Empty;
        
        public int Priority { get; set; } = 1;
    }

    public enum RecommendationType
    {
        Medical,           // دوائي
        PCI,              // قسطرة علاجية
        CABG,             // جراحة
        Lifestyle,        // تغيير نمط الحياة
        FollowUp,         // متابعة
        FunctionalTest,   // اختبار وظيفي
        ImagingFollowUp,  // متابعة بالأشعة
        Emergency         // طوارئ
    }

    public enum UrgencyLevel
    {
        Emergency,    // طوارئ فورية
        Urgent,       // عاجل (خلال 24 ساعة)
        SemiUrgent,   // شبه عاجل (خلال أسبوع)
        Routine       // روتيني
    }

    public static class RecommendationGenerator
    {
        public static List<ClinicalRecommendation> GenerateRecommendations(List<Finding> findings)
        {
            var recommendations = new List<ClinicalRecommendation>();

            foreach (var finding in findings)
            {
                recommendations.AddRange(GetRecommendationsForFinding(finding));
            }

            // إضافة توصيات عامة
            recommendations.AddRange(GetGeneralRecommendations(findings));

            return recommendations.OrderBy(r => r.Priority).ToList();
        }

        private static List<ClinicalRecommendation> GetRecommendationsForFinding(Finding finding)
        {
            var recommendations = new List<ClinicalRecommendation>();

            if (finding.StenosisPercentage >= 90)
            {
                // انسداد شديد جداً
                recommendations.Add(new ClinicalRecommendation
                {
                    Type = RecommendationType.Emergency,
                    Title = $"Emergency PCI for {finding.VesselName}",
                    Description = $"Critical stenosis ({finding.StenosisPercentage:F1}%) in {finding.VesselName} requires immediate intervention",
                    Urgency = UrgencyLevel.Emergency,
                    VesselName = finding.VesselName,
                    StenosisPercentage = finding.StenosisPercentage,
                    Rationale = "Critical stenosis with high risk of acute coronary syndrome",
                    GuidelineReference = "ESC/EACTS Guidelines 2018",
                    Priority = 1
                });
            }
            else if (finding.StenosisPercentage >= 70)
            {
                // انسداد شديد
                recommendations.Add(new ClinicalRecommendation
                {
                    Type = RecommendationType.PCI,
                    Title = $"PCI recommended for {finding.VesselName}",
                    Description = $"Severe stenosis ({finding.StenosisPercentage:F1}%) in {finding.VesselName} - consider PCI",
                    Urgency = UrgencyLevel.Urgent,
                    VesselName = finding.VesselName,
                    StenosisPercentage = finding.StenosisPercentage,
                    Rationale = "Severe stenosis likely to cause ischemia",
                    AlternativeOptions = new List<string> { "CABG if multi-vessel disease", "Medical therapy if high surgical risk" },
                    GuidelineReference = "ACC/AHA Guidelines 2021",
                    Priority = 2
                });
            }
            else if (finding.StenosisPercentage >= 50)
            {
                // انسداد متوسط
                recommendations.Add(new ClinicalRecommendation
                {
                    Type = RecommendationType.FunctionalTest,
                    Title = $"Functional assessment for {finding.VesselName}",
                    Description = $"Moderate stenosis ({finding.StenosisPercentage:F1}%) - consider stress testing",
                    Urgency = UrgencyLevel.SemiUrgent,
                    VesselName = finding.VesselName,
                    StenosisPercentage = finding.StenosisPercentage,
                    Rationale = "Moderate stenosis requires functional assessment",
                    AlternativeOptions = new List<string> { "FFR measurement", "Stress echo", "Nuclear stress test" },
                    GuidelineReference = "ESC Guidelines 2019",
                    Priority = 3
                });
            }

            return recommendations;
        }

        private static List<ClinicalRecommendation> GetGeneralRecommendations(List<Finding> findings)
        {
            var recommendations = new List<ClinicalRecommendation>();

            // توصيات دوائية عامة
            recommendations.Add(new ClinicalRecommendation
            {
                Type = RecommendationType.Medical,
                Title = "Optimal Medical Therapy",
                Description = "Dual antiplatelet therapy, statin, ACE inhibitor/ARB, beta-blocker as appropriate",
                Urgency = UrgencyLevel.Routine,
                Rationale = "Standard medical therapy for coronary artery disease",
                GuidelineReference = "ESC/EAS Guidelines 2019",
                Priority = 4
            });

            // توصيات نمط الحياة
            recommendations.Add(new ClinicalRecommendation
            {
                Type = RecommendationType.Lifestyle,
                Title = "Lifestyle Modifications",
                Description = "Smoking cessation, regular exercise, Mediterranean diet, weight management",
                Urgency = UrgencyLevel.Routine,
                Rationale = "Lifestyle changes reduce cardiovascular risk",
                GuidelineReference = "ESC Prevention Guidelines 2021",
                Priority = 5
            });

            return recommendations;
        }
    }
}
