using NoteAgent.DTOs;
using NoteAgent.Services.Interfaces;
using System.Text.Json;
using System.Text;

namespace NoteAgent.Services;

public class OcrService : IOcrService
{
    private readonly OllamaClient _ollamaClient;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<OcrService> _logger;
    private readonly IConfiguration _configuration;

    public OcrService(
        OllamaClient ollamaClient, 
        IHttpClientFactory httpClientFactory, 
        ILogger<OcrService> logger,
        IConfiguration configuration)
    {
        _ollamaClient = ollamaClient;
        _httpClientFactory = httpClientFactory;
        _logger = logger;
        _configuration = configuration;
    }

    public async Task<ServiceResponseDto<string>> ExtractTextAsync(IFormFile imageFile, OcrMethod method = OcrMethod.GeminiVision)
    {
        if (imageFile.Length == 0)
            return new ServiceResponseDto<string> { Success = false, Message = "Empty image file provided" };

        // Convert image to base64 for processing
        using var memoryStream = new MemoryStream();
        await imageFile.CopyToAsync(memoryStream);
        var imageBytes = memoryStream.ToArray();
        var base64Image = Convert.ToBase64String(imageBytes);

        switch (method)
        {
            case OcrMethod.Auto:
                return await TryMultipleMethods(base64Image, imageBytes);
            case OcrMethod.GeminiVision:
                return await ExtractWithGemini(base64Image);
            case OcrMethod.EasyOcr:
                return await ExtractWithEasyOCR(imageBytes);
            case OcrMethod.OllamaVision:
                return await ExtractWithOllama(base64Image);
            default:
                return await ExtractWithOllama(base64Image);
        }
    }

