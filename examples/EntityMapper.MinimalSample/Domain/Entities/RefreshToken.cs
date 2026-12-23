namespace EntityMapper.MinimalSample.Domain.Entities
{
    public sealed class RefreshToken
    {
        public int Id { get; set; }
        public DateTimeOffset ExpiresOn { get; set; }
        public int UserId { get; set; }
        public User User { get; set; } = null!;
    }
}
