using NoteAgent.DTOs;
using NoteAgent.Services.Interfaces;

namespace NoteAgent.Services;

public class ImageAnalysisAgent : IImageAnalysisAgent
{
    private readonly OllamaClient _ollamaClient;
    private readonly IOcrService _ocrService;
    private readonly ILogger<ImageAnalysisAgent> _logger;

    public ImageAnalysisAgent(
        OllamaClient ollamaClient, 
        IOcrService ocrService,
        ILogger<ImageAnalysisAgent> logger)
    {
        _ollamaClient = ollamaClient;
        _ocrService = ocrService;
        _logger = logger;
    }

    public async Task<ServiceResponseDto<string>> ExtractAndAnalyzeImage(IFormFile imageFile)
    {
        try
        {
            if (imageFile.Length == 0)
                return new ServiceResponseDto<string> { Success = false, Message = "Empty image file provided" };

            // Validate file type
            var allowedTypes = new[] { "image/jpeg", "image/png", "image/gif" };
            if (!allowedTypes.Contains(imageFile.ContentType))
            {
                return new ServiceResponseDto<string> 
                { 
                    Success = false, 
                    Message = "Invalid file type. Only JPG, PNG and GIF files are allowed." 
                };
            }

            // Extract text using the best available OCR method
            var ocrResult = await _ocrService.ExtractTextAsync(imageFile, OcrMethod.GeminiVision);
            
            if (!ocrResult.Success || string.IsNullOrWhiteSpace(ocrResult.Data))
            {
                return new ServiceResponseDto<string> 
                { 
                    Success = false, 
                    Message = ocrResult.Message ?? "Failed to extract text from image" 
                };
            }

            _logger.LogInformation("Successfully extracted {TextLength} characters from image", ocrResult.Data.Length);

            // Now summarize the extracted text using Ollama LLM
            string summary = await _ollamaClient.GenerateTextSummary(ocrResult.Data);
            
            return new ServiceResponseDto<string>
            {
                Success = true,
                Message = $"Image analysis completed successfully. {ocrResult.Message}",
                Data = summary
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing image analysis request");
            return new ServiceResponseDto<string>
            {
                Success = false,
                Message = "An error occurred while processing the image"
            };
        }
    }
}
