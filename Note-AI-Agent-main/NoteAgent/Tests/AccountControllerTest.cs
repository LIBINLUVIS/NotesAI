using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Moq;
using NoteAgent.Controllers;
using NoteAgent.DTOs;
using NoteAgent.Services.Interfaces;
using Xunit;

namespace NoteAgent.Tests;

public class AccountControllerTest
{
    private readonly Mock<IAccountService> _accountService;
    private readonly Mock<IConfiguration> _configuration;
    
    public AccountControllerTest()
    {
        _accountService = new Mock<IAccountService>();
        _configuration = new Mock<IConfiguration>();
    }

    [Fact]
    public async Task AccountController_ValidateToken_WithValidToken()
    {
        //Arrange
        string token = "valid_token";
        var accountServiceResultDto = new ServiceResponseDto<AuthResponse>
        {
            Data = new AuthResponse
            {
                Email = "sample@gmail.com"
            },
            Success = true,
            Message = "Valid token"
        };
        /*_accountService.Setup(s=>s.ValidateToken(token))
            .Returns(accountServiceResultDto);*/
        _accountService.Setup(s => s.ValidateToken(It.Is<string>(t => string.IsNullOrEmpty(t))))
            .Returns(new ServiceResponseDto<AuthResponse>
            {
                Success = false,
                Message = "Invalid token"
            });

        _accountService.Setup(s => s.ValidateToken(It.Is<string>(t => !string.IsNullOrEmpty(t))))
            .Returns(new ServiceResponseDto<AuthResponse>
            {
                Data = new AuthResponse { Email = "sample@gmail.com" },
                Success = true,
                Message = "Valid token"
            });

        var controller = new AccountController(_accountService.Object,_configuration.Object);
        //Act
        var result = controller.ValidateToken(token);
        //Assert
        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        okResult.Value.Should().BeEquivalentTo(accountServiceResultDto);
    }

    [Fact]
    public void AccountController_ValidateToken_WithNullToken()
    {
        string token = "";
        var accountServiceResultDto = new ServiceResponseDto<AuthResponse>
        {
            Success = false,
            Message = "Invalid token"
        };
        
        _accountService.Setup(s => s.ValidateToken(It.Is<string>(t => string.IsNullOrEmpty(t))))
            .Returns(new ServiceResponseDto<AuthResponse>
            {
                Success = false,
                Message = "Invalid token"
            });
        
        var controller = new AccountController(_accountService.Object,_configuration.Object);
        //Act
        var result = controller.ValidateToken(token);
        //Assert
        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        okResult.Value.Should().BeEquivalentTo(accountServiceResultDto);
    }

    [Fact]
    public async Task AccountController_UserInfo_ReturnOkResult_WhenUserIdAndUserNameAreValid()
    {
        //Arrange
        int userId = 1;
        string userName = "sample@gmail.com";
        var userInfoDto = new UserInfoDto
        {
            Email = userName,
            UserId = userId
        };
        var result400 = new ServiceResponseDto<UserInfoDto>
        {
            Data = null,
            Success = false
        };
        var resultOk = new ServiceResponseDto<UserInfoDto>
        {
            Data = userInfoDto,
            Success = true
        };
        _accountService.Setup(s =>
                s.UserInfo(It.Is<int>(userId => userId > 0), It.Is<string>(userName => !string.IsNullOrEmpty(userName))))
            .ReturnsAsync(resultOk);
        _accountService.Setup(s =>
                s.UserInfo(It.Is<int>(userId => userId == 0), It.Is<string>(userName => string.IsNullOrEmpty(userName))))
            .ReturnsAsync(result400);
        //Act
        var result = await _accountService.Object.UserInfo(userId, userName);
        //Assert - FluentAssertions
        result.Should().BeEquivalentTo(resultOk);
    }
    
    [Theory]
    [InlineData(0, "")]
    [InlineData(-1, "")]
    [InlineData(0, null)]
    [InlineData(-1, null)]
    public async Task AccountController_UserInfo_ReturnOkResult_WhenUserIdAndUserNameAreInValid(int userId,string userName)
    {
        //Arrange
        var result400 = new ServiceResponseDto<UserInfoDto>
        {
            Data = null,
            Success = false
        };
        
        _accountService.Setup(s =>
                s.UserInfo(It.Is<int>(userId => userId <= 0), It.Is<string>(userName => string.IsNullOrEmpty(userName))))
            .ReturnsAsync(result400);
        //Act
        var result = await _accountService.Object.UserInfo(userId, userName);
        //Assert - FluentAssertions
        result.Should().BeEquivalentTo(result400);
    }
    
}