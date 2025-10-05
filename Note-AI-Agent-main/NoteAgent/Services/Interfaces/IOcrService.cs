using NoteAgent.DTOs;

namespace NoteAgent.Services.Interfaces;

public interface IOcrService
{
    Task<ServiceResponseDto<string>> ExtractTextAsync(IFormFile imageFile, OcrMethod method = OcrMethod.Auto);
}

public enum OcrMethod
{
    Auto,           // Try multiple methods in order of preference
    GeminiVision,   // Google Gemini Vision (excellent accuracy, free tier)
    OllamaVision,   // LLaVA model (local)
    EasyOcr,        // Python EasyOCR service
    AppleVision     // Native macOS Vision framework
}
