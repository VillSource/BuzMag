using FluentValidation;
using FSH.Framework.Web.Validation;
using Villsource.BuzMag.Workflows.Contracts.v1.Tasks;

namespace Villsource.BuzMag.Workflows.Features.v1.Tasks.Queries;

public sealed class ListTasksQueryValidator : AbstractValidator<ListTasksQuery>
{
    public ListTasksQueryValidator()
    {
        Include(new PagedQueryValidator<ListTasksQuery>());
        RuleFor(q => q.PageNumber).LessThanOrEqualTo(int.MaxValue / 100);
        RuleFor(q => q.Status).Must(s => s is null || ListTasksQuery.AllowedStatuses.Contains(s, StringComparer.Ordinal));
    }
}
