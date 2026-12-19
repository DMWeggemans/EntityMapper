namespace EntityMapper.Tests.Models;

public sealed class SelfNode
{
    public int Id { get; set; }
    public SelfNode? Child { get; set; }
}
