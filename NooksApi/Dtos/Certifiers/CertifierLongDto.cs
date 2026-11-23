using System.Linq.Expressions;
using NooksApi.Data.Entities;

namespace NooksApi.Dtos.Certifiers;

public sealed record CertifierLongDto
{
    public required int Id { get; init; }
    public required string Name { get; init; }
    public required string ShortName { get; init; }
    public string? Website { get; init; }
    public required bool IsActive { get; init; }

    public static Expression<Func<Certifier, CertifierLongDto>> QueryProjection => x =>
        new CertifierLongDto
        {
            Id = x.Id,
            Name = x.Name,
            ShortName = x.ShortName,
            Website = x.Website,
            IsActive = x.IsActive
        };
}
