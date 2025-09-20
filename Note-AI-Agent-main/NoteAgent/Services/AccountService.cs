using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NoteAgent.Data;
using NoteAgent.DTOs;
using NoteAgent.Models;
using NoteAgent.Services.Interfaces;
using SendGrid;
using SendGrid.Helpers.Mail;
using System.Runtime.CompilerServices;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.IdentityModel.Tokens;
using NoteAgent.Infrastructure;

namespace NoteAgent.Services
{
    public class AccountService:IAccountService
    {
        private readonly NoteAIDataContext _noteContext;
        private  SendGridClient _sendGridClient;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _config;
        public AccountService(NoteAIDataContext noteContext,IHttpClientFactory httpClientFactory,IConfiguration config)
        {
            _noteContext = noteContext;
            _sendGridClient = new SendGridClient("SG.DUMMYKEY1234567890abcdefghijklmnopqrstuvwx.yzABCDEFGHIJKLMNOpqrstuvwxyz1234567890");
            _httpClientFactory = httpClientFactory;
            _config = config;
        }
        public async Task<ServiceResponseDto<string>> Verify(SendVerificationCodeDto model)
        {
            var user_record = await _noteContext.Users.Where(x => x.UserName == model.Email && x.IsVerified).AnyAsync();
            if (user_record)
            {
                return new ServiceResponseDto<string>
                {
                    Success = true,
                    Message = "Usered Verified",
                    Data = model.Email,
                };

            }
            string Code = GeneraterandomCode();
            if(!await _noteContext.Users.Where(x=>x.UserName == model.Email).AnyAsync())
            {
                var userObj = new User
                {
                    UserName = model.Email,
                    VerificationCode = Code,
                    CreatedOn = DateTime.UtcNow,
                    IsVerified = false
                };
                await _noteContext.Users.AddAsync(userObj);
                await _noteContext.SaveChangesAsync();
            }

            // send email to the user for verification
            try
            {
                bool IsSend = await SendEmailtoUserAsync(Code, model.Email);
                if (IsSend)
                {
                    return new ServiceResponseDto<string>
                    {
                        Data = model.Email,
                        Message = "Verification code sent to your email",
                        Success = true
                    };
                }
                else
                {
                    return new ServiceResponseDto<string>
                    {
                        Data = model.Email,
                        Message = "Something went wrong while sending the code",
                        Success = false
                    };
                }
            }
            catch (Exception ex)
            {
                return new ServiceResponseDto<string>
                {
                    Data = model.Email,
                    Message = $"{ex.Message}",
                    Success = true
                };
            }

        }

        public async Task<ServiceResponseDto<bool>> VerifyCode(string code,string email)
        {
            var user_record = await _noteContext.Users.Where(x => x.UserName == email && x.VerificationCode == code).FirstOrDefaultAsync();
            if (user_record == null)
            {
                return new ServiceResponseDto<bool>
                {
                    Data = false,
                    Message = "Invalid code",
                    Success = false
                };
            }
            else
            {
                user_record.IsVerified = true;
                await _noteContext.SaveChangesAsync();

                return new ServiceResponseDto<bool>{
                    Data = false,
                    Message = "User verified",
                    Success = true
                };
            }
        }


        private  async Task<bool> SendEmailtoUserAsync(string code,string email)
        {
                // use sendgrid to send email
                string templateId = "d-241da9c3601c443fad522050294a5455";
                string fromAddress = "libinluvis123@gmail.com";
                string fromName = "NotesAI";
                string subject = "NotesAI User Verify Code";
                var plainTextContent = Regex.Replace(code, "<[^>]*>", "");
                var from = new EmailAddress(fromAddress, fromName);
                var to = new EmailAddress(email);
                var msg = MailHelper.CreateSingleEmail(from, to, subject, plainTextContent, code);
                try
                {
                var response = await _sendGridClient.SendEmailAsync(msg);
                return true;
                }
                catch(Exception ex){
                return false;
                }
        }

