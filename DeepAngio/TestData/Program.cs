using DeepAngio.TestData;

namespace TestDataGenerator
{
    class Program
    {
        static void Main(string[] args)
        {
            Console.WriteLine("DeepAngio Test DICOM Generator");
            Console.WriteLine("==============================");

            var outputDir = Path.Combine(Directory.GetCurrentDirectory(), "SampleDicomFiles");
            
            try
            {
                // إنشاء 3 ملفات DICOM تجريبية
                CreateTestDicom.CreateMultipleTestFiles(outputDir, 3);
                
                Console.WriteLine("\n✅ Test DICOM files created successfully!");
                Console.WriteLine($"📁 Location: {outputDir}");
                Console.WriteLine("\nFiles created:");
                
                var files = Directory.GetFiles(outputDir, "*.dcm");
                foreach (var file in files)
                {
                    var fileInfo = new FileInfo(file);
                    Console.WriteLine($"  - {Path.GetFileName(file)} ({fileInfo.Length / 1024.0:F1} KB)");
                }
                
                Console.WriteLine("\n📋 Instructions:");
                Console.WriteLine("1. Copy these files to test your DeepAngio application");
                Console.WriteLine("2. Upload them through the web interface");
                Console.WriteLine("3. The files contain simulated coronary vessels with stenosis");
                
                Console.WriteLine("\nPress any key to exit...");
                Console.ReadKey();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Error creating test files: {ex.Message}");
                Console.WriteLine("\nPress any key to exit...");
                Console.ReadKey();
            }
        }
    }
}
