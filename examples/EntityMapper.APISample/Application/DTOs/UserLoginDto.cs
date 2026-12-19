namespace EntityMapper.APISample.Application.DTOs;

/// <summary>User details and refresh-token expirations returned by the sample API.</summary>
public sealed record UserLoginDto(
    int Id,
    string UserName,
    string Email,
    List<TokenExpiryDto> RefreshTokens);
