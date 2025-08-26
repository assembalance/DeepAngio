# AI Model Setup for DeepAngio

## Overview
DeepAngio uses ONNX Runtime to run AI models for coronary vessel segmentation and analysis. This document provides instructions for setting up and training your own AI model.

## Current Status
The system is currently configured to work with mock analysis when no AI model is present. To enable real AI analysis, you need to:

1. Train or obtain a vessel segmentation model
2. Convert it to ONNX format
3. Place it in the correct location

## Model Requirements

### Input Format
- **Input Shape**: `[1, 3, 512, 512]` (Batch, Channels, Height, Width)
- **Data Type**: Float32
- **Normalization**: Values should be normalized to [0, 1] range
- **Color Space**: RGB

### Output Format
- **Segmentation Mask**: `[1, 1, 512, 512]` - Binary mask for vessel pixels
- **Optional**: Additional outputs for vessel classification, stenosis detection, etc.

## Training Data Sources

### Public Datasets
1. **DRIVE Dataset**: Retinal vessel segmentation (can be adapted)
   - URL: https://drive.grand-challenge.org/
   - Good for learning vessel segmentation basics

2. **STARE Dataset**: Another retinal vessel dataset
   - URL: http://cecas.clemson.edu/~ahoover/stare/

3. **Kaggle Competitions**: Search for "vessel segmentation" or "angiography"
   - Often have coronary angiography datasets

### Synthetic Data Generation
Consider generating synthetic angiography data using:
- Vessel tree generation algorithms
- Physics-based contrast flow simulation
- Data augmentation techniques

## Model Architecture Recommendations

### U-Net Based Models
```python
# Example PyTorch U-Net for vessel segmentation
import torch
import torch.nn as nn

class UNet(nn.Module):
    def __init__(self, in_channels=3, out_channels=1):
        super(UNet, self).__init__()
        # Encoder
        self.enc1 = self.conv_block(in_channels, 64)
        self.enc2 = self.conv_block(64, 128)
        self.enc3 = self.conv_block(128, 256)
        self.enc4 = self.conv_block(256, 512)
        
        # Decoder
        self.dec4 = self.conv_block(512 + 256, 256)
        self.dec3 = self.conv_block(256 + 128, 128)
        self.dec2 = self.conv_block(128 + 64, 64)
        self.dec1 = nn.Conv2d(64, out_channels, 1)
        
    def conv_block(self, in_ch, out_ch):
        return nn.Sequential(
            nn.Conv2d(in_ch, out_ch, 3, padding=1),
            nn.BatchNorm2d(out_ch),
            nn.ReLU(inplace=True),
            nn.Conv2d(out_ch, out_ch, 3, padding=1),
            nn.BatchNorm2d(out_ch),
            nn.ReLU(inplace=True)
        )
```

### Alternative Architectures
- **DeepLab v3+**: Good for medical image segmentation
- **Attention U-Net**: Better for fine-grained vessel detection
- **nnU-Net**: State-of-the-art medical image segmentation

## Training Process

### 1. Data Preparation
```python
# Example data preprocessing
import cv2
import numpy as np

def preprocess_dicom_frame(frame):
    # Resize to 512x512
    frame = cv2.resize(frame, (512, 512))
    
    # Apply CLAHE for contrast enhancement
    clahe = cv2.createCLAHE(clipLimit=2.0, tileGridSize=(8,8))
    frame = clahe.apply(frame)
    
    # Normalize to [0, 1]
    frame = frame.astype(np.float32) / 255.0
    
    # Convert to RGB (if grayscale, repeat channels)
    if len(frame.shape) == 2:
        frame = np.stack([frame, frame, frame], axis=-1)
    
    return frame
```

### 2. Training Script Example
```python
import torch
import torch.nn as nn
import torch.optim as optim
from torch.utils.data import DataLoader

# Training loop
def train_model(model, train_loader, val_loader, epochs=100):
    criterion = nn.BCEWithLogitsLoss()
    optimizer = optim.Adam(model.parameters(), lr=1e-4)
    
    for epoch in range(epochs):
        model.train()
        train_loss = 0
        
        for batch_idx, (data, target) in enumerate(train_loader):
            optimizer.zero_grad()
            output = model(data)
            loss = criterion(output, target)
            loss.backward()
            optimizer.step()
            train_loss += loss.item()
        
        # Validation
        model.eval()
        val_loss = 0
        with torch.no_grad():
            for data, target in val_loader:
                output = model(data)
                val_loss += criterion(output, target).item()
        
        print(f'Epoch {epoch}: Train Loss: {train_loss/len(train_loader):.4f}, '
              f'Val Loss: {val_loss/len(val_loader):.4f}')
```

### 3. Convert to ONNX
```python
import torch
import torch.onnx

# Convert trained PyTorch model to ONNX
def convert_to_onnx(model, model_path, onnx_path):
    model.eval()
    dummy_input = torch.randn(1, 3, 512, 512)
    
    torch.onnx.export(
        model,
        dummy_input,
        onnx_path,
        export_params=True,
        opset_version=11,
        do_constant_folding=True,
        input_names=['input'],
        output_names=['output'],
        dynamic_axes={
            'input': {0: 'batch_size'},
            'output': {0: 'batch_size'}
        }
    )
    print(f"Model converted to ONNX: {onnx_path}")
```

## Model Deployment

### 1. Place Model File
Copy your trained ONNX model to:
```
wwwroot/models/vessel_segmentation.onnx
```

### 2. Verify Model
The system will automatically detect and load the model. Check the logs for:
```
AI model loaded successfully
```

### 3. Test with Sample Data
Upload a DICOM study to test the model integration.

## Performance Optimization

### Model Optimization
- Use ONNX optimization tools
- Quantization for faster inference
- TensorRT for NVIDIA GPUs

### System Optimization
- Enable GPU acceleration if available
- Batch processing for multiple frames
- Caching for repeated analyses

## Troubleshooting

### Common Issues
1. **Model not loading**: Check file path and ONNX format
2. **Input shape mismatch**: Verify input dimensions match model expectations
3. **Memory issues**: Reduce batch size or image resolution
4. **Slow inference**: Consider model optimization or GPU acceleration

### Debug Mode
Enable detailed logging in `appsettings.json`:
```json
{
  "Logging": {
    "LogLevel": {
      "DeepAngio.Services.AIAnalysisService": "Debug"
    }
  }
}
```

## Future Enhancements

### Advanced Features
- Multi-class vessel segmentation (LAD, RCA, LCX)
- Stenosis severity prediction
- Flow dynamics analysis
- 3D vessel reconstruction

### Model Improvements
- Ensemble methods for better accuracy
- Uncertainty quantification
- Active learning for continuous improvement
- Domain adaptation for different imaging protocols

## Resources

### Papers
- "U-Net: Convolutional Networks for Biomedical Image Segmentation"
- "Attention U-Net: Learning Where to Look for the Pancreas"
- "nnU-Net: a self-configuring method for deep learning-based biomedical image segmentation"

### Tools
- **PyTorch**: Deep learning framework
- **ONNX**: Model format for interoperability
- **OpenCV**: Image processing
- **SimpleITK**: Medical image processing

### Datasets
- Grand Challenge: https://grand-challenge.org/
- Kaggle: https://www.kaggle.com/
- Papers with Code: https://paperswithcode.com/

## Support
For questions about model integration or training, please refer to the documentation or create an issue in the project repository.
