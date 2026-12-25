using Finbuckle.MultiTenant.Abstractions;
using FSH.Framework.Shared.Multitenancy;
using Microsoft.Extensions.Caching.Hybrid;

namespace Villsource.BuzMag.MasterData.Features.v1.Holidays;

internal static class HolidayCacheKeys
{
    internal static string CalendarTag(string tenantId, Guid holidayCalendarId) =>
        $"md:holidays:cal:{tenantId}:{holidayCalendarId}";

    internal static string RangeKey(string tenantId, Guid holidayCalendarId, DateOnly fromDate, DateOnly toDate) =>
        $"md:holidays:{tenantId}:{holidayCalendarId}:{fromDate:O}:{toDate:O}";

    internal static string ResolveTenantId(IMultiTenantContextAccessor<AppTenantInfo>? tenantAccessor) =>
        tenantAccessor?.MultiTenantContext?.TenantInfo?.Id ?? "default";

    internal static async ValueTask InvalidateCalendarAsync(
        HybridCache? cache,
        IMultiTenantContextAccessor<AppTenantInfo>? tenantAccessor,
        Guid holidayCalendarId,
        CancellationToken cancellationToken)
    {
        if (cache is not null)
        {
            string tenantId = ResolveTenantId(tenantAccessor);
            await cache.RemoveByTagAsync(CalendarTag(tenantId, holidayCalendarId), cancellationToken).ConfigureAwait(false);
        }
    }
}