    private async Task<ServiceResponseDto<string>> TryMultipleMethods(string base64Image, byte[] imageBytes)
    {
        var methods = new[]
        {
            (OcrMethod.GeminiVision, "Google Gemini Vision"),
            (OcrMethod.EasyOcr, "EasyOCR"),
            (OcrMethod.OllamaVision, "Ollama Vision")
        };

        foreach (var (method, name) in methods)
        {
            try
            {
                _logger.LogInformation("Attempting text extraction with {Method}", name);
                
                var result = method switch
                {
                    OcrMethod.GeminiVision => await ExtractWithGemini(base64Image),
                    OcrMethod.EasyOcr => await ExtractWithEasyOCR(imageBytes),
                    OcrMethod.OllamaVision => await ExtractWithOllama(base64Image),
                    _ => null
                };

                if (result?.Success == true && !string.IsNullOrWhiteSpace(result.Data))
                {
                    _logger.LogInformation("Successfully extracted text with {Method}: {Length} characters", name, result.Data.Length);
                    result.Message = $"Text extracted successfully using {name}";
                    return result;
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to extract text with {Method}: {Error}", name, ex.Message);
            }
        }

        return new ServiceResponseDto<string> 
        { 
            Success = false, 
            Message = "All OCR methods failed to extract text from the image" 
        };
    }

    private async Task<ServiceResponseDto<string>> ExtractWithGemini(string base64Image)
    {
        try
        {
            var geminiApiKey = _configuration["Gemini:ApiKey"];
            if (string.IsNullOrEmpty(geminiApiKey))
            {
                return new ServiceResponseDto<string> 
                { 
                    Success = false, 
                    Message = "Gemini API key not configured" 
                };
            }

            var httpClient = _httpClientFactory.CreateClient();
            // Switching to gemini-pro-vision, a stable model for vision tasks.
            var url = $"https://generativelanguage.googleapis.com/v1beta/models/gemini-pro-vision:generateContent?key={geminiApiKey}";

            var requestBody = new
            {
                contents = new[]
                {
                    new
                    {
                        parts = new object[]
                        {
                            new
                            {
                                text = @"You are an expert OCR system. Extract ALL text visible in this image with perfect accuracy.

INSTRUCTIONS:
1. Extract every piece of text you can see, including:
   - Headings, titles, and subtitles
   - Body text and paragraphs
   - Captions, labels, and annotations
   - Numbers, dates, and formulas
   - Small text and footnotes
   - Text in tables, lists, or columns

2. Preserve the original structure and formatting
3. If text is in multiple columns, read left to right, top to bottom
4. Only return the extracted text - no explanations or comments
5. If no text is visible, return 'NO_TEXT_FOUND'

Extract all text now:"
                            },
                            new
                            {
                                inline_data = new
                                {
                                    mime_type = "image/jpeg",
                                    data = base64Image
                                }
                            }
                        }
                    }
                }
            };

            var jsonContent = new StringContent(
                JsonSerializer.Serialize(requestBody),
                Encoding.UTF8,
                "application/json"
            );

            var response = await httpClient.PostAsync(url, jsonContent);
            
            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                _logger.LogError("Gemini API error: {StatusCode} - {Error}", response.StatusCode, errorContent);
                return new ServiceResponseDto<string> 
                { 
                    Success = false, 
                    Message = $"Gemini API returned {response.StatusCode}" 
                };
            }

            var responseBody = await response.Content.ReadAsStringAsync();
            var geminiResponse = JsonSerializer.Deserialize<GeminiResponse>(responseBody);

            var extractedText = geminiResponse?.Candidates?.FirstOrDefault()?.Content?.Parts?.FirstOrDefault()?.Text?.Trim() ?? "";

            if (extractedText.Contains("NO_TEXT_FOUND") || string.IsNullOrWhiteSpace(extractedText))
            {
                return new ServiceResponseDto<string> 
                { 
                    Success = false, 
                    Message = "No text found in image using Gemini Vision" 
                };
            }

            return new ServiceResponseDto<string>
            {
                Success = true,
                Message = "Text extracted successfully using Google Gemini Vision",
                Data = extractedText
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Gemini Vision text extraction failed");
            return new ServiceResponseDto<string> 
            { 
                Success = false, 
                Message = $"Gemini Vision extraction failed: {ex.Message}" 
            };
        }
    }

    private async Task<ServiceResponseDto<string>> ExtractWithEasyOCR(byte[] imageBytes)
    {
        try
        {
            var easyOcrUrl = _configuration["EasyOCR:ServiceUrl"] ?? "http://localhost:8000";
            var httpClient = _httpClientFactory.CreateClient();
            
            using var content = new MultipartFormDataContent();
            content.Add(new ByteArrayContent(imageBytes), "file", "image.jpg");

            var response = await httpClient.PostAsync($"{easyOcrUrl}/extract-text", content);
            
            if (!response.IsSuccessStatusCode)
            {
                return new ServiceResponseDto<string> 
                { 
                    Success = false, 
                    Message = $"EasyOCR service returned {response.StatusCode}" 
                };
            }

            var responseBody = await response.Content.ReadAsStringAsync();
            var ocrResult = JsonSerializer.Deserialize<EasyOcrResponse>(responseBody);

            if (string.IsNullOrWhiteSpace(ocrResult?.Text))
            {
                return new ServiceResponseDto<string> 
                { 
                    Success = false, 
                    Message = "No text found in image using EasyOCR" 
                };
            }

            return new ServiceResponseDto<string>
            {
                Success = true,
                Message = "Text extracted successfully using EasyOCR",
                Data = ocrResult.Text
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "EasyOCR text extraction failed");
            return new ServiceResponseDto<string> 
            { 
                Success = false, 
                Message = $"EasyOCR extraction failed: {ex.Message}" 
            };
        }
    }

    private async Task<ServiceResponseDto<string>> ExtractWithOllama(string base64Image)
    {
        try
        {
            var extractedText = await _ollamaClient.GenerateImageAnalysisForOCR(base64Image);
            
            if (string.IsNullOrWhiteSpace(extractedText))
            {
                return new ServiceResponseDto<string> 
                { 
                    Success = false, 
                    Message = "No text found in image using Ollama Vision" 
                };
            }

            return new ServiceResponseDto<string>
            {
                Success = true,
                Message = "Text extracted successfully using Ollama Vision",
                Data = extractedText
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ollama Vision text extraction failed");
            return new ServiceResponseDto<string> 
            { 
                Success = false, 
                Message = $"Ollama Vision extraction failed: {ex.Message}" 
            };
        }
    }
}

public class EasyOcrResponse
{
    public string? Text { get; set; }
    public double Confidence { get; set; }
}

public class GeminiResponse
{
    public GeminiCandidate[]? Candidates { get; set; }
}

public class GeminiCandidate
{
    public GeminiContent? Content { get; set; }
}

public class GeminiContent
{
    public GeminiPart[]? Parts { get; set; }
}

public class GeminiPart
{
    public string? Text { get; set; }
}
