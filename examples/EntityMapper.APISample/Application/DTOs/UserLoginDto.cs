namespace EntityMapper.APISample.Application.DTOs
{
    public sealed record UserLoginDTO(
        int Id,
        string UserName,
        string Email,
        List<TokenExpiryDTO> RefreshTokens
    );
}
