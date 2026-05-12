using BuildingBlocks.Results;
using Chat.Application.Commands.DeleteRoom;
using Chat.Application.Commands.MuteRoom;
using Chat.Application.Commands.PinMessage;
using Chat.Application.Queries.GetHistory;
using Chat.Application.Queries.GetPinnedMessages;
using EndToEndTests.Testing;
using FluentAssertions;
using System.Net;
using System.Net.Http.Json;
using Tasks.Application.Commands.BulkAssignTask;
using Tasks.Application.Commands.BulkUpdateTaskStatus;
using TaskStatusEnum = SharedKernel.Domain.Enums.TaskStatus;

namespace EndToEndTests;

public class AdvancedFeatureScenarios
{
    [Fact(DisplayName = "E2E-P2-01 Chat workflow supports pin, pinned listing, mute, and delete room")]
    public async Task E2E_P2_01()
    {
        var roomId = Guid.NewGuid();
        var messageId = Guid.NewGuid();
        var mutedUntil = DateTime.UtcNow.AddHours(3);
        var deleted = false;

        await using var factory = new TestWebApplicationFactory(request => request switch
        {
            PinMessageCommand command when command.MessageId == messageId => Result.Success(),
            GetPinnedMessagesQuery query when query.RoomId == roomId => Result<List<MessageDto>>.Success(new List<MessageDto>
            {
                new(messageId, Guid.NewGuid(), Guid.NewGuid(), null, null, "Pinned message", new List<string>(), DateTime.UtcNow, null, false, false, true, null, new List<MessageReactionDto>(), null, 0)
            }),
            MuteRoomCommand command when command.RoomId == roomId && command.MutedUntil == mutedUntil => Result.Success(),
            DeleteRoomCommand command when command.RoomId == roomId => MarkDeleted(),
            _ => Result.Failure(Error.Validation("E2E.Unsupported", "Unsupported command in E2E flow"))
        });

        using var client = factory.CreateClient();

        var pinResponse = await client.PostAsyncCt($"/api/v1/chat/messages/{messageId}/pin", null);
        pinResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var pinnedResponse = await client.GetAsyncCt($"/api/v1/chat/rooms/{roomId}/pinned");
        pinnedResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var pinnedBody = await pinnedResponse.Content.ReadAsStringAsyncCt();
        pinnedBody.Should().Contain(messageId.ToString());

        var muteResponse = await client.PostAsJsonAsyncCt($"/api/v1/chat/rooms/{roomId}/mute", new { mutedUntil });
        muteResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var deleteResponse = await client.DeleteAsyncCt($"/api/v1/chat/rooms/{roomId}");
        deleteResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);
        deleted.Should().BeTrue();

        Result MarkDeleted()
        {
            deleted = true;
            return Result.Success();
        }
    }

    [Fact(DisplayName = "E2E-P2-02 Task workflow supports bulk assign and bulk status updates")]
    public async Task E2E_P2_02()
    {
        var taskIds = new List<Guid> { Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid() };
        var assigneeId = Guid.NewGuid();
        var assigned = false;
        var statusUpdated = false;

        await using var factory = new TestWebApplicationFactory(request => request switch
        {
            BulkAssignTaskCommand command when command.TaskIds.SequenceEqual(taskIds) && command.AssigneeId == assigneeId => MarkAssigned(),
            BulkUpdateTaskStatusCommand command when command.TaskIds.SequenceEqual(taskIds) && command.NewStatus == TaskStatusEnum.InProgress => MarkStatusUpdated(),
            _ => Result.Failure(Error.Validation("E2E.Unsupported", "Unsupported command in E2E flow"))
        });

        using var client = factory.CreateClient();

        var assignResponse = await client.PutAsJsonAsyncCt("/api/v1/tasks/bulk/assign", new { taskIds, assigneeId });
        assignResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var statusResponse = await client.PutAsJsonAsyncCt("/api/v1/tasks/bulk/status", new { taskIds, newStatus = TaskStatusEnum.InProgress });
        statusResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);

        assigned.Should().BeTrue();
        statusUpdated.Should().BeTrue();

        Result MarkAssigned()
        {
            assigned = true;
            return Result.Success();
        }

        Result MarkStatusUpdated()
        {
            statusUpdated = true;
            return Result.Success();
        }
    }
}
