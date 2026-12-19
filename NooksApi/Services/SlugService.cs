using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using NooksApi.Data;

namespace NooksApi.Services;

public class SlugService
{
    private readonly NooksDbContext _dbContext;

    public SlugService(NooksDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public static string Slugify(string value)
    {
        var builder = new StringBuilder();

        foreach (var character in value.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            if (char.IsAsciiLetterOrDigit(character))
            {
                builder.Append(char.ToLowerInvariant(character));
            }
            else if (builder.Length > 0 && builder[^1] != '-')
            {
                builder.Append('-');
            }
        }

        var slug = builder.ToString().Trim('-');

        return slug.Length > 0 ? slug : "listing";
    }

    public async Task<string> GenerateUniqueSlugAsync(string name, string? suburb, CancellationToken cancellationToken = default)
    {
        var baseSlug = Slugify(name);
        var baseSlugExists = await SlugExistsAsync(baseSlug, cancellationToken);

        if (!baseSlugExists)
        {
            return baseSlug;
        }

        if (!string.IsNullOrWhiteSpace(suburb))
        {
            var suburbSlug = $"{baseSlug}-{Slugify(suburb)}";
            var suburbSlugExists = await SlugExistsAsync(suburbSlug, cancellationToken);

            if (!suburbSlugExists)
            {
                return suburbSlug;
            }
        }

        var suffix = 2;
        var numberedSlug = $"{baseSlug}-{suffix}";
        var numberedSlugExists = await SlugExistsAsync(numberedSlug, cancellationToken);

        while (numberedSlugExists)
        {
            suffix++;
            numberedSlug = $"{baseSlug}-{suffix}";
            numberedSlugExists = await SlugExistsAsync(numberedSlug, cancellationToken);
        }

        return numberedSlug;
    }

    private Task<bool> SlugExistsAsync(string slug, CancellationToken cancellationToken)
        => _dbContext.Listings.AnyAsync(x => x.Slug == slug, cancellationToken);
}
