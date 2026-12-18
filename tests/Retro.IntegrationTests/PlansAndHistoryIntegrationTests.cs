using System.Net;
using NUnit.Framework;
using Retro.Application.Retrospectives.Dtos;
using Retro.Application.Workspaces.Dtos;
using Retro.Domain.Workspaces.Enums;

namespace Retro.IntegrationTests;

public class PlansAndHistoryIntegrationTests
{
    [Test]
    public async Task PlansEndpoint_ReturnsConfiguredPlanLimits()
    {
        // Arrange
        using var api = new TestApi();
        var auth = await api.SignInAsync("plans@test.local", "Plans User");

        // Act
        var response = await api.SendAsync<List<PlanLimitDto>>(HttpMethod.Get, "/api/plans", null, auth.Token);

        // Assert
        Assert.That(response.Status, Is.EqualTo(HttpStatusCode.OK), response.Body?.Message);
        Assert.That(response.Body!.Data, Has.Count.EqualTo(2));
        var free = response.Body.Data!.Single(plan => plan.Plan == WorkspacePlan.Free);
        Assert.That(free.MaxMembersPerWorkspace, Is.EqualTo(8));
        Assert.That(free.MaxParticipantsPerRetrospective, Is.EqualTo(8));
        Assert.That(free.AllowsCsvExport, Is.False);
        var pro = response.Body.Data!.Single(plan => plan.Plan == WorkspacePlan.Pro);
        Assert.That(pro.MaxMembersPerWorkspace, Is.Null);
        Assert.That(pro.AllowsCsvExport, Is.True);
    }

    [Test]
    public async Task SessionHistoryEndpoint_ReturnsPagedResponse()
    {
        // Arrange
        using var api = new TestApi();
        var auth = await api.SignInAsync("history@test.local", "History User");
        var workspace = await api.GetFirstWorkspaceAsync(auth.Token);
        var team = await api.CreateTeamAsync(auth.Token, workspace.Id, "History Team");
        var first = await api.CreateRetrospectiveAsync(auth.Token, team.Id, "First session");
        await api.CreateRetrospectiveAsync(auth.Token, team.Id, "Second session");

        // Act
        var response = await api.SendAsync<RetrospectivePageDto>(
            HttpMethod.Get,
            $"/api/teams/{team.Id}/retrospectives?page=1&pageSize=1",
            null,
            auth.Token);
        var filtered = await api.SendAsync<RetrospectivePageDto>(
            HttpMethod.Get,
            $"/api/teams/{team.Id}/retrospectives?page=1&pageSize=10&search=Second&status=Draft&from=2000-01-01&to=2100-01-01",
            null,
            auth.Token);

        // Assert
        Assert.That(response.Status, Is.EqualTo(HttpStatusCode.OK), response.Body?.Message);
        var page = response.Body!.Data!;
        Assert.That(page.Items, Has.Count.EqualTo(1));
        Assert.That(page.Page, Is.EqualTo(1));
        Assert.That(page.PageSize, Is.EqualTo(1));
        Assert.That(page.TotalCount, Is.EqualTo(2));
        Assert.That(page.TotalPages, Is.EqualTo(2));
        Assert.That(page.HasPreviousPage, Is.False);
        Assert.That(page.HasNextPage, Is.True);
        Assert.That(page.Items[0].Title, Is.Not.EqualTo(first.Title));
        Assert.That(filtered.Status, Is.EqualTo(HttpStatusCode.OK), filtered.Body?.Message);
        Assert.That(filtered.Body!.Data!.Items.Select(r => r.Title), Is.EqualTo(new[] { "Second session" }));
        Assert.That(filtered.Body.Data.TotalCount, Is.EqualTo(1));
    }
}
