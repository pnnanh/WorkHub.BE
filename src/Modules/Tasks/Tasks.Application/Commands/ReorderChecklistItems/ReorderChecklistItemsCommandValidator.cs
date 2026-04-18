using FluentValidation;
using SharedKernel.Validation;

namespace Tasks.Application.Commands.ReorderChecklistItems;

public sealed class ReorderChecklistItemsCommandValidator : AbstractValidator<ReorderChecklistItemsCommand>
{
    public ReorderChecklistItemsCommandValidator()
    {
        RuleFor(x => x.TaskId)
            .RuleForGuidId("Task ID");

        RuleFor(x => x.OrderedItemIds)
            .NotEmpty().WithMessage("Ordered item IDs are required")
            .Must(ids => ids.Count <= 200)
            .WithMessage("Cannot reorder more than 200 checklist items");
    }
}
