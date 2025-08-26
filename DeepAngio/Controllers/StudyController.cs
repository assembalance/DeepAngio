using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DeepAngio.Models;
using DeepAngio.Models.ViewModels;
using DeepAngio.Services;
using DeepAngio.Data;
using System.Diagnostics;
using SixLabors.ImageSharp.Formats.Png;
using FellowOakDicom;
using System.IO.Compression;

namespace DeepAngio.Controllers
{
    public class StudyController : Controller
    {
        private readonly ILogger<StudyController> _logger;
        private readonly IDicomProcessingService _dicomService;
        private readonly IMediaProcessingService _mediaService;
        private readonly IAIAnalysisService _aiService;
        private readonly IReportGenerationService _reportService;
        private readonly IWebHostEnvironment _environment;
        private readonly DeepAngioDbContext _context;
        private readonly IServiceScopeFactory _serviceScopeFactory;

        public StudyController(
            ILogger<StudyController> logger,
            IDicomProcessingService dicomService,
            IMediaProcessingService mediaService,
            IAIAnalysisService aiService,
            IReportGenerationService reportService,
            IWebHostEnvironment environment,
            DeepAngioDbContext context,
            IServiceScopeFactory serviceScopeFactory)
        {
            _logger = logger;
            _dicomService = dicomService;
            _mediaService = mediaService;
            _aiService = aiService;
            _reportService = reportService;
            _environment = environment;
            _context = context;
            _serviceScopeFactory = serviceScopeFactory;
        }

        [HttpGet]
        public IActionResult Upload()
        {
            return View(new UploadViewModel());
        }

        [HttpPost]
        public async Task<IActionResult> Upload(UploadViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                // إنشاء دراسة جديدة
                var study = new Study
                {
                    PatientId = model.PatientId,
                    PatientName = model.PatientName,
                    StudyDescription = model.StudyDescription,
                    StudyDate = model.StudyDate,
                    Status = StudyStatus.Uploaded
                };

                // حفظ الدراسة في قاعدة البيانات
                _context.Studies.Add(study);
                await _context.SaveChangesAsync();

                // نسخ محتوى الملفات قبل بدء المعالجة في الخلفية
                var fileData = new List<(string FileName, byte[] Content, string ContentType)>();
                foreach (var file in model.DicomFiles)
                {
                    using var memoryStream = new MemoryStream();
                    await file.CopyToAsync(memoryStream);
                    fileData.Add((file.FileName, memoryStream.ToArray(), file.ContentType));
                }

                // بدء المعالجة في الخلفية مع البيانات المنسوخة
                _ = ProcessStudyInBackgroundAsync(study.Id, fileData, model.RemovePatientInfo, model.GenerateReport);

                // إعادة توجيه إلى صفحة النتائج
                return RedirectToAction("Results", new { id = study.Id });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error uploading study");
                ModelState.AddModelError("", "An error occurred while uploading the study. Please try again.");
                return View(model);
            }
        }

        [HttpGet]
        public async Task<IActionResult> Results(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return NotFound();
            }

            var study = await _context.Studies
                .Include(s => s.Report)
                    .ThenInclude(r => r.Findings)
                .Include(s => s.Report)
                    .ThenInclude(r => r.Recommendations)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (study == null)
            {
                return NotFound();
            }
            var viewModel = new StudyResultViewModel
            {
                Study = study,
                Report = study.Report,
                IsProcessing = study.Status == StudyStatus.Processing || study.Status == StudyStatus.Uploaded,
                ErrorMessage = study.ErrorMessage
            };

            // إضافة مسارات الصور المعالجة
            var studyPath = Path.Combine(_environment.WebRootPath, "Studies", id);
            var processedPath = Path.Combine(studyPath, "processed");
            var segmentationPath = Path.Combine(studyPath, "segmentation");

            if (Directory.Exists(processedPath))
            {
                viewModel.ProcessedImages = Directory.GetFiles(processedPath, "*.png")
                    .Select(f => $"/Studies/{id}/processed/{Path.GetFileName(f)}")
                    .ToList();
            }

            if (Directory.Exists(segmentationPath))
            {
                viewModel.SegmentationImages = Directory.GetFiles(segmentationPath, "*.png")
                    .Select(f => $"/Studies/{id}/segmentation/{Path.GetFileName(f)}")
                    .ToList();
            }

