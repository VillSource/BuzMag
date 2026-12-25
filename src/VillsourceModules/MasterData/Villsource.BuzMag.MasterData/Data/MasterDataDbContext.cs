using Finbuckle.MultiTenant.Abstractions;
using FSH.Framework.Persistence.Context;
using FSH.Framework.Shared.Multitenancy;
using FSH.Framework.Shared.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Villsource.BuzMag.MasterData.Domain.Currencies;
using Villsource.BuzMag.MasterData.Domain.ExchangeRates;
using Villsource.BuzMag.MasterData.Domain.Geography;
using Villsource.BuzMag.MasterData.Domain.Holidays;
using Villsource.BuzMag.MasterData.Domain.Languages;
using Villsource.BuzMag.MasterData.Domain.NumberSequences;
using Villsource.BuzMag.MasterData.Domain.PaymentMethods;
using Villsource.BuzMag.MasterData.Domain.PaymentTerms;
using Villsource.BuzMag.MasterData.Domain.TaxCodes;
using Villsource.BuzMag.MasterData.Domain.TimeZones;
using Villsource.BuzMag.MasterData.Domain.UnitsOfMeasure;

namespace Villsource.BuzMag.MasterData.Data;

public sealed class MasterDataDbContext(
    IMultiTenantContextAccessor<AppTenantInfo> multiTenantContextAccessor,
    DbContextOptions<MasterDataDbContext> options,
    IOptions<DatabaseOptions> settings,
    IHostEnvironment environment)
    : BaseDbContext(multiTenantContextAccessor, options, settings, environment)
{
    public const string Schema = "masterdata";

    public DbSet<Currency> Currencies => Set<Currency>();
    public DbSet<ExchangeRate> ExchangeRates => Set<ExchangeRate>();
    public DbSet<Country> Countries => Set<Country>();
    public DbSet<Region> Regions => Set<Region>();
    public DbSet<Language> Languages => Set<Language>();
    public DbSet<IsoTimeZone> TimeZones => Set<IsoTimeZone>();
    public DbSet<UnitOfMeasure> UnitsOfMeasure => Set<UnitOfMeasure>();
    public DbSet<UnitOfMeasureConversion> UomConversions => Set<UnitOfMeasureConversion>();
    public DbSet<TaxCode> TaxCodes => Set<TaxCode>();
    public DbSet<PaymentTerm> PaymentTerms => Set<PaymentTerm>();
    public DbSet<PaymentMethod> PaymentMethods => Set<PaymentMethod>();
    public DbSet<NumberSequenceRule> NumberSequenceRules => Set<NumberSequenceRule>();
    public DbSet<NumberSequenceCounter> NumberSequenceCounters => Set<NumberSequenceCounter>();
    public DbSet<HolidayCalendar> HolidayCalendars => Set<HolidayCalendar>();
    public DbSet<HolidayEntry> HolidayEntries => Set<HolidayEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(MasterDataDbContext).Assembly);
        // base.OnModelCreating MUST run last so BaseDbContext auto-applies tenant isolation + soft-delete filters.
        base.OnModelCreating(modelBuilder);
    }
}
