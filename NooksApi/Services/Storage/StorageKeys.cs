namespace NooksApi.Services.Storage;

public static class StorageKeys
{
    public static string ListingPhoto(Guid listingId, string extension)
        => $"listings/{listingId}/{Guid.NewGuid()}.{extension}";

    public static string Avatar(Guid userId, string extension)
        => $"avatars/{userId}/{Guid.NewGuid()}.{extension}";

    public static string ClaimProof(Guid claimId, string extension)
        => $"claims/{claimId}/{Guid.NewGuid()}.{extension}";
}
