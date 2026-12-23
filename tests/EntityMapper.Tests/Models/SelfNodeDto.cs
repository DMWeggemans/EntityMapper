namespace EntityMapper.Tests.Models;

public sealed class SelfNodeDto
{
    public int Id { get; set; }
    public SelfNodeDto? Child { get; set; }
}
