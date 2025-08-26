# 🧪 DeepAngio Testing Guide

## 📋 Overview
This guide will help you test the DeepAngio system with sample DICOM files and verify all functionality works correctly.

## 🚀 Quick Start Testing

### 1. **Generate Test DICOM Files**
```bash
# Navigate to the project directory
cd DeepAngio

# Generate test DICOM files
dotnet run --project TestData/TestDataGenerator.csproj
```

This will create 3 test DICOM files in `SampleDicomFiles/`:
- `test_angiogram_01.dcm` (256.9 KB)
- `test_angiogram_02.dcm` (256.9 KB) 
- `test_angiogram_03.dcm` (256.9 KB)

### 2. **Start the Application**
```bash
# Build and run the main application
dotnet run
```

The application will be available at: `https://localhost:5001`

### 3. **Test the Complete Workflow**

#### Step 1: Upload Study
1. Open `https://localhost:5001` in your browser
2. Click **"Upload Study"** button
3. Fill in the form:
   - **Patient ID**: `TEST001`
   - **Patient Name**: `Test Patient`
   - **Study Description**: `Test Coronary Angiography`
   - **Study Date**: Today's date
4. Select the generated DICOM files from `SampleDicomFiles/`
5. Ensure both checkboxes are checked:
   - ✅ Remove patient identifying information
   - ✅ Generate PDF report
6. Click **"Upload & Analyze"**

#### Step 2: Monitor Processing
- You'll be redirected to the results page
- The page will show "Processing Study..." with a progress indicator
- The page auto-refreshes every 5 seconds
- Processing typically takes 15-30 seconds

#### Step 3: Review Results
Once processing is complete, you'll see:

**Executive Summary:**
- Overall assessment of the coronary arteries
- Severity level (Normal/Mild/Moderate/Severe/Critical)
- AI confidence percentage
- Manual review flag if confidence is low

**Detailed Findings Table:**
| Vessel | Location | Stenosis % | Severity |
|--------|----------|------------|----------|
| LAD    | Proximal | 78.5%      | Severe   |
| RCA    | Mid      | 45.2%      | Moderate |
| LCX    | Distal   | 25.1%      | Mild     |

**Flow Analysis:**
- Time-to-peak measurements
- Flow patterns (Normal/Delayed/Reduced)
- Collateral flow detection

**Clinical Recommendations:**
- Evidence-based treatment suggestions
- Urgency levels (Emergency/Urgent/Semi-Urgent/Routine)
- Medication recommendations
- Intervention suggestions (PCI, CABG, etc.)

#### Step 4: Download Report
- Click **"Download Report"** button
- A professional PDF report will be generated and downloaded
- The report includes all findings, images, and recommendations

#### Step 5: Test Additional Features
1. **View All Studies**: Click "All Studies" to see the study list
2. **Study Management**: Test delete functionality
3. **Multiple Studies**: Upload additional test files

## 🔍 What to Expect from Test Files

### Test DICOM Content
The generated test files contain:
- **Simulated coronary vessels**: LAD, RCA, LCX
- **Artificial stenosis**: Programmed narrowing in LAD (~78%)
- **Realistic noise**: Medical imaging artifacts
- **Proper DICOM headers**: Standard medical metadata
- **512x512 resolution**: Typical angiography dimensions

### Expected AI Analysis Results
Since we're using mock AI analysis, you'll see:
- **Random but realistic stenosis percentages**
- **Appropriate severity classifications**
- **Flow metrics with delayed patterns for severe stenosis**
- **Clinical recommendations based on stenosis severity**

## 🗄️ Database Testing

### Verify Database Creation
The application automatically creates a SQL Server LocalDB database:
- **Database Name**: `DeepAngioDb`
- **Connection**: `(localdb)\mssqllocaldb`
- **Tables**: Studies, Reports, Findings, ClinicalRecommendations

### Check Data Persistence
1. Upload and process a study
2. Close the application
3. Restart the application
4. Navigate to "All Studies" - your data should still be there

