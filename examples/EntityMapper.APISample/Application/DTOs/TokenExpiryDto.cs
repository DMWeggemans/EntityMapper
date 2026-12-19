namespace EntityMapper.APISample.Application.DTOs;

/// <summary>Expiration information for a refresh token.</summary>
public sealed record TokenExpiryDto(DateTimeOffset ExpiresOn);
