using System.Collections.Generic;

namespace Chat.API.Request;

public sealed record SendMessageRequest(
    string Content,
    List<string>? AttachmentUrls);
