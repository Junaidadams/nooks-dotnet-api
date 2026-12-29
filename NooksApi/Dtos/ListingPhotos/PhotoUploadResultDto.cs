using NooksApi.Data.Enums;

namespace NooksApi.Dtos.ListingPhotos;

public sealed record PhotoUploadResultDto(PhotoUploadStatus Status, ListingPhotoShortDto? Photo = null);
