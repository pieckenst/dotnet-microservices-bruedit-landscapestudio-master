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
