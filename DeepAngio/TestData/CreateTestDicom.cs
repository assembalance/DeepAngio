using FellowOakDicom;
using FellowOakDicom.Imaging;
using FellowOakDicom.IO.Buffer;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;

namespace DeepAngio.TestData
{
    public static class CreateTestDicom
    {
        public static void CreateSampleDicomFile(string outputPath)
        {
            // إنشاء dataset DICOM جديد
            var dataset = new DicomDataset();

            // إضافة معلومات المريض
            dataset.AddOrUpdate(DicomTag.PatientName, "TEST^PATIENT");
            dataset.AddOrUpdate(DicomTag.PatientID, "TEST001");
            dataset.AddOrUpdate(DicomTag.PatientBirthDate, "19800101");
            dataset.AddOrUpdate(DicomTag.PatientSex, "M");

            // إضافة معلومات الدراسة
            dataset.AddOrUpdate(DicomTag.StudyInstanceUID, DicomUIDGenerator.GenerateDerivedFromUUID());
            dataset.AddOrUpdate(DicomTag.StudyDate, DateTime.Now.ToString("yyyyMMdd"));
            dataset.AddOrUpdate(DicomTag.StudyTime, DateTime.Now.ToString("HHmmss"));
            dataset.AddOrUpdate(DicomTag.StudyDescription, "Coronary Angiography Test");
            dataset.AddOrUpdate(DicomTag.StudyID, "1");

            // إضافة معلومات السلسلة
            dataset.AddOrUpdate(DicomTag.SeriesInstanceUID, DicomUIDGenerator.GenerateDerivedFromUUID());
            dataset.AddOrUpdate(DicomTag.SeriesNumber, "1");
            dataset.AddOrUpdate(DicomTag.SeriesDescription, "Coronary Angiogram");
            dataset.AddOrUpdate(DicomTag.Modality, "XA");

            // إضافة معلومات الصورة
            dataset.AddOrUpdate(DicomTag.SOPInstanceUID, DicomUIDGenerator.GenerateDerivedFromUUID());
            dataset.AddOrUpdate(DicomTag.SOPClassUID, DicomUID.XRayAngiographicImageStorage);
            dataset.AddOrUpdate(DicomTag.InstanceNumber, "1");

            // إضافة معلومات المؤسسة
            dataset.AddOrUpdate(DicomTag.InstitutionName, "DeepAngio Test Hospital");
            dataset.AddOrUpdate(DicomTag.Manufacturer, "DeepAngio");
            dataset.AddOrUpdate(DicomTag.ManufacturerModelName, "Test Generator");

            // إنشاء صورة تجريبية (512x512 pixels)
            const int width = 512;
            const int height = 512;
            var imageData = CreateTestAngiogramImage(width, height);

            // إضافة معلومات الصورة
            dataset.AddOrUpdate(DicomTag.Rows, (ushort)height);
            dataset.AddOrUpdate(DicomTag.Columns, (ushort)width);
            dataset.AddOrUpdate(DicomTag.BitsAllocated, (ushort)8);
            dataset.AddOrUpdate(DicomTag.BitsStored, (ushort)8);
            dataset.AddOrUpdate(DicomTag.HighBit, (ushort)7);
            dataset.AddOrUpdate(DicomTag.PixelRepresentation, (ushort)0);
            dataset.AddOrUpdate(DicomTag.SamplesPerPixel, (ushort)1);
            dataset.AddOrUpdate(DicomTag.PhotometricInterpretation, PhotometricInterpretation.Monochrome2.Value);
            dataset.AddOrUpdate(DicomTag.PixelSpacing, "0.1", "0.1");

            // إضافة بيانات البكسل
            var pixelData = DicomPixelData.Create(dataset, true);
            pixelData.AddFrame(new MemoryByteBuffer(imageData));

            // إنشاء ملف DICOM
            var dicomFile = new DicomFile(dataset);

            // حفظ الملف
            Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
            dicomFile.Save(outputPath);

            Console.WriteLine($"Test DICOM file created: {outputPath}");
        }