## 🧪 Test Scenarios

### Scenario 1: Normal Workflow
- ✅ Upload valid DICOM files
- ✅ Process successfully
- ✅ Generate report
- ✅ Download PDF

### Scenario 2: Error Handling
- ❌ Upload non-DICOM files (should show error)
- ❌ Upload corrupted files (should handle gracefully)
- ❌ Network interruption during processing

### Scenario 3: Multiple Studies
- 📊 Upload multiple studies
- 📊 View study list
- 📊 Compare results
- 📊 Delete old studies

### Scenario 4: Edge Cases
- 🔍 Very large DICOM files (>50MB)
- 🔍 Studies with no significant findings
- 🔍 Studies with multiple severe stenoses

## 📊 Performance Benchmarks

### Expected Processing Times
- **DICOM Upload**: < 1 second per file
- **Image Preprocessing**: 2-5 seconds
- **AI Analysis (Mock)**: 2-3 seconds
- **Report Generation**: 1-2 seconds
- **Total Time**: 5-15 seconds per study

### System Resources
- **Memory Usage**: ~200-500 MB
- **CPU Usage**: Moderate during processing
- **Disk Space**: ~1-5 MB per study
- **Database Size**: ~1-10 MB for 100 studies

## 🐛 Troubleshooting

### Common Issues

#### 1. **Database Connection Error**
```
Error: Cannot connect to database
```
**Solution**: Ensure SQL Server LocalDB is installed
```bash
# Install LocalDB (if needed)
SqlLocalDB create MSSQLLocalDB
SqlLocalDB start MSSQLLocalDB
```

#### 2. **DICOM Processing Error**
```
Error: No DICOM files were processed successfully
```
**Solution**: 
- Verify files are valid DICOM format
- Check file permissions
- Ensure files aren't corrupted

#### 3. **PDF Generation Error**
```
Error: Could not generate PDF report
```
**Solution**:
- Check disk space
- Verify write permissions to wwwroot/Studies
- Restart application

#### 4. **Port Already in Use**
```
Error: Address already in use
```
**Solution**:
```bash
# Kill existing process
taskkill /F /IM DeepAngio.exe
# Or use different port
dotnet run --urls="https://localhost:5002"
```

### Debug Mode
Enable detailed logging in `appsettings.json`:
```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Debug",
      "DeepAngio.Services": "Trace"
    }
  }
}
```

## ✅ Test Checklist

### Basic Functionality
- [ ] Application starts without errors
- [ ] Database is created automatically
- [ ] Home page loads correctly
- [ ] Upload page accepts DICOM files
- [ ] Processing completes successfully
- [ ] Results page displays findings
- [ ] PDF report generates and downloads
- [ ] Study list shows all studies
- [ ] Delete functionality works

### Advanced Features
- [ ] Multiple file upload works
- [ ] Patient data de-identification works
- [ ] Error handling is graceful
- [ ] Performance is acceptable
- [ ] Database persistence works
- [ ] Concurrent processing handles multiple studies

### User Experience
- [ ] Interface is responsive
- [ ] Navigation is intuitive
- [ ] Loading indicators work
- [ ] Error messages are clear
- [ ] Reports are professional-looking

## 📈 Success Criteria

### ✅ Test Passes If:
1. **All DICOM files process without errors**
2. **Reports generate with realistic medical findings**
3. **PDF downloads contain complete information**
4. **Database stores and retrieves data correctly**
5. **Application handles errors gracefully**
6. **Performance meets expected benchmarks**

### ❌ Test Fails If:
1. **Application crashes during processing**
2. **Database connection fails**
3. **Reports are empty or malformed**
4. **Memory leaks or performance issues**
5. **Data loss or corruption**

## 🎯 Next Steps

After successful testing:
1. **Deploy to production environment**
2. **Integrate real AI models**
3. **Add user authentication**
4. **Implement PACS integration**
5. **Add advanced reporting features**

---

**Happy Testing! 🧪✨**

For issues or questions, check the main README.md or create an issue in the project repository.
