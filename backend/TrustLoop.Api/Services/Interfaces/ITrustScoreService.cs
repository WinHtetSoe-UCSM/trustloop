using TrustLoop.Api.Models.DTOs;

namespace TrustLoop.Api.Services.Interfaces;

public interface ITrustScoreService
{
    Task CalculateAndUpdateAsync(string userId);
    Task<decimal> GetScoreAsync(string userId);
    Task<TrustScoreExplanationDto?> GetExplanationAsync(string userId);
}

public interface IUserProfileService
{
    Task<PublicUserProfileDto?> GetPublicProfileAsync(string userId);
}
