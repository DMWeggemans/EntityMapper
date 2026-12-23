namespace EntityMapper.Tests.Models;

public sealed class UserLoginDto
{
    public int Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public List<TokenExpiryDto> RefreshTokens { get; set; } = [];
}
