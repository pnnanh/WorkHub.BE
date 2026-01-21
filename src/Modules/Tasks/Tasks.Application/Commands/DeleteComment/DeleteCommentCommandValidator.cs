using FluentValidation;

namespace Tasks.Application.Commands.DeleteComment;

public sealed class DeleteCommentCommandValidator : AbstractValidator<DeleteCommentCommand>
{
    public DeleteCommentCommandValidator()
    {
        RuleFor(c => c.TaskId)
            .NotEmpty()
            .WithMessage("Task ID is required");

        RuleFor(c => c.CommentId)
            .NotEmpty()
            .WithMessage("Comment ID is required");
    }
}
