using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace NoteAgent.Services;

public class OllamaClient
{
    private readonly HttpClient _httpClient;
    private readonly string _baseUrl;
    private readonly ILogger<OllamaClient> _logger;

    public OllamaClient(IHttpClientFactory httpClientFactory, ILogger<OllamaClient> logger)
    {
        _httpClient = httpClientFactory.CreateClient();
        _baseUrl = "http://localhost:11434/api";
        _logger = logger;
        _httpClient.Timeout = TimeSpan.FromMinutes(5);
    }

    public async Task<string> GenerateImageAnalysis(string base64Image, string modelName = "llava:latest")
    {
        try
        {
            var request = new
            {
                model = modelName,
                /*prompt = @"Your task is to perform Optical Character Recognition (OCR) on this image.

Instructions:
1. Extract ALL text visible in the image, including headers, paragraphs, and any small text
2. Format your response exactly as follows:

EXTRACTED TEXT:
[Place all extracted text here, preserving original formatting]

SUMMARY:
[Provide a brief summary of the extracted content]

Important: Focus solely on extracting and presenting the text content. Do not include any explanations or apologies in your response.",*/
                prompt = "what's in this picture?",
                images = new[] { base64Image },
                stream = false,
                options = new
                {
                    temperature = 0.1, // Lower temperature for more accurate text extraction
                    num_predict = 2048 // Increase token limit for longer texts
                }
            };

            var content = new StringContent(
                JsonSerializer.Serialize(request),
                Encoding.UTF8,
                "application/json"
            );

            var response = await _httpClient.PostAsync($"{_baseUrl}/generate", content);
            response.EnsureSuccessStatusCode();

            var responseBody = await response.Content.ReadAsStringAsync();
            var result = JsonSerializer.Deserialize<OllamaResponse>(responseBody);

            if (!string.IsNullOrEmpty(result?.Error))
            {
                _logger.LogError("Ollama API error: {Error}", result.Error);
                throw new Exception($"Ollama API error: {result.Error}");
            }

            return result?.Response ?? "No text could be extracted from the image";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calling Ollama API with model {ModelName}", modelName);
            throw;
        }
    }

    public async Task<string> GenerateTextSummary(string text, string modelName = "llama3.2")
    {
        try
        {
            var request = new
            {
                model = modelName,
                prompt = $@"Please analyze and summarize the following extracted text content. Provide a comprehensive summary that captures the key points, main ideas, and important details:

Text to summarize:
{text}

Please provide a well-structured summary that includes:
1. Main topic/subject
2. Key points and concepts
3. Important details
4. Any actionable information

Summary:",
                stream = false,
                options = new
                {
                    temperature = 0.3,
                    num_predict = 1024
                }
            };

            var content = new StringContent(
                JsonSerializer.Serialize(request),
                Encoding.UTF8,
                "application/json"
            );

            var response = await _httpClient.PostAsync($"{_baseUrl}/generate", content);
            response.EnsureSuccessStatusCode();

            var responseBody = await response.Content.ReadAsStringAsync();
            var result = JsonSerializer.Deserialize<OllamaResponse>(responseBody);

            if (!string.IsNullOrEmpty(result?.Error))
            {
                _logger.LogError("Ollama API error: {Error}", result.Error);
                throw new Exception($"Ollama API error: {result.Error}");
            }

            return result?.Response ?? "No summary could be generated";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calling Ollama API for text summarization with model {ModelName}", modelName);
            throw;
        }
    }

    public async Task<string> GenerateImageAnalysisForOCR(string base64Image, string modelName = "llava:latest")
    {
        try
        {
            var request = new
            {
                model = modelName,
                prompt = @"You are an OCR (Optical Character Recognition) expert. Your task is to extract ALL text visible in this image with high accuracy.

Instructions:
1. Extract every piece of text you can see in the image, including:
   - Headings and titles
   - Paragraphs and body text
   - Captions and labels
   - Numbers and equations
   - Any small text or footnotes

2. Maintain the original formatting and structure as much as possible
3. If there are multiple columns, read from left to right, top to bottom
4. Do not add explanations or commentary - only provide the extracted text
5. If no text is visible, respond with 'NO_TEXT_FOUND'

Extract all text now:",
                images = new[] { base64Image },
                stream = false,
                options = new
                {
                    temperature = 0.1, // Very low temperature for accurate text extraction
                    num_predict = 4096 // Higher token limit for longer texts
                }
            };

            var content = new StringContent(
                JsonSerializer.Serialize(request),
                Encoding.UTF8,
                "application/json"
            );

            var response = await _httpClient.PostAsync($"{_baseUrl}/generate", content);
            response.EnsureSuccessStatusCode();

            var responseBody = await response.Content.ReadAsStringAsync();
            var result = JsonSerializer.Deserialize<OllamaResponse>(responseBody);

            if (!string.IsNullOrEmpty(result?.Error))
            {
                _logger.LogError("Ollama API error: {Error}", result.Error);
                throw new Exception($"Ollama API error: {result.Error}");
            }

            var extractedText = result?.Response ?? "";
            
            // Clean up the response - remove common non-text responses
            if (extractedText.Contains("NO_TEXT_FOUND") || 
                extractedText.Contains("I cannot") ||
                extractedText.Contains("I'm not able") ||
                string.IsNullOrWhiteSpace(extractedText))
            {
                return "";
            }

            return extractedText.Trim();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calling Ollama API for OCR with model {ModelName}", modelName);
            throw;
        }
    }
}

public class OllamaResponse
{
    [JsonPropertyName("response")]
    public string? Response { get; set; }

    [JsonPropertyName("error")]
    public string? Error { get; set; }
}