            return View(viewModel);
        }

        [HttpGet]
        public async Task<IActionResult> List()
        {
            var studies = await _context.Studies
                .Include(s => s.Report)
                .OrderByDescending(s => s.CreatedAt)
                .ToListAsync();

            var viewModel = new StudyListViewModel
            {
                Studies = studies,
                TotalStudies = studies.Count,
                CompletedStudies = studies.Count(s => s.Status == StudyStatus.Completed),
                ProcessingStudies = studies.Count(s => s.Status == StudyStatus.Processing),
                FailedStudies = studies.Count(s => s.Status == StudyStatus.Failed)
            };

            return View(viewModel);
        }

        [HttpGet]
        public async Task<IActionResult> DownloadReport(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return NotFound();
            }

            var study = await _context.Studies
                .Include(s => s.Report)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (study == null)
            {
                return NotFound();
            }
            if (study.Report == null || string.IsNullOrEmpty(study.Report.PdfPath))
            {
                return NotFound("Report not available");
            }

            if (!System.IO.File.Exists(study.Report.PdfPath))
            {
                return NotFound("Report file not found");
            }

            var fileBytes = await System.IO.File.ReadAllBytesAsync(study.Report.PdfPath);
            var fileName = $"Report_{study.PatientId}_{study.StudyDate:yyyyMMdd}.pdf";

            return File(fileBytes, "application/pdf", fileName);
        }

        [HttpGet]
        public async Task<IActionResult> GetStatus(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return Json(new { success = false, message = "Study not found" });
            }

            var study = await _context.Studies
                .Include(s => s.Report)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (study == null)
            {
                return Json(new { success = false, message = "Study not found" });
            }
            return Json(new
            {
                success = true,
                status = study.Status.ToString(),
                isProcessing = study.Status == StudyStatus.Processing || study.Status == StudyStatus.Uploaded,
                isCompleted = study.Status == StudyStatus.Completed,
                isFailed = study.Status == StudyStatus.Failed,
                errorMessage = study.ErrorMessage,
                processingTime = study.ProcessingTimeSeconds,
                hasReport = study.Report != null
            });
        }

        [HttpPost]
        public async Task<IActionResult> DeleteStudy(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return Json(new { success = false, message = "Study not found" });
            }

            try
            {
                var study = await _context.Studies
                    .Include(s => s.Report)
                        .ThenInclude(r => r.Findings)
                    .Include(s => s.Report)
                        .ThenInclude(r => r.Recommendations)
                    .FirstOrDefaultAsync(s => s.Id == id);

                if (study == null)
                {
                    return Json(new { success = false, message = "Study not found" });
                }

                // حذف ملفات الدراسة
                var studyPath = Path.Combine(_environment.WebRootPath, "Studies", id);
                if (Directory.Exists(studyPath))
                {
                    Directory.Delete(studyPath, true);
                }

                // حذف الدراسة من قاعدة البيانات
                _context.Studies.Remove(study);
                await _context.SaveChangesAsync();

                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error deleting study {id}");
                return Json(new { success = false, message = "Error deleting study" });
            }
        }

        private async Task ProcessStudyInBackgroundAsync(string studyId, List<(string FileName, byte[] Content, string ContentType)> fileData, bool removePatientInfo, bool generateReport)
        {
            await Task.Run(async () =>
            {
                try
                {
                    // إنشاء scope منفصل للعمليات الطويلة
                    using var scope = _serviceScopeFactory.CreateScope();
                    var scopedContext = scope.ServiceProvider.GetRequiredService<DeepAngioDbContext>();
                    var scopedDicomService = scope.ServiceProvider.GetRequiredService<IDicomProcessingService>();
                    var scopedMediaService = scope.ServiceProvider.GetRequiredService<IMediaProcessingService>();
                    var scopedAiService = scope.ServiceProvider.GetRequiredService<IAIAnalysisService>();
                    var scopedReportService = scope.ServiceProvider.GetRequiredService<IReportGenerationService>();
                    var scopedLogger = scope.ServiceProvider.GetRequiredService<ILogger<StudyController>>();

                    await ProcessStudyAsync(studyId, fileData, removePatientInfo, generateReport,
                        scopedContext, scopedDicomService, scopedMediaService, scopedAiService, scopedReportService, scopedLogger);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"Error in background processing for study {studyId}");
                }
            });
        }

        private async Task ProcessStudyAsync(string studyId, List<(string FileName, byte[] Content, string ContentType)> fileData, bool removePatientInfo, bool generateReport,
            DeepAngioDbContext? context = null, IDicomProcessingService? dicomService = null,
            IMediaProcessingService? mediaService = null, IAIAnalysisService? aiService = null,
            IReportGenerationService? reportService = null, ILogger<StudyController>? logger = null)
        {
            var stopwatch = Stopwatch.StartNew();
            var dbContext = context ?? _context;
            var currentDicomService = dicomService ?? _dicomService;
            var currentMediaService = mediaService ?? _mediaService;
            var currentAiService = aiService ?? _aiService;
            var currentReportService = reportService ?? _reportService;
            var currentLogger = logger ?? _logger;

            try
            {
                var study = await dbContext.Studies.FirstOrDefaultAsync(s => s.Id == studyId);
                if (study == null) return;

                study.Status = StudyStatus.Processing;
                await dbContext.SaveChangesAsync();

                currentLogger.LogInformation($"Starting processing for study {studyId}");

                // 1. معالجة ملفات DICOM من البيانات المنسوخة
                var processedFiles = await ProcessFileDataAsync(studyId, fileData, removePatientInfo, currentDicomService);
                study.DicomFiles = processedFiles;

                if (!processedFiles.Any())
                {
                    throw new Exception("No DICOM files were processed successfully");
                }

                // 2. استخراج الصور من جميع أنواع الملفات
                var allImages = new List<SixLabors.ImageSharp.Image<SixLabors.ImageSharp.PixelFormats.Rgb24>>();

                // تصنيف الملفات المعالجة
                var dicomFiles = processedFiles.Where(f => currentMediaService.IsDicomFile(f)).ToList();
                var videoFiles = processedFiles.Where(f => currentMediaService.IsVideoFile(f)).ToList();
                var imageFiles = processedFiles.Where(f => currentMediaService.IsImageFile(f)).ToList();

                // استخراج الصور من ملفات DICOM
                foreach (var dicomFile in dicomFiles)
                {
                    try
                    {
                        var images = await currentDicomService.ExtractImagesFromDicomAsync(dicomFile);
                        allImages.AddRange(images);
                        currentLogger.LogInformation($"Extracted {images.Count} images from DICOM file: {Path.GetFileName(dicomFile)}");
                    }
                    catch (Exception ex)
                    {
                        currentLogger.LogWarning(ex, $"Failed to extract images from DICOM file: {dicomFile}");
                    }
                }

                // معالجة ملفات الفيديو
                foreach (var videoFile in videoFiles)
                {
                    try
                    {
                        var images = await currentMediaService.ProcessVideoAsync(videoFile, studyId);
                        allImages.AddRange(images);
                        currentLogger.LogInformation($"Extracted {images.Count} frames from video: {Path.GetFileName(videoFile)}");
                    }
                    catch (Exception ex)
                    {
                        currentLogger.LogWarning(ex, $"Failed to process video file: {videoFile}");
                    }
                }

                // معالجة ملفات الصور
                if (imageFiles.Count > 0)
                {
                    try
                    {
                        var images = await currentMediaService.ProcessImagesAsync(imageFiles, studyId);
                        allImages.AddRange(images);
                        currentLogger.LogInformation($"Processed {images.Count} image files");
                    }
                    catch (Exception ex)
                    {
                        currentLogger.LogWarning(ex, "Failed to process image files");
                    }
                }

                if (!allImages.Any())
                {
                    throw new Exception("No images were extracted from DICOM files");
                }

                // 3. تحليل الصور بالذكاء الاصطناعي
                var findings = await currentAiService.AnalyzeImagesAsync(allImages, studyId);

                // 4. تحليل التدفق
                var flowMetrics = await currentAiService.AnalyzeFlowAsync(allImages, findings);

                // 5. حساب الثقة
                var confidence = await currentAiService.CalculateConfidenceAsync(findings);

                // 6. إنشاء صور التراكب
                var segmentationImages = await currentAiService.GenerateSegmentationOverlayAsync(allImages, findings);

                // حفظ جميع الصور (الأصلية + التراكب)
                await SaveAllImagesAsync(studyId, allImages, segmentationImages);

                // 7. إنشاء التقرير
                var report = new Report
                {
                    StudyId = studyId,
                    Findings = findings,
                    FlowMetrics = flowMetrics,
                    AiConfidence = confidence,
                    RequiresManualReview = confidence < 0.7,
                    OverallSeverity = GetOverallSeverity(findings),
                    OverallAssessment = GenerateOverallAssessment(findings, flowMetrics),
                    Recommendations = RecommendationGenerator.GenerateRecommendations(findings)
                };

                // 8. توليد تقرير PDF
                if (generateReport)
                {
                    var pdfPath = await currentReportService.GenerateReportAsync(study, report);
                    report.PdfPath = pdfPath;
                }

                // 9. حفظ التقرير في قاعدة البيانات
                dbContext.Reports.Add(report);

                // 10. تحديث الدراسة
                study.Report = report;
                study.Status = StudyStatus.Completed;
                study.ProcessedAt = DateTime.Now;
                study.ProcessingTimeSeconds = stopwatch.Elapsed.TotalSeconds;

                await dbContext.SaveChangesAsync();

                currentLogger.LogInformation($"Study {studyId} processed successfully in {stopwatch.Elapsed.TotalSeconds:F1} seconds");
            }
            catch (Exception ex)
            {
                currentLogger.LogError(ex, $"Error processing study {studyId}");

                try
                {
                    var study = await dbContext.Studies.FirstOrDefaultAsync(s => s.Id == studyId);
                    if (study != null)
                    {
                        study.Status = StudyStatus.Failed;
                        study.ErrorMessage = ex.Message;
                        study.ProcessingTimeSeconds = stopwatch.Elapsed.TotalSeconds;
                        await dbContext.SaveChangesAsync();
                    }
                }
                catch (Exception saveEx)
                {
                    currentLogger.LogError(saveEx, $"Error saving failed status for study {studyId}");
                }
            }
            finally
            {
                stopwatch.Stop();
            }
        }

        private async Task<List<string>> ProcessFileDataAsync(string studyId, List<(string FileName, byte[] Content, string ContentType)> fileData, bool removePatientInfo, IDicomProcessingService dicomService)
        {
            var processedFiles = new List<string>();
            var studyPath = Path.Combine(_environment.WebRootPath, "Studies", studyId);
            var inputPath = Path.Combine(studyPath, "Input");
            var processedPath = Path.Combine(studyPath, "Processed");

            Directory.CreateDirectory(inputPath);
            Directory.CreateDirectory(processedPath);

            // تصنيف الملفات حسب النوع
            var dicomFiles = new List<string>();
            var videoFiles = new List<string>();
            var imageFiles = new List<string>();

            foreach (var (fileName, content, contentType) in fileData)
            {
                try
                {
                    // حفظ الملف مباشرة من البيانات المنسوخة
                    var inputFilePath = Path.Combine(inputPath, fileName);
                    await System.IO.File.WriteAllBytesAsync(inputFilePath, content);

                    // تصنيف الملف حسب النوع
                    if (_mediaService.IsDicomFile(fileName))
                    {
                        dicomFiles.Add(inputFilePath);
                    }
                    else if (_mediaService.IsVideoFile(fileName))
                    {
                        videoFiles.Add(inputFilePath);
                    }
                    else if (_mediaService.IsImageFile(fileName))
                    {
                        imageFiles.Add(inputFilePath);
                    }
                    else
                    {
                        _logger.LogWarning($"Unsupported file type: {fileName}");
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, $"Failed to save file {fileName}");
                }
            }

            // معالجة ملفات DICOM
            foreach (var dicomFile in dicomFiles)
            {
                try
                {
                    var processedFilePath = await ProcessSingleDicomFileDirectAsync(dicomFile, processedPath, removePatientInfo);
                    if (!string.IsNullOrEmpty(processedFilePath))
                    {
                        processedFiles.Add(processedFilePath);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, $"Failed to process DICOM file {dicomFile}");
                }
            }

            // نسخ ملفات الفيديو والصور إلى مجلد Processed (لا تحتاج معالجة خاصة)
            foreach (var videoFile in videoFiles)
            {
                try
                {
                    var fileName = Path.GetFileName(videoFile);
                    var processedFilePath = Path.Combine(processedPath, fileName);
                    System.IO.File.Copy(videoFile, processedFilePath, true);
                    processedFiles.Add(processedFilePath);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, $"Failed to copy video file {videoFile}");
                }
            }

            foreach (var imageFile in imageFiles)
            {
                try
                {
                    var fileName = Path.GetFileName(imageFile);
                    var processedFilePath = Path.Combine(processedPath, fileName);
                    System.IO.File.Copy(imageFile, processedFilePath, true);
                    processedFiles.Add(processedFilePath);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, $"Failed to copy image file {imageFile}");
                }
            }

            _logger.LogInformation($"Processed {dicomFiles.Count} DICOM, {videoFiles.Count} video, and {imageFiles.Count} image files");
            return processedFiles;
        }

        private async Task<string> ProcessSingleDicomFileDirectAsync(string inputFilePath, string outputPath, bool removePatientInfo)
        {
            try
            {
                // قراءة ملف DICOM
                var dicomFile = await DicomFile.OpenAsync(inputFilePath);

                if (removePatientInfo)
                {
                    // إزالة معلومات المريض
                    dicomFile.Dataset.Remove(DicomTag.PatientName);
                    dicomFile.Dataset.Remove(DicomTag.PatientID);
                    dicomFile.Dataset.Remove(DicomTag.PatientBirthDate);
                    dicomFile.Dataset.Remove(DicomTag.PatientSex);
                    dicomFile.Dataset.Remove(DicomTag.PatientAge);
                    dicomFile.Dataset.Remove(DicomTag.PatientWeight);
                    dicomFile.Dataset.Remove(DicomTag.PatientSize);
                    dicomFile.Dataset.Remove(DicomTag.PatientAddress);
                    dicomFile.Dataset.Remove(DicomTag.PatientTelephoneNumbers);
                    dicomFile.Dataset.Remove(DicomTag.PatientComments);
                }

                // حفظ الملف المعالج
                var fileName = Path.GetFileName(inputFilePath);
                var outputFilePath = Path.Combine(outputPath, fileName);
                await dicomFile.SaveAsync(outputFilePath);

                return outputFilePath;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error processing DICOM file: {inputFilePath}");
                return string.Empty;
            }
        }

        private async Task SaveAllImagesAsync(string studyId, List<SixLabors.ImageSharp.Image<SixLabors.ImageSharp.PixelFormats.Rgb24>> originalImages, List<SixLabors.ImageSharp.Image<SixLabors.ImageSharp.PixelFormats.Rgb24>> segmentationImages)
        {
            var studyPath = Path.Combine(_environment.WebRootPath, "Studies", studyId);
            var imagesPath = Path.Combine(studyPath, "Images");
            var segmentationPath = Path.Combine(studyPath, "Segmentation");

            Directory.CreateDirectory(imagesPath);
            Directory.CreateDirectory(segmentationPath);

            // حفظ الصور الأصلية
            for (int i = 0; i < originalImages.Count; i++)
            {
                try
                {
                    // PNG format
                    var pngFileName = $"original_{i:D3}.png";
                    var pngFilePath = Path.Combine(imagesPath, pngFileName);
                    using var pngStream = new FileStream(pngFilePath, FileMode.Create);
                    await originalImages[i].SaveAsync(pngStream, new PngEncoder());

                    // JPG format
                    var jpgFileName = $"original_{i:D3}.jpg";
                    var jpgFilePath = Path.Combine(imagesPath, jpgFileName);
                    using var jpgStream = new FileStream(jpgFilePath, FileMode.Create);
                    await originalImages[i].SaveAsync(jpgStream, new SixLabors.ImageSharp.Formats.Jpeg.JpegEncoder { Quality = 90 });
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, $"Failed to save original image {i}");
                }
            }

            // حفظ صور التراكب
            for (int i = 0; i < segmentationImages.Count; i++)
            {
                try
                {
                    // PNG format
                    var pngFileName = $"segmentation_{i:D3}.png";
                    var pngFilePath = Path.Combine(segmentationPath, pngFileName);
                    using var pngStream = new FileStream(pngFilePath, FileMode.Create);
                    await segmentationImages[i].SaveAsync(pngStream, new PngEncoder());

                    // JPG format
                    var jpgFileName = $"segmentation_{i:D3}.jpg";
                    var jpgFilePath = Path.Combine(segmentationPath, jpgFileName);
                    using var jpgStream = new FileStream(jpgFilePath, FileMode.Create);
                    await segmentationImages[i].SaveAsync(jpgStream, new SixLabors.ImageSharp.Formats.Jpeg.JpegEncoder { Quality = 90 });

                    // نسخ أيضاً في مجلد Images للتصدير السهل
                    var combinedPngPath = Path.Combine(imagesPath, $"analysis_{i:D3}.png");
                    var combinedJpgPath = Path.Combine(imagesPath, $"analysis_{i:D3}.jpg");
                    using var combinedPngStream = new FileStream(combinedPngPath, FileMode.Create);
                    using var combinedJpgStream = new FileStream(combinedJpgPath, FileMode.Create);
                    await segmentationImages[i].SaveAsync(combinedPngStream, new PngEncoder());
                    await segmentationImages[i].SaveAsync(combinedJpgStream, new SixLabors.ImageSharp.Formats.Jpeg.JpegEncoder { Quality = 90 });
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, $"Failed to save segmentation image {i}");
                }
            }

            _logger.LogInformation($"Saved {originalImages.Count} original images and {segmentationImages.Count} segmentation images for study {studyId}");
        }

        private SeverityLevel GetOverallSeverity(List<Finding> findings)
        {
            if (!findings.Any()) return SeverityLevel.Normal;
            
            var maxSeverity = findings.Max(f => f.Severity);
            return maxSeverity;
        }

        private string GenerateOverallAssessment(List<Finding> findings, FlowMetrics flowMetrics)
        {
            if (!findings.Any())
            {
                return "No significant coronary artery disease detected.";
            }

            var significantFindings = findings.Where(f => f.IsSignificant).ToList();
            var severeFindings = findings.Where(f => f.Severity >= SeverityLevel.Severe).ToList();

            if (severeFindings.Any())
            {
                var vesselNames = string.Join(", ", severeFindings.Select(f => f.VesselName));
                return $"Severe coronary artery disease involving {vesselNames}. Immediate intervention recommended.";
            }
            else if (significantFindings.Any())
            {
                var vesselNames = string.Join(", ", significantFindings.Select(f => f.VesselName));
                return $"Moderate coronary artery disease involving {vesselNames}. Further evaluation recommended.";
            }
            else
            {
                return "Mild coronary artery disease. Medical management and lifestyle modifications recommended.";
            }
        }

        [HttpGet]
        public async Task<IActionResult> ExportImages(string id, string format = "png")
        {
            try
            {
                var study = await _context.Studies.FirstOrDefaultAsync(s => s.Id == id);
                if (study == null)
                {
                    return NotFound("Study not found");
                }

                var studyPath = Path.Combine(_environment.WebRootPath, "Studies", id);
                var imagesPath = Path.Combine(studyPath, "Images");

                if (!Directory.Exists(imagesPath))
                {
                    return NotFound("No images found for this study");
                }

                var imageFiles = Directory.GetFiles(imagesPath, $"*.{format}");
                if (!imageFiles.Any())
                {
                    return NotFound($"No {format.ToUpper()} images found");
                }

                // إنشاء ملف ZIP يحتوي على جميع الصور
                var zipFileName = $"Study_{id}_Images.zip";
                var zipPath = Path.Combine(Path.GetTempPath(), zipFileName);

                using (var zip = new System.IO.Compression.ZipArchive(System.IO.File.Create(zipPath), System.IO.Compression.ZipArchiveMode.Create))
                {
                    foreach (var imageFile in imageFiles)
                    {
                        var fileName = Path.GetFileName(imageFile);
                        var entry = zip.CreateEntry(fileName);
                        using var entryStream = entry.Open();
                        using var fileStream = System.IO.File.OpenRead(imageFile);
                        await fileStream.CopyToAsync(entryStream);
                    }
                }

                var zipBytes = await System.IO.File.ReadAllBytesAsync(zipPath);
                System.IO.File.Delete(zipPath); // تنظيف الملف المؤقت

                return File(zipBytes, "application/zip", zipFileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error exporting images for study {id}");
                return StatusCode(500, "Error exporting images");
            }
        }

        [HttpGet]
        public async Task<IActionResult> ExportPackage(string id)
        {
            try
            {
                var study = await _context.Studies.Include(s => s.Report).FirstOrDefaultAsync(s => s.Id == id);
                if (study == null)
                {
                    return NotFound("Study not found");
                }

                var studyPath = Path.Combine(_environment.WebRootPath, "Studies", id);
                var packageFileName = $"DeepAngio_Study_{id}_Complete.zip";
                var packagePath = Path.Combine(Path.GetTempPath(), packageFileName);

                using (var zip = new System.IO.Compression.ZipArchive(System.IO.File.Create(packagePath), System.IO.Compression.ZipArchiveMode.Create))
                {
                    // إضافة الصور
                    var imagesPath = Path.Combine(studyPath, "Images");
                    if (Directory.Exists(imagesPath))
                    {
                        foreach (var imageFile in Directory.GetFiles(imagesPath))
                        {
                            var fileName = $"Images/{Path.GetFileName(imageFile)}";
                            var entry = zip.CreateEntry(fileName);
                            using var entryStream = entry.Open();
                            using var fileStream = System.IO.File.OpenRead(imageFile);
                            await fileStream.CopyToAsync(entryStream);
                        }
                    }

                    // إضافة ملفات DICOM المعالجة
                    var processedPath = Path.Combine(studyPath, "Processed");
                    if (Directory.Exists(processedPath))
                    {
                        foreach (var dicomFile in Directory.GetFiles(processedPath))
                        {
                            var fileName = $"DICOM/{Path.GetFileName(dicomFile)}";
                            var entry = zip.CreateEntry(fileName);
                            using var entryStream = entry.Open();
                            using var fileStream = System.IO.File.OpenRead(dicomFile);
                            await fileStream.CopyToAsync(entryStream);
                        }
                    }

                    // إضافة تقرير PDF
                    if (!string.IsNullOrEmpty(study.Report?.PdfPath) && System.IO.File.Exists(study.Report.PdfPath))
                    {
                        var entry = zip.CreateEntry("Report.pdf");
                        using var entryStream = entry.Open();
                        using var fileStream = System.IO.File.OpenRead(study.Report.PdfPath);
                        await fileStream.CopyToAsync(entryStream);
                    }

                    // إضافة ملف معلومات الدراسة
                    var infoEntry = zip.CreateEntry("StudyInfo.txt");
                    using var infoStream = infoEntry.Open();
                    using var writer = new StreamWriter(infoStream);
                    await writer.WriteLineAsync($"DeepAngio Study Export");
                    await writer.WriteLineAsync($"========================");
                    await writer.WriteLineAsync($"Study ID: {study.Id}");
                    await writer.WriteLineAsync($"Patient ID: {study.PatientId}");
                    await writer.WriteLineAsync($"Patient Name: {study.PatientName}");
                    await writer.WriteLineAsync($"Study Date: {study.StudyDate:yyyy-MM-dd}");
                    await writer.WriteLineAsync($"Created: {study.CreatedAt:yyyy-MM-dd HH:mm:ss}");
                    await writer.WriteLineAsync($"Status: {study.Status}");
                    if (study.Report != null)
                    {
                        await writer.WriteLineAsync($"AI Confidence: {study.Report.AiConfidence:P1}");
                        await writer.WriteLineAsync($"Overall Severity: {study.Report.OverallSeverity}");
                    }
                }

                var packageBytes = await System.IO.File.ReadAllBytesAsync(packagePath);
                System.IO.File.Delete(packagePath); // تنظيف الملف المؤقت

                return File(packageBytes, "application/zip", packageFileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error exporting package for study {id}");
                return StatusCode(500, "Error exporting package");
            }
        }

        private async Task CreateVideoFromImagesAsync(string studyId)
        {
            // هذه الطريقة تحتاج مكتبة FFmpeg لإنشاء فيديو من الصور
            // يمكن تطبيقها لاحقاً حسب الحاجة
            await Task.CompletedTask;
        }
    }
}
