using System.Net;
using NUnit.Framework;
using Retro.Application.Feedback.Dtos;
using Retro.Application.Retrospectives.Dtos;
using Retro.Application.Workspaces.Dtos;
using Retro.Domain.Workspaces.Enums;

namespace Retro.IntegrationTests;

public class CustomColumnsIntegrationTests
{
    [Test]
    public async Task CustomColumns_RequireProAndSupportCreateRenameReorderAndDeleteFlow()
    {
        // Arrange
        using var api = new TestApi();
        var facilitator = await api.SignInAsync("columns-fac@test.local", "Facilitator");
        var workspace = await api.GetFirstWorkspaceAsync(facilitator.Token);
        var team = await api.CreateTeamAsync(facilitator.Token, workspace.Id, "Columns Team");
        var retrospective = await api.CreateRetrospectiveAsync(facilitator.Token, team.Id, "Columns Retro");
        var facilitatorJoin = await api.JoinFacilitatorAsync(facilitator.Token, retrospective.Id);
        var detail = await api.SendAsync<RetrospectiveDetailDto>(
            HttpMethod.Get,
            $"/api/retrospectives/{retrospective.Id}",
            null,
            facilitatorJoin.Token);
        var defaultColumns = detail.Body!.Data!.Columns;

        // Act
        var freeCreate = await api.SendAsync<RetrospectiveColumnDto>(
            HttpMethod.Post,
            $"/api/retrospectives/{retrospective.Id}/columns",
            new CreateColumnRequest { Title = "Highlights" },
            facilitatorJoin.Token);
        var upgrade = await api.SendAsync<WorkspaceDto>(
            HttpMethod.Put,
            $"/api/workspaces/{workspace.Id}/plan",
            new UpdateWorkspacePlanRequest { Plan = WorkspacePlan.Pro },
            facilitator.Token);
        var create = await api.SendAsync<RetrospectiveColumnDto>(
            HttpMethod.Post,
            $"/api/retrospectives/{retrospective.Id}/columns",
            new CreateColumnRequest { Title = "  Highlights  " },
            facilitatorJoin.Token);
        var createdColumn = create.Body!.Data!;
        var rename = await api.SendAsync<RetrospectiveColumnDto>(
            HttpMethod.Put,
            $"/api/columns/{createdColumn.Id}",
            new UpdateColumnRequest { Title = "Shout-outs" },
            facilitatorJoin.Token);
        var reorderedIds = new List<Guid> { createdColumn.Id };
        reorderedIds.AddRange(defaultColumns.Select(c => c.Id));
        var reorder = await api.SendAsync<List<RetrospectiveColumnDto>>(
            HttpMethod.Put,
            $"/api/retrospectives/{retrospective.Id}/columns/order",
            new ReorderColumnsRequest { ColumnIds = reorderedIds },
            facilitatorJoin.Token);
        var start = await api.SendAsync<RetrospectiveDto>(
            HttpMethod.Post,
            $"/api/retrospectives/{retrospective.Id}/start",
            null,
            facilitatorJoin.Token);
        var feedback = await api.SendAsync<FeedbackDto>(
            HttpMethod.Post,
            $"/api/retrospectives/{retrospective.Id}/feedback",
            new CreateFeedbackRequest { Content = "Great effort", ColumnId = createdColumn.Id },
            facilitatorJoin.Token);
        var deleteWithCard = await api.SendAsync<bool>(
            HttpMethod.Delete,
            $"/api/columns/{createdColumn.Id}",
            null,
            facilitatorJoin.Token);
        var discuss = await api.SendAsync<RetrospectiveDto>(
            HttpMethod.Post,
            $"/api/retrospectives/{retrospective.Id}/discuss",
            null,
            facilitatorJoin.Token);
        var move = await api.SendAsync<FeedbackDto>(
            HttpMethod.Post,
            $"/api/feedback/{feedback.Body!.Data!.Id}/move",
            new MoveFeedbackRequest { ColumnId = defaultColumns[0].Id },
            facilitatorJoin.Token);
        var delete = await api.SendAsync<bool>(
            HttpMethod.Delete,
            $"/api/columns/{createdColumn.Id}",
            null,
            facilitatorJoin.Token);

        // Assert
        Assert.That(freeCreate.Status, Is.EqualTo(HttpStatusCode.Forbidden));
        Assert.That(upgrade.Status, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(create.Status, Is.EqualTo(HttpStatusCode.Created));
        Assert.That(createdColumn.Title, Is.EqualTo("Highlights"));
        Assert.That(createdColumn.Position, Is.EqualTo(3));
        Assert.That(rename.Status, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(rename.Body!.Data!.Title, Is.EqualTo("Shout-outs"));
        Assert.That(reorder.Status, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(reorder.Body!.Data!.Select(c => c.Id), Is.EqualTo(reorderedIds));
        Assert.That(reorder.Body.Data!.Select(c => c.Position), Is.EqualTo(new[] { 0, 1, 2, 3 }));
        Assert.That(start.Status, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(feedback.Status, Is.EqualTo(HttpStatusCode.Created));
        Assert.That(deleteWithCard.Status, Is.EqualTo(HttpStatusCode.Conflict));
        Assert.That(deleteWithCard.Body!.Message, Does.Contain("Move them manually"));
        Assert.That(discuss.Status, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(move.Status, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(move.Body!.Data!.ColumnId, Is.EqualTo(defaultColumns[0].Id));
        Assert.That(delete.Status, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(delete.Body!.Data, Is.True);
    }
}