        private static byte[] CreateTestAngiogramImage(int width, int height)
        {
            var imageData = new byte[width * height];
            var random = new Random(42); // استخدام seed ثابت للحصول على نتائج متسقة

            // ملء الخلفية بلون رمادي داكن
            for (int i = 0; i < imageData.Length; i++)
            {
                imageData[i] = 30; // خلفية داكنة
            }

            // رسم أوعية دموية وهمية
            DrawVessel(imageData, width, height, 100, 100, 400, 200, 255, 8); // LAD
            DrawVessel(imageData, width, height, 200, 150, 350, 350, 255, 6); // RCA
            DrawVessel(imageData, width, height, 150, 200, 300, 400, 255, 5); // LCX

            // إضافة تضيق وهمي في LAD
            DrawStenosis(imageData, width, height, 250, 150, 4, 180);

            // إضافة ضوضاء طبيعية
            for (int i = 0; i < imageData.Length; i++)
            {
                var noise = random.Next(-10, 10);
                var newValue = imageData[i] + noise;
                imageData[i] = (byte)Math.Max(0, Math.Min(255, newValue));
            }

            return imageData;
        }

        private static void DrawVessel(byte[] imageData, int width, int height, 
            int x1, int y1, int x2, int y2, byte intensity, int thickness)
        {
            // رسم خط بسيط يمثل وعاء دموي
            var dx = Math.Abs(x2 - x1);
            var dy = Math.Abs(y2 - y1);
            var sx = x1 < x2 ? 1 : -1;
            var sy = y1 < y2 ? 1 : -1;
            var err = dx - dy;

            var x = x1;
            var y = y1;

            while (true)
            {
                // رسم نقطة سميكة
                for (int i = -thickness / 2; i <= thickness / 2; i++)
                {
                    for (int j = -thickness / 2; j <= thickness / 2; j++)
                    {
                        var px = x + i;
                        var py = y + j;
                        if (px >= 0 && px < width && py >= 0 && py < height)
                        {
                            var index = py * width + px;
                            var distance = Math.Sqrt(i * i + j * j);
                            if (distance <= thickness / 2.0)
                            {
                                var fade = 1.0 - (distance / (thickness / 2.0));
                                var currentValue = imageData[index];
                                var newValue = currentValue + (intensity - currentValue) * fade;
                                imageData[index] = (byte)Math.Min(255, newValue);
                            }
                        }
                    }
                }

                if (x == x2 && y == y2) break;

                var e2 = 2 * err;
                if (e2 > -dy)
                {
                    err -= dy;
                    x += sx;
                }
                if (e2 < dx)
                {
                    err += dx;
                    y += sy;
                }
            }
        }

        private static void DrawStenosis(byte[] imageData, int width, int height, 
            int centerX, int centerY, int radius, byte intensity)
        {
            // رسم منطقة تضيق (أقل كثافة)
            for (int y = centerY - radius; y <= centerY + radius; y++)
            {
                for (int x = centerX - radius; x <= centerX + radius; x++)
                {
                    if (x >= 0 && x < width && y >= 0 && y < height)
                    {
                        var distance = Math.Sqrt((x - centerX) * (x - centerX) + (y - centerY) * (y - centerY));
                        if (distance <= radius)
                        {
                            var index = y * width + x;
                            var fade = 1.0 - (distance / radius);
                            var currentValue = imageData[index];
                            var newValue = currentValue * (1.0 - fade * 0.7); // تقليل الكثافة
                            imageData[index] = (byte)Math.Max(0, newValue);
                        }
                    }
                }
            }
        }

        public static void CreateMultipleTestFiles(string outputDirectory, int count = 3)
        {
            Directory.CreateDirectory(outputDirectory);

            for (int i = 1; i <= count; i++)
            {
                var fileName = $"test_angiogram_{i:D2}.dcm";
                var filePath = Path.Combine(outputDirectory, fileName);
                CreateSampleDicomFile(filePath);
            }

            Console.WriteLine($"Created {count} test DICOM files in: {outputDirectory}");
        }
    }
}
