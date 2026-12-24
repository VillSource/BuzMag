using Riok.Mapperly.Abstractions;
using Villsource.FSH.Modules.People.Contracts.v1.Transactions;
using Villsource.FSH.Modules.People.Domain.Transactions;

namespace Villsource.FSH.Modules.People.Features.v1.Transactions.Mappers;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
internal static partial class WorkforceTransactionMapper
{
    internal static partial WorkforceTransactionDetailDto ToDetailDto(this WorkforceTransaction transaction);

    internal static partial WorkforceTransactionSummaryDto ToSummaryDto(this WorkforceTransaction transaction);
}
