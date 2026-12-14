namespace StudentSystem.Infrastructure.Persistence.Models;

public sealed class HostOrganization
{
    public Guid Id { get; set; }
    public required string Name { get; set; }
}
