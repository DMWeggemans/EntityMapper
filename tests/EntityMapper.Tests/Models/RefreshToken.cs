namespace EntityMapper.Tests.Models;

public sealed class RefreshToken
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public DateTime ExpiresOn { get; set; }
    public User? User { get; set; }
}
