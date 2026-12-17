namespace NooksApi.Data.Entities;

public abstract class BaseEntity
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid UniqueId { get; protected set; } = Guid.NewGuid();
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public bool Active { get; protected set; } = true;
    
    // domain functions bruv
    public void Deactivate() => Active = false;
    public void Activate() => Active = true;
    public void IsUpdated() => UpdatedAt = DateTime.UtcNow;

}
