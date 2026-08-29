using TrustLoop.Api.Models.DTOs;
using TrustLoop.Api.Models.Entities;

namespace TrustLoop.Api.Services.Interfaces;

public interface IJwtTokenService
{
    (string Token, DateTime ExpiresAt) CreateToken(ApplicationUser user, IEnumerable<string>? roles = null);
}
