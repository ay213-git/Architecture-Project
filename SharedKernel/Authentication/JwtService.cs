using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace SharedKernel.Authentication
{
    public class JwtService : IJwtService
    {
        private readonly IConfiguration _config;
        private readonly ILogger<JwtService> _logger;

        public JwtService(IConfiguration config, ILogger<JwtService> logger)
        {
            _config = config;
            _logger = logger;
        }

        public string GenerateToken(JwtUser user)
        {
            try
            {
                _logger.LogInformation("Generating token for user: {UserName}, email: {Email}", user.UserName, user.Email);

                var keyString = _config["Jwt:Key"] ?? throw new InvalidOperationException("JWT Key is missing in configuration.");

                var keyBytes = Encoding.UTF8.GetBytes(keyString);
                if (keyBytes.Length < 32)
                {
                    throw new InvalidOperationException("JWT Key is too short. Minimum 32 bytes required for HS256.");
                }

                var claims = new[]
                {
                    new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                    new Claim(ClaimTypes.Email, user.Email),
                    new Claim(ClaimTypes.Role, user.Role)
                };

                var signingKey = new SymmetricSecurityKey(keyBytes);
                var creds = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);

                var expiryMinutesString = _config["Jwt:ExpireMinutes"] ?? "60";
                if (!double.TryParse(expiryMinutesString, out var expireMinutes))
                {
                    _logger.LogWarning("Invalid JWT expiry configuration '{ExpireMinutes}', defaulting to 60 minutes.", expiryMinutesString);
                    expireMinutes = 60;
                }

                var token = new JwtSecurityToken(
                    issuer: _config["Jwt:Issuer"],
                    audience: _config["Jwt:Audience"],
                    claims: claims,
                    expires: DateTime.UtcNow.AddMinutes(expireMinutes),
                    signingCredentials: creds
                );

                var jwtToken = new JwtSecurityTokenHandler().WriteToken(token);
                _logger.LogInformation("JWT token successfully generated for user {UserName}.", user.UserName);
                return jwtToken;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating JWT token for user {UserName}.", user.UserName);
                throw;
            }
        }
    }
}
