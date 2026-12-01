using Project.Application.Features.Projects;
using Shared.Common.Exceptions;
using Shared.Common.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Project.Domain.Entities;
using Project.Infrastructure.Persistence;
using Shared.Common.Outbox;
using Xunit;

namespace Project.Tests;

public sealed class ProjectPersistenceTests
{
    [Fact]
    public async Task ProjectContextPersistsOutboxMessagesAndSchemaUpgradeIsIdempotent()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ProjectContext>().UseSqlite(connection).Options;
        await using var context = new ProjectContext(options);
        await context.Database.EnsureCreatedAsync();

        await context.Database.EnsureIntegrationOutboxSchemaAsync();
        await context.Database.EnsureIntegrationOutboxSchemaAsync();

        var message = new IntegrationOutboxMessage(
            "EventBus.Messages.Events.AuditEvent",
            "{\"action\":\"Project.Created\"}",
            DateTime.UtcNow);
        context.Set<IntegrationOutboxMessage>().Add(message);
        await context.SaveChangesAsync();

        var stored = await context.Set<IntegrationOutboxMessage>().SingleAsync();
        Assert.Equal(message.Id, stored.Id);
        Assert.Equal(message.MessageType, stored.MessageType);
        Assert.Contains("Project.Created", stored.Payload);
        Assert.Equal(1L, stored.Version);
    }

    [Fact]
    public async Task ProjectContextPersistsClientPlotAndTheirProjectReferences()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ProjectContext>().UseSqlite(connection).Options;
        await using var context = new ProjectContext(options);
        await context.Database.EnsureCreatedAsync();

        var client = new Client(Guid.NewGuid(), "North Garden Ltd", "office@example.test", "+375290000000", "Minsk");
        var plot = new LandPlot(Guid.NewGuid(), "Demo parcel", "Minsk, Belarus", 525.5m);
        context.Clients.Add(client);
        context.LandPlots.Add(plot);
        await context.SaveChangesAsync();

        var project = new LandscapeProject(Guid.NewGuid(), "pr-001", "Demo garden", client.Id, plot.Id,
            "Integration test project");
        context.Projects.Add(project);
        await context.SaveChangesAsync();

        var saved = await context.Projects.AsNoTracking().SingleAsync();
        Assert.Equal("PR-001", saved.ProjectNumber);
        Assert.Equal(client.Id, saved.ClientId);
        Assert.Equal(plot.Id, saved.LandPlotId);
        Assert.NotEqual(default, saved.CreatedDate);
    }

    [Fact]
    public async Task ArchivedProjectReferencesCanBeRetainedButNotNewlyAssigned()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ProjectContext>().UseSqlite(connection).Options;
        await using var context = new ProjectContext(options);
        await context.Database.EnsureCreatedAsync();

        var client = new Client(Guid.NewGuid(), "Original client", null, null, null);
        var otherClient = new Client(Guid.NewGuid(), "Other archived client", null, null, null);
        var plot = new LandPlot(Guid.NewGuid(), "Original plot", "Original address", 100m);
        var otherPlot = new LandPlot(Guid.NewGuid(), "Other archived plot", "Other address", 200m);
        var project = new LandscapeProject(Guid.NewGuid(), "ARCH-001", "Original project", client.Id, plot.Id, "");
        client.Archive();
        otherClient.Archive();
        plot.Archive();
        otherPlot.Archive();
        context.Clients.AddRange(client, otherClient);
        context.LandPlots.AddRange(plot, otherPlot);
        context.Projects.Add(project);
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();

        var handler = new UpdateProjectCommandHandler(new RepositoryBase<LandscapeProject>(context),
            new RepositoryBase<Client>(context), new RepositoryBase<LandPlot>(context));
        var command = new UpdateProjectCommand(project.Id, project.ProjectNumber, "Updated project",
            client.Id, plot.Id, "", null, null);
        var updated = await handler.Handle(command, CancellationToken.None);
        Assert.NotNull(updated);
        Assert.Equal("Updated project", updated!.Name);
        Assert.Equal(client.Id, updated.ClientId);
        Assert.Equal(plot.Id, updated.LandPlotId);
        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(command with { ClientId = otherClient.Id }, CancellationToken.None));
        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(command with { LandPlotId = otherPlot.Id }, CancellationToken.None));
        context.ChangeTracker.Clear();
        var saved = await context.Projects.AsNoTracking().SingleAsync();
        Assert.Equal(client.Id, saved.ClientId);
        Assert.Equal(plot.Id, saved.LandPlotId);
    }
}
