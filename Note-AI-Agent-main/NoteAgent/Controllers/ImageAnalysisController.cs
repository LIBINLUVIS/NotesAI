using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NoteAgent.DTOs;
using NoteAgent.Services.Interfaces;

namespace NoteAgent.Controllers;

/*[Authorize]*/
[ApiController]
[Route("api/[controller]")]
public class ImageAnalysisController : ControllerBase
{
    private readonly IImageAnalysisAgent _imageAnalysisAgent;
    private readonly ILogger<ImageAnalysisController> _logger;

    public ImageAnalysisController(IImageAnalysisAgent imageAnalysisAgent, ILogger<ImageAnalysisController> logger)
    {
        _imageAnalysisAgent = imageAnalysisAgent;
        _logger = logger;
    }

    [HttpPost("analyze")]
    public async Task<ActionResult<ServiceResponseDto<string>>> AnalyzeImage( IFormFile? file)
    {
        try
        {
            if (file is null || file.Length == 0)
            {
                return BadRequest(new ServiceResponseDto<string> 
                { 
                    Success = false, 
                    Message = "No file uploaded or empty file" 
                });
            }

            var contentType = file.ContentType ?? string.Empty;
            var allowedMimeTypes = new[] { "image/jpeg", "image/png", "image/gif" };
            if (!allowedMimeTypes.Contains(contentType))
            {
                return BadRequest(new ServiceResponseDto<string> 
                { 
                    Success = false, 
                    Message = "Invalid file type. Only JPG, PNG and GIF files are allowed." 
                });
            }

            var result = await _imageAnalysisAgent.ExtractAndAnalyzeImage(file);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing image analysis request");
            return StatusCode(500, new ServiceResponseDto<string> 
            { 
                Success = false, 
                Message = "An error occurred while processing the image" 
            });
        }
    }
}
