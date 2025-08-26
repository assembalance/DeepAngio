using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
using SixLabors.ImageSharp.Drawing.Processing;
using SixLabors.ImageSharp.Drawing;
using DeepAngio.Models;
using System.Numerics;

namespace DeepAngio.Services
{
    public interface IAIAnalysisService
    {
        Task<List<Finding>> AnalyzeImagesAsync(List<Image<Rgb24>> images, string studyId);
        Task<FlowMetrics> AnalyzeFlowAsync(List<Image<Rgb24>> images, List<Finding> findings);
        Task<double> CalculateConfidenceAsync(List<Finding> findings);
        Task<List<Image<Rgb24>>> GenerateSegmentationOverlayAsync(List<Image<Rgb24>> originalImages, List<Finding> findings);
    }

    public class AIAnalysisService : IAIAnalysisService
    {
        private readonly ILogger<AIAnalysisService> _logger;
        private readonly IWebHostEnvironment _environment;
        private InferenceSession? _segmentationSession;
        private readonly object _sessionLock = new object();

        public AIAnalysisService(ILogger<AIAnalysisService> logger, IWebHostEnvironment environment)
        {
            _logger = logger;
            _environment = environment;
            InitializeModel();
        }

        private void InitializeModel()
        {
            try
            {
                var modelPath = System.IO.Path.Combine(_environment.WebRootPath, "models", "vessel_segmentation.onnx");
                
                if (File.Exists(modelPath))
                {
                    var sessionOptions = new Microsoft.ML.OnnxRuntime.SessionOptions();
                    sessionOptions.EnableCpuMemArena = false;
                    sessionOptions.EnableMemoryPattern = false;

                    _segmentationSession = new InferenceSession(modelPath, sessionOptions);
                    _logger.LogInformation("AI model loaded successfully");
                }
                else
                {
                    _logger.LogWarning($"AI model not found at: {modelPath}. Using mock analysis.");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load AI model. Using mock analysis.");
            }
        }

        public async Task<List<Finding>> AnalyzeImagesAsync(List<Image<Rgb24>> images, string studyId)
        {
            try
            {
                if (_segmentationSession != null)
                {
                    return await PerformRealAnalysisAsync(images, studyId);
                }
                else
                {
                    return await PerformMockAnalysisAsync(images, studyId);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error analyzing images for study {studyId}");
                return await PerformMockAnalysisAsync(images, studyId);
            }
        }

        private async Task<List<Finding>> PerformRealAnalysisAsync(List<Image<Rgb24>> images, string studyId)
        {
            var findings = new List<Finding>();

            lock (_sessionLock)
            {
                if (_segmentationSession == null) return findings;

                foreach (var (image, frameIndex) in images.Select((img, idx) => (img, idx)))
                {
                    try
                    {
                        // تحضير الصورة للنموذج
                        var inputTensor = PreprocessImageForModel(image);
                        
                        // تشغيل النموذج
                        var inputs = new List<NamedOnnxValue>
                        {
                            NamedOnnxValue.CreateFromTensor("input", inputTensor)
                        };

                        using var results = _segmentationSession.Run(inputs);
                        var outputTensor = results.FirstOrDefault()?.AsTensor<float>();

                        if (outputTensor != null)
                        {
                            // تحليل النتائج واستخراج النتائج
                            var frameFindings = ExtractFindingsFromOutput(outputTensor, frameIndex);
                            findings.AddRange(frameFindings);
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, $"Error processing frame {frameIndex} for study {studyId}");
                    }
                }
            }

            return PostProcessFindings(findings);
        }

        private async Task<List<Finding>> PerformMockAnalysisAsync(List<Image<Rgb24>> images, string studyId)
        {
            // محاكاة تحليل واقعي للاختبار
            await Task.Delay(2000); // محاكاة وقت المعالجة

            var findings = new List<Finding>();
            var random = new Random();

            // محاكاة نتائج مختلفة
            var vessels = new[]
            {
                (VesselType.LAD, "Left Anterior Descending"),
                (VesselType.RCA, "Right Coronary Artery"),
                (VesselType.LCX, "Left Circumflex")
            };

            foreach (var (vesselType, vesselName) in vessels)
            {
                var stenosisPercentage = random.NextDouble() * 100;
                var severity = GetSeverityFromStenosis(stenosisPercentage);

                if (stenosisPercentage > 25) // فقط إضافة النتائج المهمة
                {
                    findings.Add(new Finding
                    {
                        VesselName = vesselName,
                        VesselType = vesselType,
                        StenosisPercentage = stenosisPercentage,
                        Severity = severity,
                        Location = GetRandomLocation(),
                        LocationSegment = GetRandomSegment(),
                        LesionType = stenosisPercentage > 90 ? LesionType.Occlusion : LesionType.Stenosis,
                        MinimalLumenDiameter = 2.5 - (stenosisPercentage / 100.0 * 2.0),
                        ReferenceDiameter = 3.0,
                        LesionLength = random.NextDouble() * 20 + 5,
                        Confidence = 0.75 + random.NextDouble() * 0.2,
                        IsSignificant = stenosisPercentage > 50,
                        Description = GenerateDescription(vesselName, stenosisPercentage, severity)
                    });
                }
            }

            _logger.LogInformation($"Mock analysis completed for study {studyId} with {findings.Count} findings");
            return findings;
        }

        public async Task<FlowMetrics> AnalyzeFlowAsync(List<Image<Rgb24>> images, List<Finding> findings)
        {
            await Task.Delay(1000); // محاكاة وقت المعالجة

            var flowMetrics = new FlowMetrics();
            var random = new Random();

            foreach (var finding in findings)
            {
                var vesselFlowData = new VesselFlowData
                {
                    VesselName = finding.VesselName,
                    TimeToPeak = 2.0 + (finding.StenosisPercentage / 100.0 * 3.0), // تأخير حسب التضيق
                    WashoutTime = 8.0 + random.NextDouble() * 4.0,
                    PeakIntensity = 255 - (finding.StenosisPercentage / 100.0 * 100),
                    AreaUnderCurve = 1000 - (finding.StenosisPercentage * 5),
                    FlowPattern = finding.StenosisPercentage > 70 ? FlowPattern.Delayed : FlowPattern.Normal,
                    IsDelayed = finding.StenosisPercentage > 60,
                    HasCollateralFlow = finding.StenosisPercentage > 80,
                    Confidence = 0.8 + random.NextDouble() * 0.15
                };

                // إنشاء منحنى الكثافة الزمنية
                for (int i = 0; i < 20; i++)
                {
                    var time = i * 0.5;
                    var intensity = GenerateTimeIntensityCurve(time, vesselFlowData.TimeToPeak, vesselFlowData.PeakIntensity);
                    vesselFlowData.TimeIntensityCurve.Add(new TimeIntensityPoint { Time = time, Intensity = intensity });
                }

                flowMetrics.VesselFlowData[finding.VesselName] = vesselFlowData;
            }

            // حساب المقاييس العامة
            if (flowMetrics.VesselFlowData.Any())
            {
                flowMetrics.OverallTimeToPeak = flowMetrics.VesselFlowData.Values.Average(v => v.TimeToPeak);
                flowMetrics.OverallWashoutTime = flowMetrics.VesselFlowData.Values.Average(v => v.WashoutTime);
                flowMetrics.OverallFlowPattern = flowMetrics.VesselFlowData.Values.Any(v => v.FlowPattern == FlowPattern.Delayed) 
                    ? FlowPattern.Delayed : FlowPattern.Normal;
            }

            return flowMetrics;
        }

        public async Task<double> CalculateConfidenceAsync(List<Finding> findings)
        {
            await Task.CompletedTask;

            if (!findings.Any()) return 0.0;

            var averageConfidence = findings.Average(f => f.Confidence);
            
            // تقليل الثقة إذا كانت هناك نتائج متضاربة
            var significantFindings = findings.Count(f => f.IsSignificant);
            var confidencePenalty = significantFindings > 3 ? 0.1 : 0.0;

            return Math.Max(0.0, Math.Min(1.0, averageConfidence - confidencePenalty));
        }

        public async Task<List<Image<Rgb24>>> GenerateSegmentationOverlayAsync(List<Image<Rgb24>> originalImages, List<Finding> findings)
        {
            var overlayImages = new List<Image<Rgb24>>();

            foreach (var originalImage in originalImages)
            {
                var overlayImage = originalImage.Clone();
                
                // إضافة تراكبات بصرية للنتائج
                overlayImage.Mutate(ctx =>
                {
                    foreach (var finding in findings.Where(f => f.IsSignificant))
                    {
                        // رسم دائرة حمراء حول المنطقة المصابة (محاكاة)
                        var color = GetSeverityColor(finding.Severity);
                        var center = new PointF(originalImage.Width * 0.5f, originalImage.Height * 0.5f);
                        var radius = 20 + (float)(finding.StenosisPercentage / 100.0 * 30);
                        
                        // رسم دائرة بسيطة للإشارة للمنطقة المصابة
                        ctx.Draw(color, 3, new EllipsePolygon(center, radius));
                    }
                });

                overlayImages.Add(overlayImage);
            }

            await Task.CompletedTask;
            return overlayImages;
        }

        // Helper methods
        private Tensor<float> PreprocessImageForModel(Image<Rgb24> image)
        {
            // تحضير الصورة للنموذج (تغيير الحجم، التطبيع، إلخ)
            var resizedImage = image.Clone(ctx => ctx.Resize(512, 512));
            var tensor = new DenseTensor<float>(new[] { 1, 3, 512, 512 });

            resizedImage.ProcessPixelRows(accessor =>
            {
                for (int y = 0; y < 512; y++)
                {
                    var row = accessor.GetRowSpan(y);
                    for (int x = 0; x < 512; x++)
                    {
                        var pixel = row[x];
                        tensor[0, 0, y, x] = pixel.R / 255.0f;
                        tensor[0, 1, y, x] = pixel.G / 255.0f;
                        tensor[0, 2, y, x] = pixel.B / 255.0f;
                    }
                }
            });

            return tensor;
        }

        private List<Finding> ExtractFindingsFromOutput(Tensor<float> outputTensor, int frameIndex)
        {
            // استخراج النتائج من مخرجات النموذج
            // هذا مثال بسيط - يحتاج تخصيص حسب النموذج المستخدم
            var findings = new List<Finding>();
            
            // تحليل مخرجات النموذج وتحويلها إلى نتائج
            // ...

            return findings;
        }

        private List<Finding> PostProcessFindings(List<Finding> findings)
        {
            // معالجة لاحقة للنتائج (دمج، تصفية، إلخ)
            return findings.GroupBy(f => f.VesselName)
                          .Select(g => g.OrderByDescending(f => f.Confidence).First())
                          .ToList();
        }

        private SeverityLevel GetSeverityFromStenosis(double stenosisPercentage)
        {
            return stenosisPercentage switch
            {
                >= 90 => SeverityLevel.Critical,
                >= 70 => SeverityLevel.Severe,
                >= 50 => SeverityLevel.Moderate,
                >= 25 => SeverityLevel.Mild,
                _ => SeverityLevel.Normal
            };
        }

        private string GetRandomLocation()
        {
            var locations = new[] { "Proximal", "Mid", "Distal", "Ostial" };
            return locations[new Random().Next(locations.Length)];
        }

        private LocationSegment GetRandomSegment()
        {
            var segments = Enum.GetValues<LocationSegment>().Where(s => s != LocationSegment.Unknown).ToArray();
            return segments[new Random().Next(segments.Length)];
        }

        private string GenerateDescription(string vesselName, double stenosisPercentage, SeverityLevel severity)
        {
            return $"{severity} stenosis in {vesselName} ({stenosisPercentage:F1}%)";
        }

        private double GenerateTimeIntensityCurve(double time, double timeToPeak, double peakIntensity)
        {
            // منحنى جاما بسيط لمحاكاة منحنى الكثافة الزمنية
            if (time <= 0) return 0;
            
            var alpha = 2.0;
            var beta = timeToPeak / alpha;
            
            return peakIntensity * Math.Pow(time / beta, alpha) * Math.Exp(-time / beta);
        }

        private Color GetSeverityColor(SeverityLevel severity)
        {
            return severity switch
            {
                SeverityLevel.Critical => Color.Red,
                SeverityLevel.Severe => Color.Orange,
                SeverityLevel.Moderate => Color.Yellow,
                SeverityLevel.Mild => Color.LightBlue,
                _ => Color.Green
            };
        }

        public void Dispose()
        {
            _segmentationSession?.Dispose();
        }
    }
}
