using NoteAgent.DTOs;

namespace NoteAgent.Services.Interfaces
{
    public interface IAccountService
    {
        Task<ServiceResponseDto<string>> Verify(SendVerificationCodeDto email);
        Task<ServiceResponseDto<string>> VerifyCode(string code,string email);
        Task<ServiceResponseDto<AuthResponse>> GoogleLogin(string code, CancellationToken token);
        ServiceResponseDto<AuthResponse> ValidateToken(string token);
        Task<ServiceResponseDto<UserInfoDto>> UserInfo(int userId,string userName);
    }
}
