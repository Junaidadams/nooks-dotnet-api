using Microsoft.EntityFrameworkCore;
using NooksApi.Data.Entities;

namespace NooksApi.Data.Seeders;

public static class CertifierSeeder
{
    public static async Task SeedAsync(NooksDbContext dbContext, CancellationToken cancellationToken = default)
    {
        var certifiersExist = await dbContext.Certifiers.AnyAsync(cancellationToken);

        if (certifiersExist)
        {
            return;
        }

        dbContext.Certifiers.AddRange(
            new Certifier { Name = "Muslim Judicial Council Halaal Trust", ShortName = "MJC" },
            new Certifier { Name = "South African National Halaal Authority", ShortName = "SANHA" });

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
