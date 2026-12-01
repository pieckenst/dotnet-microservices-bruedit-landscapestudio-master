using Microsoft.EntityFrameworkCore;

namespace Organization.Infrastructure.Persistence;

/// <summary>Non-destructive upgrade for databases originally provisioned with EnsureCreated.</summary>
public static class OrganizationSchema
{
    public static async Task EnsureEmployeeIdentityUniquenessAsync(this OrganizationContext context,
        CancellationToken cancellationToken = default)
    {
        if (await context.Employees.Where(x => x.IdentityUserId != null)
            .GroupBy(x => x.IdentityUserId).AnyAsync(g => g.Count() > 1, cancellationToken))
            throw new InvalidOperationException("Duplicate employee IdentityUserId links exist. Resolve the conflicting links before upgrading; no records were deleted.");

        var sql = context.Database.IsSqlServer()
            ? """
              IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_employees_IdentityUserId' AND object_id = OBJECT_ID(N'employees'))
                  CREATE UNIQUE INDEX [UX_employees_IdentityUserId] ON [employees] ([IdentityUserId]) WHERE [IdentityUserId] IS NOT NULL;
              """
            : """
              CREATE UNIQUE INDEX IF NOT EXISTS "UX_employees_IdentityUserId"
                  ON "employees" ("IdentityUserId") WHERE "IdentityUserId" IS NOT NULL;
              """;
        await context.Database.ExecuteSqlRawAsync(sql, cancellationToken);
    }
}
