using FluentValidation;

namespace Tasks.Application.Commands.UpdateComment;

public sealed class UpdateCommentCommandValidator : AbstractValidator<UpdateCommentCommand>
{
    public UpdateCommentCommandValidator()
    {
        RuleFor(c => c.TaskId)
            .NotEmpty()
            .WithMessage("Task ID is required");

        RuleFor(c => c.CommentId)
            .NotEmpty()
            .WithMessage("Comment ID is required");

        RuleFor(c => c.Content)
            .NotEmpty()
            .WithMessage("Comment content is required")
            .MaximumLength(2000)
            .WithMessage("Comment cannot exceed 2000 characters");
    }
}