        public async Task<ServiceResponseDto<AuthResponse>> GoogleLogin(string code, CancellationToken token)
        {
            var tokenResponse = await ExchangeGoogleCodeForTokens(code);
            if (tokenResponse == null || string.IsNullOrEmpty(tokenResponse.AccessToken))
            {
                return new ServiceResponseDto<AuthResponse>
                {
                    Success = false,
                    Message = "Failed to retrieve google access token",
                };
            }
            //get user info from Google
            var googleUser = await  GetGoogleUserInfo(tokenResponse.AccessToken);
            if (googleUser != null && !string.IsNullOrEmpty(googleUser.Email))
            {
                User user = await _noteContext.Users.Where(u => u.UserName == googleUser.Email).Include(u=>u.UserDetails)
                    .FirstOrDefaultAsync(token);
                if (user == null || user.UserId==0)
                {
                    if (user == null)
                        user = new User();
                    user.UserName = googleUser.Email;
                    user.IsVerified = true;
                    await _noteContext.Users.AddAsync(user);
                    await _noteContext.SaveChangesAsync();
                    //save the userdetails to the user details table
                    var userDetailsObj = new UserDetails
                    {
                        AccessToken = tokenResponse.AccessToken,
                        CreatedOn = DateTime.UtcNow,
                        Provider = "Google",
                        UpdatedOn = DateTime.UtcNow,
                        UserId = user.UserId
                    };
                    await _noteContext.UserDetails.AddAsync(userDetailsObj);
                    await _noteContext.SaveChangesAsync();
                }
                //update the user with new accesstoken from google
                if (user!=null && user.UserDetails!=null && tokenResponse.AccessToken != null)
                {
                    user.UserDetails.AccessToken = tokenResponse.AccessToken;
                    user.UserDetails.UpdatedOn = DateTime.UtcNow;
                    await _noteContext.SaveChangesAsync();
                }
                    
                var authResponse = GenerateAuthResponse(user.UserName,user.UserId,"NotesAi-client");
                var authResponseObj = new AuthResponse
                {
                    Email = authResponse.Email,
                    AccessToken = authResponse.AccessToken,
                    AccessTokenExpiry = authResponse.AccessTokenExpiry,
                    UserProfile = googleUser?.Picture
                };
            
                return new ServiceResponseDto<AuthResponse>
                {
                    Success = true,
                    Message = "Google access token granted!",
                    Data = authResponseObj
                };
            }
       
                return new ServiceResponseDto<AuthResponse>
                {
                    Success = false,
                    Message = "Failed to retrieve google User Info",
                    Data = null
                };
        }
        
        public ServiceResponseDto<AuthResponse> ValidateToken(string authToken)
        {
            var tokenHandler = new JwtSecurityTokenHandler();
            var tokenValidationParameters = AuthServerTokenConfiguration.GetTokenValidationParams(_config);
            SecurityToken validatedToken;
            ClaimsPrincipal principal = tokenHandler.ValidateToken(authToken, tokenValidationParameters, out validatedToken);
            if (!authToken.IsNullOrEmpty() && principal != null)
            {
                string email = principal.FindFirstValue("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/emailaddress");
                if (email == null)
                {
                    return new ServiceResponseDto<AuthResponse>
                    {
                        Success = false,
                        Message = "InValid token"
                    };
                }
                
                return new ServiceResponseDto<AuthResponse>
                {
                    Data = new AuthResponse
                    {
                        Email = email,
                    },
                    Success = true,
                    Message = "Valid token"
                };
            }


            return new ServiceResponseDto<AuthResponse>
            {
                Success = false,
                Message = "InValid token"
            };
        }

