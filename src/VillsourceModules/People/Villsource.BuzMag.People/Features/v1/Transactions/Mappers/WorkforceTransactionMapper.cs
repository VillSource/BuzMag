using Riok.Mapperly.Abstractions;
using Villsource.BuzMag.People.Contracts.v1.Transactions;
using Villsource.BuzMag.People.Domain.Transactions;

namespace Villsource.BuzMag.People.Features.v1.Transactions.Mappers;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
internal static partial class WorkforceTransactionMapper
{
    internal static partial WorkforceTransactionDetailDto ToDetailDto(this WorkforceTransaction transaction);

    internal static partial WorkforceTransactionSummaryDto ToSummaryDto(this WorkforceTransaction transaction);
}
