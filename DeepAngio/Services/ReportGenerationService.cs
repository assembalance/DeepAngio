using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using DeepAngio.Models;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace DeepAngio.Services
{
    public interface IReportGenerationService
    {
        Task<string> GenerateReportAsync(Study study, Report report);
        Task<byte[]> GenerateReportBytesAsync(Study study, Report report);
    }

    public class ReportGenerationService : IReportGenerationService
    {
        private readonly ILogger<ReportGenerationService> _logger;
        private readonly IWebHostEnvironment _environment;

        public ReportGenerationService(ILogger<ReportGenerationService> logger, IWebHostEnvironment environment)
        {
            _logger = logger;
            _environment = environment;
            
            // تكوين QuestPDF
            QuestPDF.Settings.License = LicenseType.Community;
        }

        public async Task<string> GenerateReportAsync(Study study, Report report)
        {
            try
            {
                var reportBytes = await GenerateReportBytesAsync(study, report);
                
                var studyPath = Path.Combine(_environment.WebRootPath, "Studies", study.Id);
                var reportPath = Path.Combine(studyPath, "report");
                Directory.CreateDirectory(reportPath);
                
                var fileName = $"Report_{study.Id}_{DateTime.Now:yyyyMMdd_HHmmss}.pdf";
                var filePath = Path.Combine(reportPath, fileName);
                
                await File.WriteAllBytesAsync(filePath, reportBytes);
                
                _logger.LogInformation($"Report generated successfully: {filePath}");
                return filePath;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error generating report for study {study.Id}");
                throw;
            }
        }

        public async Task<byte[]> GenerateReportBytesAsync(Study study, Report report)
        {
            return await Task.Run(() =>
            {
                var document = Document.Create(container =>
                {
                    container.Page(page =>
                    {
                        page.Size(PageSizes.A4);
                        page.Margin(2, Unit.Centimetre);
                        page.PageColor(Colors.White);
                        page.DefaultTextStyle(x => x.FontSize(10).FontFamily("Arial"));

                        page.Header()
                            .Text("Coronary Angiography Analysis Report")
                            .SemiBold().FontSize(18).FontColor(Colors.Blue.Medium);

                        page.Content()
                            .PaddingVertical(1, Unit.Centimetre)
                            .Column(column =>
                            {
                                // معلومات الدراسة
                                column.Item().Element(ComposeStudyInfo);
                                
                                column.Item().PaddingTop(20).Element(ComposeExecutiveSummary);
                                
                                // النتائج التفصيلية
                                column.Item().PaddingTop(20).Element(ComposeFindings);
                                
                                // قياسات التدفق
                                column.Item().PaddingTop(20).Element(ComposeFlowMetrics);
                                
                                // التوصيات
                                column.Item().PaddingTop(20).Element(ComposeRecommendations);
                                
                                // الصور
                                column.Item().PaddingTop(20).Element(ComposeImages);
                            });

                        page.Footer()
                            .AlignCenter()
                            .Text(x =>
                            {
                                x.Span("Generated on ");
                                x.Span($"{DateTime.Now:yyyy-MM-dd HH:mm:ss}").SemiBold();
                                x.Span(" | Page ");
                                x.CurrentPageNumber();
                                x.Span(" of ");
                                x.TotalPages();
                            });
                    });
                });

                return document.GeneratePdf();
            });

            void ComposeStudyInfo(IContainer container)
            {
                container.Background(Colors.Grey.Lighten3).Padding(10).Column(column =>
                {
                    column.Spacing(5);
                    
                    column.Item().Text("Study Information").SemiBold().FontSize(14);
                    
                    column.Item().Row(row =>
                    {
                        row.RelativeItem().Text($"Study ID: {study.Id}");
                        row.RelativeItem().Text($"Date: {study.StudyDate:yyyy-MM-dd}");
                    });
                    
                    column.Item().Row(row =>
                    {
                        row.RelativeItem().Text($"Patient ID: {study.PatientId}");
                        row.RelativeItem().Text($"Modality: {study.Modality}");
                    });
                    
                    if (!string.IsNullOrEmpty(study.StudyDescription))
                    {
                        column.Item().Text($"Description: {study.StudyDescription}");
                    }
                });
            }

            void ComposeExecutiveSummary(IContainer container)
            {
                container.Column(column =>
                {
                    column.Spacing(10);
                    
                    column.Item().Text("Executive Summary").SemiBold().FontSize(14).FontColor(Colors.Blue.Medium);
                    
                    column.Item().PaddingLeft(10).Column(summaryColumn =>
                    {
                        summaryColumn.Item().Text($"Overall Assessment: {report.OverallAssessment}");
                        summaryColumn.Item().Text($"Severity Level: {report.OverallSeverity}");
                        summaryColumn.Item().Text($"AI Confidence: {report.AiConfidence:P1}");
                        
                        if (report.RequiresManualReview)
                        {
                            summaryColumn.Item().Text("⚠️ Manual Review Required").FontColor(Colors.Red.Medium).SemiBold();
                        }
                        
                        var significantFindings = report.Findings.Count(f => f.IsSignificant);
                        summaryColumn.Item().Text($"Significant Findings: {significantFindings} vessel(s)");
                    });
                });
            }

            void ComposeFindings(IContainer container)
            {
                container.Column(column =>
                {
                    column.Spacing(10);
                    
                    column.Item().Text("Detailed Findings").SemiBold().FontSize(14).FontColor(Colors.Blue.Medium);
                    
                    if (!report.Findings.Any())
                    {
                        column.Item().Text("No significant findings detected.").FontColor(Colors.Green.Medium);
                        return;
                    }
                    
                    column.Item().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn(2); // Vessel
                            columns.RelativeColumn(1); // Location
                            columns.RelativeColumn(1); // Stenosis %
                            columns.RelativeColumn(1); // Severity
                            columns.RelativeColumn(2); // Description
                        });
                        
                        // Header
                        table.Header(header =>
                        {
                            header.Cell().Element(CellStyle).Text("Vessel").SemiBold();
                            header.Cell().Element(CellStyle).Text("Location").SemiBold();
                            header.Cell().Element(CellStyle).Text("Stenosis %").SemiBold();
                            header.Cell().Element(CellStyle).Text("Severity").SemiBold();
                            header.Cell().Element(CellStyle).Text("Description").SemiBold();
                            
                            static IContainer CellStyle(IContainer container)
                            {
                                return container.DefaultTextStyle(x => x.SemiBold()).PaddingVertical(5).BorderBottom(1).BorderColor(Colors.Black);
                            }
                        });
                        
                        // Data rows
                        foreach (var finding in report.Findings.OrderByDescending(f => f.StenosisPercentage))
                        {
                            table.Cell().Element(CellStyle).Text(finding.VesselName);
                            table.Cell().Element(CellStyle).Text(finding.Location);
                            table.Cell().Element(CellStyle).Text($"{finding.StenosisPercentage:F1}%");
                            table.Cell().Element(CellStyle).Text(finding.Severity.ToString()).FontColor(GetSeverityColor(finding.Severity));
                            table.Cell().Element(CellStyle).Text(finding.Description);
                            
                            static IContainer CellStyle(IContainer container)
                            {
                                return container.BorderBottom(1).BorderColor(Colors.Grey.Lighten2).PaddingVertical(5);
                            }
                        }
                    });
                });
            }

            void ComposeFlowMetrics(IContainer container)
            {
                if (!report.FlowMetrics.VesselFlowData.Any()) return;
                
                container.Column(column =>
                {
                    column.Spacing(10);
                    
                    column.Item().Text("Flow Analysis").SemiBold().FontSize(14).FontColor(Colors.Blue.Medium);
                    
                    column.Item().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn(2); // Vessel
                            columns.RelativeColumn(1); // Time to Peak
                            columns.RelativeColumn(1); // Flow Pattern
                            columns.RelativeColumn(1); // Delayed
                            columns.RelativeColumn(1); // Collateral
                        });
                        
                        // Header
                        table.Header(header =>
                        {
                            header.Cell().Element(CellStyle).Text("Vessel").SemiBold();
                            header.Cell().Element(CellStyle).Text("Time to Peak (s)").SemiBold();
                            header.Cell().Element(CellStyle).Text("Flow Pattern").SemiBold();
                            header.Cell().Element(CellStyle).Text("Delayed").SemiBold();
                            header.Cell().Element(CellStyle).Text("Collateral").SemiBold();
                            
                            static IContainer CellStyle(IContainer container)
                            {
                                return container.DefaultTextStyle(x => x.SemiBold()).PaddingVertical(5).BorderBottom(1).BorderColor(Colors.Black);
                            }
                        });
                        
                        // Data rows
                        foreach (var kvp in report.FlowMetrics.VesselFlowData)
                        {
                            var flowData = kvp.Value;
                            table.Cell().Element(CellStyle).Text(flowData.VesselName);
                            table.Cell().Element(CellStyle).Text($"{flowData.TimeToPeak:F1}");
                            table.Cell().Element(CellStyle).Text(flowData.FlowPattern.ToString());
                            table.Cell().Element(CellStyle).Text(flowData.IsDelayed ? "Yes" : "No").FontColor(flowData.IsDelayed ? Colors.Red.Medium : Colors.Green.Medium);
                            table.Cell().Element(CellStyle).Text(flowData.HasCollateralFlow ? "Yes" : "No").FontColor(flowData.HasCollateralFlow ? Colors.Orange.Medium : Colors.Green.Medium);
                            
                            static IContainer CellStyle(IContainer container)
                            {
                                return container.BorderBottom(1).BorderColor(Colors.Grey.Lighten2).PaddingVertical(5);
                            }
                        }
                    });
                });
            }

            void ComposeRecommendations(IContainer container)
            {
                if (!report.Recommendations.Any()) return;
                
                container.Column(column =>
                {
                    column.Spacing(10);
                    
                    column.Item().Text("Clinical Recommendations").SemiBold().FontSize(14).FontColor(Colors.Blue.Medium);
                    
                    foreach (var recommendation in report.Recommendations.OrderBy(r => r.Priority))
                    {
                        column.Item().PaddingLeft(10).Column(recColumn =>
                        {
                            recColumn.Item().Row(row =>
                            {
                                row.RelativeItem().Text($"• {recommendation.Title}").SemiBold();
                                row.ConstantItem(80).Text(recommendation.Urgency.ToString()).FontColor(GetUrgencyColor(recommendation.Urgency));
                            });
                            
                            recColumn.Item().PaddingLeft(15).Text(recommendation.Description);
                            
                            if (!string.IsNullOrEmpty(recommendation.Rationale))
                            {
                                recColumn.Item().PaddingLeft(15).Text($"Rationale: {recommendation.Rationale}").FontSize(9).FontColor(Colors.Grey.Darken1);
                            }
                        });
                    }
                });
            }

            void ComposeImages(IContainer container)
            {
                container.Column(column =>
                {
                    column.Item().Text("Images").SemiBold().FontSize(14).FontColor(Colors.Blue.Medium);
                    column.Item().Text("Original and processed images are available in the study folder.").FontSize(9);
                });
            }
        }

        private string GetSeverityColor(SeverityLevel severity)
        {
            return severity switch
            {
                SeverityLevel.Critical => Colors.Red.Medium,
                SeverityLevel.Severe => Colors.Orange.Medium,
                SeverityLevel.Moderate => Colors.Yellow.Darken2,
                SeverityLevel.Mild => Colors.Blue.Lighten2,
                _ => Colors.Green.Medium
            };
        }

        private string GetUrgencyColor(UrgencyLevel urgency)
        {
            return urgency switch
            {
                UrgencyLevel.Emergency => Colors.Red.Medium,
                UrgencyLevel.Urgent => Colors.Orange.Medium,
                UrgencyLevel.SemiUrgent => Colors.Yellow.Darken2,
                _ => Colors.Green.Medium
            };
        }
    }
}
