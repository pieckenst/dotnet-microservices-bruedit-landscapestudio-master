using Microsoft.EntityFrameworkCore;

namespace Organization.Infrastructure.Persistence;

/// <summary>Non-destructive upgrade for databases originally provisioned with EnsureCreated.</summary>
public static class OrganizationSchema
{
    public static async Task EnsureEmployeeIdentityUniquenessAsync(this OrganizationContext context,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        // Serialize the upgrade across cooperating API instances before checking duplicates or DDL.
        if (context.Database.IsSqlServer())
            await context.Database.ExecuteSqlRawAsync("""
                DECLARE @result int;
                EXEC @result = sys.sp_getapplock @Resource = N'Organization.EmployeeIdentityIndex',
                    @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 30000;
                IF @result < 0 THROW 51000, 'Could not acquire Organization schema upgrade lock.', 1;
                """, cancellationToken);
        else if (context.Database.ProviderName == "Npgsql.EntityFrameworkCore.PostgreSQL")
            await context.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(684273105117203)", cancellationToken);

        if (await context.Employees.Where(x => x.IdentityUserId != null)
            .GroupBy(x => x.IdentityUserId).AnyAsync(g => g.Count() > 1, cancellationToken))
            throw new InvalidOperationException("Duplicate employee IdentityUserId links exist. Resolve the conflicting links before upgrading; no records were deleted.");

        var sql = context.Database.IsSqlServer()
            ? """
              IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_employees_IdentityUserId' AND object_id = OBJECT_ID(N'employees'))
                  CREATE UNIQUE INDEX [UX_employees_IdentityUserId] ON [employees] ([IdentityUserId]) WHERE [IdentityUserId] IS NOT NULL;
              DROP INDEX IF EXISTS [IX_employees_IdentityUserId] ON [employees];
              """
            : """
              CREATE UNIQUE INDEX IF NOT EXISTS "UX_employees_IdentityUserId"
                  ON "employees" ("IdentityUserId") WHERE "IdentityUserId" IS NOT NULL;
              DROP INDEX IF EXISTS "IX_employees_IdentityUserId";
              """;
        await context.Database.ExecuteSqlRawAsync(sql, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}
