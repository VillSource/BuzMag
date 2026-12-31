using Villsource.BuzMag.Approval.Domain.Identifiers;
using Vogen;

namespace Villsource.BuzMag.Approval.Data;

[EfCoreConverter<ApprovalDocumentId>]
[EfCoreConverter<ApprovalStageId>]
[EfCoreConverter<ApprovalReviewId>]
[EfCoreConverter<ApprovalLogId>]
[EfCoreConverter<ApprovalDocumentRefId>]
[EfCoreConverter<ApprovalStageRefId>]
[EfCoreConverter<ApprovalReviewRefId>]
internal static partial class ApprovalVogenEfCoreConverters;
