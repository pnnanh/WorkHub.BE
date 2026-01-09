using FluentValidation;

namespace Notifications.Application.Commands.MarkAllAsRead;

public sealed class MarkAllAsReadCommandValidator : AbstractValidator<MarkAllAsReadCommand>
{
    public MarkAllAsReadCommandValidator()
    {
        // No validation needed - uses current user from context
    }
}
