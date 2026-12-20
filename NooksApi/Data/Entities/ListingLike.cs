namespace NooksApi.Data.Entities;

public class ListingLike
{
    public Guid UserId { get; set; }
    public Guid ListingId { get; set; }
    public DateTime LikedAt { get; set; } = DateTime.UtcNow;

    public Listing? Listing { get; set; }
    public AppUser? User { get; set; }
}
