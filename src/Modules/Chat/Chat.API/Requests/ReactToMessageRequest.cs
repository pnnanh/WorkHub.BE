using SharedKernel.Domain.Enums;

namespace Chat.API.Requests;

public sealed record ReactToMessageRequest(Reaction Reaction);
