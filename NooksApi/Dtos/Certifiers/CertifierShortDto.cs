using System.Linq.Expressions;
using NooksApi.Data.Entities;

namespace NooksApi.Dtos.Certifiers;

public sealed record CertifierShortDto
{
    public required int Id { get; init; }
    public required string Name { get; init; }
    public required string ShortName { get; init; }

    public static Expression<Func<Certifier, CertifierShortDto>> QueryProjection => x =>
        new CertifierShortDto
        {
            Id = x.Id,
            Name = x.Name,
            ShortName = x.ShortName
        };
}
