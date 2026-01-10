using SharedKernel.Domain.Enums;

namespace Chat.API.Request;

public sealed record ReactToMessageRequest(Reaction Reaction);
