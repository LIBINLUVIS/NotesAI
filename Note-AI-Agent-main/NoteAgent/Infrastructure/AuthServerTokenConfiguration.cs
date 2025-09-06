using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace NoteAgent.Infrastructure;

public class AuthServerTokenConfiguration
{

        public static TokenValidationParameters GetTokenValidationParams(IConfiguration config)
        {
            var key = Encoding.UTF8.GetBytes(config["JwtOptions:SigningKey"]!);

            return new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(key),
                ValidateIssuer = true,
                ValidIssuer = config["JwtOptions:Issuer"],
                ValidateAudience = true,
                ValidAudience = config["JwtOptions:Audience"],
                ClockSkew = TimeSpan.Zero
            };
        }
    
}