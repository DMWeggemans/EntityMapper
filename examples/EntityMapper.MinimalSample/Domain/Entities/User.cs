namespace EntityMapper.MinimalSample.Domain.Entities
{
    public sealed class User
    {
        public int Id { get; set; }
        public string UserName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public List<RefreshToken> RefreshTokens { get; set; } = [];
    }
}
