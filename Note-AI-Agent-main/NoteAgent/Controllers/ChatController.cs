using Google.Apis.Auth.OAuth2;
using Google.Apis.Drive.v3;
using Google.Apis.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NoteAgent.DTOs;
using NoteAgent.Services.Interfaces;

namespace NoteAgent.Controllers;

[Route("api/[controller]")]
[ApiController]
public class ChatController(IChatAgent chatagent,INoteService noteservice,GoogleCredential creadential):ControllerBase
{
    [Authorize]
    [HttpGet("chat")]
    public async Task<IActionResult> GetChat(string prompt)
    {
        var response = await chatagent.chat(prompt);
        return Ok(response);
    }

    /*
    [HttpGet("addnote")]
    public async Task<IActionResult> AddNote(string userName,string Content)
    {
        var response = await noteservice.AddNote(userName, Content);
        return Ok(response);
    }*/

    [Authorize]
    [HttpPost("EndNote")]
    public async Task<IActionResult> EndNote()
    {
        var userName = Convert.ToString(HttpContext.Items["Email"]);
        var response = await noteservice.EndNote(userName);
        return Ok(response);
    }
    
    [Authorize]
    [HttpPost("Add")]
    public async Task<IActionResult> AddNote([FromBody] NotesDto note)
    {
        var userId = Convert.ToInt32(HttpContext.Items["UserId"]);
        var userName = Convert.ToString(HttpContext.Items["Email"]);
        var result = await noteservice.Add(userId,note.Content,userName);
        return Ok(result);
    }

    [Authorize]
    [HttpGet("status")]
    public async Task<IActionResult> GetNoteStatus()
    {
        var userName = Convert.ToString(HttpContext.Items["Email"]);
        var result = await noteservice.GetNoteStatus(userName);
        return Ok(result);
    }
    
    [Authorize]
    [HttpGet("download-doc")]
    public async Task<IActionResult> DownloadGoogleDoc(string docId)
    {
        var userId = Convert.ToInt32(HttpContext.Items["UserId"]);
        var response = await noteservice.DownloadGoogleDoc(docId,userId);
        if (response.Success)
        {
            byte[] content = response.Data;
            return File(content, "application/docx", $"document-{docId}.docx");
        }

        return BadRequest(response.Message);
    }


    /*[HttpPost("TestAPI")]
    public async Task<IActionResult> TestAPI()
    {
        var driveService = new DriveService(new BaseClientService.Initializer
        {
            HttpClientInitializer = creadential,
            ApplicationName = "NotesAI"
        });
 
        var request = driveService.Permissions.List(fileId);
        var response = await request.ExecuteAsync();

        foreach (var permission in response.Permissions)
        {
            Console.WriteLine($"Email: {permission.EmailAddress}, Role: {permission.Role}");
        }
       
        return Ok();

    }*/
}