        public async Task<ServiceResponseDto<GoogleUserInfo>> UserInfoGoogle(string accessToken)
        {
            var response = await GetGoogleUserInfo(accessToken);
            if (response != null)
            {
                return new ServiceResponseDto<GoogleUserInfo>
                {
                    Data = response,
                    Success = true
                };
            }
            else
            {
                return new ServiceResponseDto<GoogleUserInfo>
                {
                    Data = null,
                    Success = false
                };
            }
        }

        public async Task<ServiceResponseDto<UserInfoDto>> UserInfo(int userId ,string userName)
        {
            if (userId > 0 && userName != null)
            {
                UserInfoDto userInfoObj = new UserInfoDto
                {
                    Email = userName,
                    UserId = userId
                };
                return new ServiceResponseDto<UserInfoDto>
                {
                   Data = userInfoObj,
                   Success = true
                };
            }
            return new ServiceResponseDto<UserInfoDto>
            {
               Data = null,
               Success = false
            };
        } 
        
        private AuthResponse GenerateAuthResponse(string email, int userId, string audience)
        {
            if (userId == 0)
            {
                userId = _noteContext.Users.AsNoTracking().FirstOrDefault(u => u.UserName == email)?.UserId ?? 0;
            }
            DateTime expirationTime = DateTime.UtcNow.AddDays(365);
            var claims = new[]
            {
                new Claim(JwtRegisteredClaimNames.Sub, userId.ToString()),
                new Claim(JwtRegisteredClaimNames.Email, email),
            };

            audience = string.IsNullOrEmpty(audience) ? "NotesAi-client" : audience;
            var token = new JwtSecurityToken
            (
                issuer: _config["JwtOptions:Issuer"],
                audience: audience,
                claims: claims,
                expires: expirationTime,
                notBefore: DateTime.UtcNow,
                signingCredentials: new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["JwtOptions:SigningKey"]!)),
                    SecurityAlgorithms.HmacSha256)
            );

            AuthResponse auth = new AuthResponse
            {
                Email = email,
                AccessTokenExpiry = expirationTime,
                AccessToken = new JwtSecurityTokenHandler().WriteToken(token)
            };
            return auth;
        }

        private async Task<GoogleUserInfo> GetGoogleUserInfo(string accessToken)
        {
            try
            {
                var httpClient = _httpClientFactory.CreateClient();
                var response = await httpClient.GetAsync($"https://www.googleapis.com/oauth2/v2/userinfo?access_token={accessToken}");
                if (!response.IsSuccessStatusCode)
                    return null;

                var json = await response.Content.ReadAsStringAsync();
                var userDetails = JsonSerializer.Deserialize<GoogleUserInfo>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                return JsonSerializer.Deserialize<GoogleUserInfo>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            }
            catch (Exception ex)
            {
                return null;
            }
        }

        private static string GeneraterandomCode()
        {
            Random random = new Random();
            return string.Join("", Enumerable.Range(0, 6).Select(_ => random.Next(0, 10)));
        }
        
        private async Task<GoogleTokenResponse> ExchangeGoogleCodeForTokens(string code)
        {
            try
            {
                var clientId = _config["Google:ClientId"];
                var clientSecret = _config["Google:clientSecret"];
                var redirectUri = "http://localhost:5073/api/Account/google/callback";

                var httpClient = new HttpClient();

                var parameters = new Dictionary<string, string>
                {
                    {"code", code},
                    {"client_id", clientId},
                    {"client_secret", clientSecret},
                    {"redirect_uri", redirectUri},
                    {"grant_type", "authorization_code"}
                };

                var content = new FormUrlEncodedContent(parameters);
                var response = await httpClient.PostAsync("https://oauth2.googleapis.com/token", content);

                if (!response.IsSuccessStatusCode)
                    return null;

                var json = await response.Content.ReadAsStringAsync();
                return JsonSerializer.Deserialize<GoogleTokenResponse>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            }
            catch (Exception ex)
            {
                /*_logger.LogError(ex, "Error exchanging Google code for tokens:{message}", ex.Message);*/
                return null;
            }

        }
    }
}
