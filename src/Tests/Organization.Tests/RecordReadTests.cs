using Organization.Application.Contracts;
using Organization.Application.Features.Brigades;
using Organization.Infrastructure.Repositories;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Organization.API.Controllers;
using Organization.Application.Features.Employees;
using Organization.Application.Features.Positions;
using Organization.Domain.Entities;
using Organization.Infrastructure.Persistence;
using Shared.Common.Persistence;
using Xunit;

namespace Organization.Tests;

public sealed class RecordReadTests
{
    [Theory]
    [InlineData(typeof(EmployeesController))]
    [InlineData(typeof(PositionsController))]
    [InlineData(typeof(BrigadesController))]
    public void DetailEndpointSupportsGetWithReadPermission(Type controller)
    {
        var method = controller.GetMethod("GetById");
        Assert.NotNull(method);
        Assert.Contains(method!.GetCustomAttributes(typeof(HttpGetAttribute), false).Cast<HttpGetAttribute>(),
            attribute => attribute.Template == "{id:guid}");
        Assert.Contains(method.GetCustomAttributes(typeof(AuthorizeAttribute), false).Cast<AuthorizeAttribute>(),
            attribute => attribute.Policy == "organization.read");
    }

    [Fact]
    public async Task EmployeeIdentityUniquenessUpgradePreservesRowsAndRejectsDuplicateLinks()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<OrganizationContext>().UseSqlite(connection).Options;
        await using var context = new OrganizationContext(options);
        await context.Database.EnsureCreatedAsync();
        await context.Database.ExecuteSqlRawAsync("DROP INDEX UX_employees_IdentityUserId");
        await context.Database.ExecuteSqlRawAsync("CREATE INDEX IX_employees_IdentityUserId ON employees (IdentityUserId)");
        var position = new Position(Guid.NewGuid(), "DESIGN", "Designer", "", 1);
        var identity = Guid.NewGuid();
        context.Positions.Add(position);
        context.Employees.AddRange(
            new Employee(Guid.NewGuid(), "LINK-1", "First", "Employee", position.Id, new DateOnly(2020, 1, 1), identity),
            new Employee(Guid.NewGuid(), "LINK-2", "Second", "Employee", position.Id, new DateOnly(2020, 1, 1)),
            new Employee(Guid.NewGuid(), "LINK-3", "Third", "Employee", position.Id, new DateOnly(2020, 1, 1)));
        await context.SaveChangesAsync();
        await context.EnsureEmployeeIdentityUniquenessAsync();
        await context.EnsureEmployeeIdentityUniquenessAsync();
        Assert.Equal(3, await context.Employees.CountAsync());
        await using (var command = connection.CreateCommand())
        {
            command.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type='index' AND name='IX_employees_IdentityUserId'";
            Assert.Equal(0L, (long)(await command.ExecuteScalarAsync())!);
        }
        context.Employees.Add(new Employee(Guid.NewGuid(), "LINK-4", "Fourth", "Employee", position.Id,
            new DateOnly(2020, 1, 1), identity));
        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
        context.ChangeTracker.Clear();
        Assert.Equal(3, await context.Employees.CountAsync());
    }

    [Fact]
    public async Task LegacyDuplicateIdentityLinksPreventUpgradeWithoutDeletingRecords()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<OrganizationContext>().UseSqlite(connection).Options;
        await using var context = new OrganizationContext(options);
        await context.Database.EnsureCreatedAsync();
        await context.Database.ExecuteSqlRawAsync("DROP INDEX UX_employees_IdentityUserId");
        await context.Database.ExecuteSqlRawAsync("CREATE INDEX IX_employees_IdentityUserId ON employees (IdentityUserId)");
        var position = new Position(Guid.NewGuid(), "DESIGN", "Designer", "", 1);
        var identity = Guid.NewGuid();
        context.Positions.Add(position);
        context.Employees.AddRange(
            new Employee(Guid.NewGuid(), "DUP-1", "First", "Employee", position.Id, new DateOnly(2020, 1, 1), identity),
            new Employee(Guid.NewGuid(), "DUP-2", "Second", "Employee", position.Id, new DateOnly(2020, 1, 1), identity));
        await context.SaveChangesAsync();

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => context.EnsureEmployeeIdentityUniquenessAsync());
        Assert.Contains("Duplicate employee IdentityUserId", error.Message);
        context.ChangeTracker.Clear();
        var employees = await context.Employees.AsNoTracking().ToListAsync();
        Assert.Equal(2, employees.Count);
        Assert.All(employees, employee => Assert.Equal(identity, employee.IdentityUserId));
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type='index' AND name='IX_employees_IdentityUserId'";
        Assert.Equal(1L, (long)(await command.ExecuteScalarAsync())!);
    }

    [Fact]
    public async Task ExistingInactivePositionCanBeRetainedButNotNewlyAssigned()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<OrganizationContext>().UseSqlite(connection).Options;
        await using var context = new OrganizationContext(options);
        await context.Database.EnsureCreatedAsync();
        var current = new Position(Guid.NewGuid(), "OLD", "Original position", "", 1);
        var other = new Position(Guid.NewGuid(), "OTHER", "Other position", "", 2);
        var employee = new Employee(Guid.NewGuid(), "EMP-OLD", "First", "Employee", current.Id, new DateOnly(2020, 1, 1));
        current.SetActive(false);
        other.SetActive(false);
        context.Positions.AddRange(current, other);
        context.Employees.Add(employee);
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();

        var employees = new RepositoryBase<Employee>(context);
        var positions = new RepositoryBase<Position>(context);
        var update = new UpdateEmployeeCommandHandler(employees, positions);
        var command = new UpdateEmployeeCommand(employee.Id, employee.EmployeeNumber, "Updated", employee.LastName,
            current.Id, employee.HireDate, null, null, null);
        var saved = await update.Handle(command, CancellationToken.None);
        Assert.NotNull(saved);
        Assert.Equal(current.Id, saved!.PositionId);
        Assert.Equal("Updated", saved.FirstName);
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            update.Handle(command with { PositionId = other.Id }, CancellationToken.None));
        var create = new CreateEmployeeCommandHandler(employees, positions);
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            create.Handle(new CreateEmployeeCommand("EMP-NEW", "New", "Employee", current.Id,
                employee.HireDate, null, null, null), CancellationToken.None));
        context.ChangeTracker.Clear();
        Assert.Equal(current.Id, (await context.Employees.AsNoTracking().SingleAsync()).PositionId);
    }

    [Fact]
    public async Task BrigadeDetailReturnsExistingRecordAndNotFoundForMissingId()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<OrganizationContext>().UseSqlite(connection).Options;
        await using var context = new OrganizationContext(options);
        await context.Database.EnsureCreatedAsync();
        var brigade = new Brigade(Guid.NewGuid(), "CREW-1", "Landscape crew", "Planting", "");
        context.Brigades.Add(brigade);
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();
        var repository = new BrigadeRepository(context);
        var handler = new GetBrigadeByIdQueryHandler(repository);
        Assert.Equal(brigade.Id, (await handler.Handle(new GetBrigadeByIdQuery(brigade.Id), CancellationToken.None))!.Id);
        Assert.Null(await handler.Handle(new GetBrigadeByIdQuery(Guid.NewGuid()), CancellationToken.None));

        var services = new ServiceCollection();
        services.AddMediatR(config => config.RegisterServicesFromAssemblyContaining<GetBrigadeByIdQuery>());
        services.AddSingleton<IBrigadeRepository>(repository);
        await using var provider = services.BuildServiceProvider();
        var controller = new BrigadesController(provider.GetRequiredService<IMediator>());
        Assert.IsType<OkObjectResult>((await controller.GetById(brigade.Id, CancellationToken.None)).Result);
        Assert.IsType<NotFoundResult>((await controller.GetById(Guid.NewGuid(), CancellationToken.None)).Result);
    }

    [Fact]
    public async Task StalePositionEditCannotUndoDeactivation()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<OrganizationContext>().UseSqlite(connection).Options;
        await using var context = new OrganizationContext(options);
        await context.Database.EnsureCreatedAsync();
        var position = new Position(Guid.NewGuid(), "DESIGN", "Designer", "", 1);
        context.Positions.Add(position);
        await context.SaveChangesAsync();
        var originalVersion = position.CreatedDate;
        Assert.Equal(0L, originalVersion.Ticks % 10);
        context.ChangeTracker.Clear();
        var handler = new UpdatePositionCommandHandler(new RepositoryBase<Position>(context));
        var deactivated = await handler.Handle(new UpdatePositionCommand(position.Id, "DESIGN", "Designer", "", 1, false, originalVersion), CancellationToken.None);
        Assert.NotNull(deactivated);
        Assert.NotNull(deactivated!.LastModifiedDate);
        Assert.Equal(0L, deactivated.LastModifiedDate!.Value.Ticks % 10);
        Assert.True(deactivated.LastModifiedDate.Value > originalVersion);
        context.ChangeTracker.Clear();
        await Assert.ThrowsAsync<InvalidOperationException>(() => handler.Handle(
            new UpdatePositionCommand(position.Id, "DESIGN", "Changed title", "", 1, true, originalVersion), CancellationToken.None));
        Assert.False((await context.Positions.AsNoTracking().SingleAsync()).IsActive);
    }

    [Fact]
    public async Task EmployeeAndPositionDetailsReadExistingRecordsAndReturnNullForMissingIds()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<OrganizationContext>().UseSqlite(connection).Options;
        await using var context = new OrganizationContext(options);
        await context.Database.EnsureCreatedAsync();
        var position = new Position(Guid.NewGuid(), "DESIGN", "Designer", "Design work", 10);
        var employee = new Employee(Guid.NewGuid(), "EMP-DETAIL", "Anna", "Green", position.Id,
            new DateOnly(2020, 3, 15), null, "anna@example.test", null);
        context.Positions.Add(position);
        context.Employees.Add(employee);
        await context.SaveChangesAsync();
        position.SetActive(false);
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();

        var positions = new GetPositionByIdQueryHandler(new RepositoryBase<Position>(context));
        var employees = new GetEmployeeByIdQueryHandler(new RepositoryBase<Employee>(context));
        var savedPosition = await positions.Handle(new GetPositionByIdQuery(position.Id), CancellationToken.None);
        var savedEmployee = await employees.Handle(new GetEmployeeByIdQuery(employee.Id), CancellationToken.None);
        Assert.NotNull(savedPosition);
        Assert.Equal("Designer", savedPosition!.Title);
        Assert.False(savedPosition.IsActive);
        Assert.NotNull(savedEmployee);
        Assert.Equal("EMP-DETAIL", savedEmployee!.EmployeeNumber);
        Assert.Equal(position.Id, savedEmployee.PositionId);
        Assert.Equal(new DateOnly(2020, 3, 15), savedEmployee.HireDate);
        Assert.Null(await positions.Handle(new GetPositionByIdQuery(Guid.NewGuid()), CancellationToken.None));
        Assert.Null(await employees.Handle(new GetEmployeeByIdQuery(Guid.NewGuid()), CancellationToken.None));

        // Invoke the actual controller actions with registered handlers and the same database.
        var services = new ServiceCollection();
        services.AddMediatR(config => config.RegisterServicesFromAssemblyContaining<GetEmployeeByIdQuery>());
        services.AddSingleton<IRepositoryBase<Employee>>(new RepositoryBase<Employee>(context));
        services.AddSingleton<IRepositoryBase<Position>>(new RepositoryBase<Position>(context));
        await using var provider = services.BuildServiceProvider();
        var mediator = provider.GetRequiredService<IMediator>();
        var employeeController = new EmployeesController(mediator);
        var positionController = new PositionsController(mediator);
        Assert.IsType<NotFoundResult>((await employeeController.GetById(Guid.NewGuid(), CancellationToken.None)).Result);
        Assert.IsType<NotFoundResult>((await positionController.GetById(Guid.NewGuid(), CancellationToken.None)).Result);
        Assert.IsType<OkObjectResult>((await employeeController.GetById(employee.Id, CancellationToken.None)).Result);
        Assert.IsType<OkObjectResult>((await positionController.GetById(position.Id, CancellationToken.None)).Result);
    }
}
