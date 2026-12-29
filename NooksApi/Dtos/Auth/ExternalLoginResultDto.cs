using NooksApi.Data.Entities;
using NooksApi.Data.Enums;

namespace NooksApi.Dtos.Auth;

public sealed record ExternalLoginResultDto(ExternalLoginStatus Status, AppUser? User = null);
