using NoteAgent.DTOs;

namespace NoteAgent.Services.Interfaces;

public interface IImageAnalysisAgent
{
    Task<ServiceResponseDto<string>> ExtractAndAnalyzeImage(IFormFile imageFile);
}
