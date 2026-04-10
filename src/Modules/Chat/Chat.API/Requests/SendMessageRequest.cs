using System.Collections.Generic;

namespace Chat.API.Requests;

public sealed record SendMessageRequest(
    string Content,
    List<string>? AttachmentUrls,
    Guid? ParentMessageId = null);
