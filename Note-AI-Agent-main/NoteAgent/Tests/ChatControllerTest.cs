using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Moq;
using NoteAgent.Controllers;
using NoteAgent.DTOs;
using NoteAgent.Migrations;
using NoteAgent.Services.Interfaces;
using Xunit;

namespace NoteAgent.Tests;

public class ChatControllerTest
{
    private readonly Mock<IAccountService> _accountService;
    public ChatControllerTest()
    {
        _accountService = new Mock<IAccountService>();
    }
    
    [Fact]
    public async Task AccountController_VerifyCode_ReturnOkResult_WithValidDataNotNull()
    {
        //Arrange
        string code = "977555";
        string email = "slwnpos89b@jkotypc.com";
        var accountServiceResultDto = new ServiceResponseDto<bool>
        {
            Data = true,
            Success = true,
            Message = "User verified"
        };
        _accountService.Setup(s => s.VerifyCode(code, email))
            .ReturnsAsync(accountServiceResultDto);
        //Act
        var result = await _accountService.Object.VerifyCode(code, email);
        Console.WriteLine(result);
        //Assert - FluentAssertions
        accountServiceResultDto.Should().BeEquivalentTo(result);
    }
    /*[Fact]
    public async Task GetChat_ReturnsOkResult_WhenPromptIsValid()
    {
        var chatAgentMock = new Mock<IChatAgent>();
        chatAgentMock.Setup(x => x.chat("hello")).ReturnsAsync(new ServiceResponseDto<string> { Data = "response" });
        var noteServiceMock = new Mock<INoteService>();
        var controller = new ChatController(chatAgentMock.Object, noteServiceMock.Object, null);
    
        var result = await controller.GetChat("hello");
    
        var okResult = Assert.IsType<OkObjectResult>(result);
        Assert.Equal("response", okResult.Value);
    }
    
    [Fact]
    public async Task GetChat_ReturnsOkResult_WhenPromptIsEmpty()
    {
        var chatAgentMock = new Mock<IChatAgent>();
        chatAgentMock.Setup(x => x.chat("")).ReturnsAsync(new ServiceResponseDto<string> { Data = "response" });
        var noteServiceMock = new Mock<INoteService>();
        var controller = new ChatController(chatAgentMock.Object, noteServiceMock.Object, null);
    
        var result = await controller.GetChat("");
    
        var okResult = Assert.IsType<OkObjectResult>(result);
        Assert.Equal("empty response", okResult.Value);
    }
    
    [Fact]
    public async Task EndNote_ReturnsOkResult_WithValidUserName()
    {
        var noteServiceMock = new Mock<INoteService>();
        noteServiceMock.Setup(x => x.EndNote("user@example.com")).ReturnsAsync(new ServiceResponseDto<string> { Data = "ended" });
        var chatAgentMock = new Mock<IChatAgent>();
        var controller = new ChatController(chatAgentMock.Object, noteServiceMock.Object, null);
        controller.ControllerContext.HttpContext = new DefaultHttpContext();
        controller.ControllerContext.HttpContext.Items["Email"] = "user@example.com";
    
        var result = await controller.EndNote();
    
        var okResult = Assert.IsType<OkObjectResult>(result);
        Assert.Equal("ended", okResult.Value);
    }
    
    [Fact]
    public async Task EndNote_ReturnsOkResult_WhenUserNameIsNull()
    {
        var noteServiceMock = new Mock<INoteService>();
        noteServiceMock.Setup(x => x.EndNote(null)).ReturnsAsync(new ServiceResponseDto<string> { Data = "ended" });
        var chatAgentMock = new Mock<IChatAgent>();
        var controller = new ChatController(chatAgentMock.Object, noteServiceMock.Object, null);
        controller.ControllerContext.HttpContext = new DefaultHttpContext();
    
        var result = await controller.EndNote();
    
        var okResult = Assert.IsType<OkObjectResult>(result);
        Assert.Equal("ended", okResult.Value);
    }
    
    [Fact]
    public async Task AddNote_ReturnsOkResult_WithValidNote()
    {
        var noteServiceMock = new Mock<INoteService>();
        noteServiceMock.Setup(x => x.Add(1, "content", "user@example.com")).ReturnsAsync(new ServiceResponseDto<string> { Data = "added" });noteServiceMock.Setup(x => x.Add(1, "", "user@example.com")).ReturnsAsync(new ServiceResponseDto<string> { Data = "added" });noteServiceMock.Setup(x => x.GetNoteStatus("user@example.com")).ReturnsAsync(new ServiceResponseDto<bool> { Data = true, Message = "status" });noteServiceMock.Setup(x => x.GetNoteStatus(null)).ReturnsAsync(new ServiceResponseDto<bool> { Data = true, Message = "status" });
        var chatAgentMock = new Mock<IChatAgent>();
        var controller = new ChatController(chatAgentMock.Object, noteServiceMock.Object, null);
        controller.ControllerContext.HttpContext = new DefaultHttpContext();
        controller.ControllerContext.HttpContext.Items["UserId"] = 1;
        controller.ControllerContext.HttpContext.Items["Email"] = "user@example.com";
        var note = new NotesDto { Content = "content" };
    
        var result = await controller.AddNote(note);
    
        var okResult = Assert.IsType<OkObjectResult>(result);
        Assert.Equal("added", okResult.Value);
    }
    
    [Fact]
    public async Task AddNote_ReturnsOkResult_WhenNoteContentIsEmpty()
    {
        var noteServiceMock = new Mock<INoteService>();
        noteServiceMock.Setup(x => x.Add(1, "", "user@example.com")).ReturnsAsync(new ServiceResponseDto<string> { Data = "added" });noteServiceMock.Setup(x => x.GetNoteStatus("user@example.com")).ReturnsAsync(new ServiceResponseDto<bool> { Data = true, Message = "status" });noteServiceMock.Setup(x => x.GetNoteStatus(null)).ReturnsAsync(new ServiceResponseDto<bool> { Data = true, Message = "status" });
        var chatAgentMock = new Mock<IChatAgent>();
        var controller = new ChatController(chatAgentMock.Object, noteServiceMock.Object, null);
        controller.ControllerContext.HttpContext = new DefaultHttpContext();
        controller.ControllerContext.HttpContext.Items["UserId"] = 1;
        controller.ControllerContext.HttpContext.Items["Email"] = "user@example.com";
        var note = new NotesDto { Content = "" };
    
        var result = await controller.AddNote(note);
    
        var okResult = Assert.IsType<OkObjectResult>(result);
        Assert.Equal("added", okResult.Value);
    }
    
    [Fact]
    public async Task GetNoteStatus_ReturnsOkResult_WithValidUserName()
    {
        var noteServiceMock = new Mock<INoteService>();
        noteServiceMock.Setup(x => x.GetNoteStatus("user@example.com")).ReturnsAsync(new ServiceResponseDto<bool> { Data = true, Message = "status" });noteServiceMock.Setup(x => x.GetNoteStatus(null)).ReturnsAsync(new ServiceResponseDto<bool> { Data = true, Message = "status" });
        var chatAgentMock = new Mock<IChatAgent>();
        var controller = new ChatController(chatAgentMock.Object, noteServiceMock.Object, null);
        controller.ControllerContext.HttpContext = new DefaultHttpContext();
        controller.ControllerContext.HttpContext.Items["Email"] = "user@example.com";
    
        var result = await controller.GetNoteStatus();
    
        var okResult = Assert.IsType<OkObjectResult>(result);
        Assert.Equal("status", okResult.Value);
    }
    
    [Fact]
    public async Task GetNoteStatus_ReturnsOkResult_WhenUserNameIsNull()
    {
        var noteServiceMock = new Mock<INoteService>();
        noteServiceMock.Setup(x => x.GetNoteStatus(null)).ReturnsAsync(new ServiceResponseDto<bool> { Data = true, Message = "status" });
        var chatAgentMock = new Mock<IChatAgent>();
        var controller = new ChatController(chatAgentMock.Object, noteServiceMock.Object, null);
        controller.ControllerContext.HttpContext = new DefaultHttpContext();
    
        var result = await controller.GetNoteStatus();
    
        var okResult = Assert.IsType<OkObjectResult>(result);
        Assert.Equal("status", okResult.Value);
    }*/


}