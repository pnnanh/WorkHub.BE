using SharedKernel.Domain.Enums;

namespace Chat.API.Requests;

public sealed record ChangeMemberRoleRequest(RoomMemberRole NewRole);
