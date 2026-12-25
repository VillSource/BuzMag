using FSH.Framework.Shared.Constants;

namespace Villsource.BuzMag.MasterData.Contracts.Authorization;

public static class MasterDataPermissions
{
    public static class Currencies
    {
        public const string Resource = "MasterData.Currencies";
        public const string View = $"Permissions.{Resource}.View";
    }

    public static class ExchangeRates
    {
        public const string Resource = "MasterData.ExchangeRates";
        public const string View = $"Permissions.{Resource}.View";
        public const string Create = $"Permissions.{Resource}.Create";
        public const string Update = $"Permissions.{Resource}.Update";
        public const string Activate = $"Permissions.{Resource}.Activate";
        public const string Delete = $"Permissions.{Resource}.Delete";
    }

    public static class Countries
    {
        public const string Resource = "MasterData.Countries";
        public const string View = $"Permissions.{Resource}.View";
    }

    public static class Regions
    {
        public const string Resource = "MasterData.Regions";
        public const string View = $"Permissions.{Resource}.View";
        public const string Create = $"Permissions.{Resource}.Create";
        public const string Update = $"Permissions.{Resource}.Update";
        public const string Activate = $"Permissions.{Resource}.Activate";
        public const string Delete = $"Permissions.{Resource}.Delete";
    }

    public static class Languages
    {
        public const string Resource = "MasterData.Languages";
        public const string View = $"Permissions.{Resource}.View";
    }

    public static class TimeZones
    {
        public const string Resource = "MasterData.TimeZones";
        public const string View = $"Permissions.{Resource}.View";
    }

    public static class DocumentTypes
    {
        public const string Resource = "MasterData.DocumentTypes";
        public const string View = $"Permissions.{Resource}.View";
    }

    public static class UnitsOfMeasure
    {
        public const string Resource = "MasterData.UnitsOfMeasure";
        public const string View = $"Permissions.{Resource}.View";
        public const string Create = $"Permissions.{Resource}.Create";
        public const string Update = $"Permissions.{Resource}.Update";
        public const string Activate = $"Permissions.{Resource}.Activate";
        public const string Delete = $"Permissions.{Resource}.Delete";
    }

    public static class TaxCodes
    {
        public const string Resource = "MasterData.TaxCodes";
        public const string View = $"Permissions.{Resource}.View";
        public const string Create = $"Permissions.{Resource}.Create";
        public const string Update = $"Permissions.{Resource}.Update";
        public const string Activate = $"Permissions.{Resource}.Activate";
        public const string Delete = $"Permissions.{Resource}.Delete";
    }

    public static class PaymentTerms
    {
        public const string Resource = "MasterData.PaymentTerms";
        public const string View = $"Permissions.{Resource}.View";
        public const string Create = $"Permissions.{Resource}.Create";
        public const string Update = $"Permissions.{Resource}.Update";
        public const string Activate = $"Permissions.{Resource}.Activate";
        public const string Delete = $"Permissions.{Resource}.Delete";
    }

    public static class PaymentMethods
    {
        public const string Resource = "MasterData.PaymentMethods";
        public const string View = $"Permissions.{Resource}.View";
        public const string Create = $"Permissions.{Resource}.Create";
        public const string Update = $"Permissions.{Resource}.Update";
        public const string Activate = $"Permissions.{Resource}.Activate";
        public const string Delete = $"Permissions.{Resource}.Delete";
    }

    public static class NumberSequences
    {
        public const string Resource = "MasterData.NumberSequences";
        public const string View = $"Permissions.{Resource}.View";
        public const string Create = $"Permissions.{Resource}.Create";
        public const string Update = $"Permissions.{Resource}.Update";
        public const string Activate = $"Permissions.{Resource}.Activate";
        public const string Delete = $"Permissions.{Resource}.Delete";
        public const string ManageCounters = $"Permissions.{Resource}.ManageCounters";
    }

    public static class HolidayCalendars
    {
        public const string Resource = "MasterData.HolidayCalendars";
        public const string View = $"Permissions.{Resource}.View";
        public const string Create = $"Permissions.{Resource}.Create";
        public const string Update = $"Permissions.{Resource}.Update";
        public const string Activate = $"Permissions.{Resource}.Activate";
        public const string Delete = $"Permissions.{Resource}.Delete";
    }

    public static class Admin
    {
        public const string Resource = "MasterData.Admin";
        public const string SeedDefaults = $"Permissions.{Resource}.SeedDefaults";
    }

    public static IReadOnlyList<FshPermission> All { get; } =
    [
        new("View Currencies", ActionConstants.View, Currencies.Resource, IsBasic: true),

        new("View Exchange Rates", ActionConstants.View, ExchangeRates.Resource, IsBasic: true),
        new("Create Exchange Rates", ActionConstants.Create, ExchangeRates.Resource),
        new("Update Exchange Rates", ActionConstants.Update, ExchangeRates.Resource),
        new("Activate Exchange Rates", "Activate", ExchangeRates.Resource),
        new("Delete Exchange Rates", ActionConstants.Delete, ExchangeRates.Resource),

        new("View Countries", ActionConstants.View, Countries.Resource, IsBasic: true),

        new("View Regions", ActionConstants.View, Regions.Resource, IsBasic: true),
        new("Create Regions", ActionConstants.Create, Regions.Resource),
        new("Update Regions", ActionConstants.Update, Regions.Resource),
        new("Activate Regions", "Activate", Regions.Resource),
        new("Delete Regions", ActionConstants.Delete, Regions.Resource),

        new("View Languages", ActionConstants.View, Languages.Resource, IsBasic: true),

        new("View Time Zones", ActionConstants.View, TimeZones.Resource, IsBasic: true),

        new("View Document Types", ActionConstants.View, DocumentTypes.Resource, IsBasic: true),

        new("View Units Of Measure", ActionConstants.View, UnitsOfMeasure.Resource, IsBasic: true),
        new("Create Units Of Measure", ActionConstants.Create, UnitsOfMeasure.Resource),
        new("Update Units Of Measure", ActionConstants.Update, UnitsOfMeasure.Resource),
        new("Activate Units Of Measure", "Activate", UnitsOfMeasure.Resource),
        new("Delete Units Of Measure", ActionConstants.Delete, UnitsOfMeasure.Resource),

        new("View Tax Codes", ActionConstants.View, TaxCodes.Resource, IsBasic: true),
        new("Create Tax Codes", ActionConstants.Create, TaxCodes.Resource),
        new("Update Tax Codes", ActionConstants.Update, TaxCodes.Resource),
        new("Activate Tax Codes", "Activate", TaxCodes.Resource),
        new("Delete Tax Codes", ActionConstants.Delete, TaxCodes.Resource),

        new("View Payment Terms", ActionConstants.View, PaymentTerms.Resource, IsBasic: true),
        new("Create Payment Terms", ActionConstants.Create, PaymentTerms.Resource),
        new("Update Payment Terms", ActionConstants.Update, PaymentTerms.Resource),
        new("Activate Payment Terms", "Activate", PaymentTerms.Resource),
        new("Delete Payment Terms", ActionConstants.Delete, PaymentTerms.Resource),

        new("View Payment Methods", ActionConstants.View, PaymentMethods.Resource, IsBasic: true),
        new("Create Payment Methods", ActionConstants.Create, PaymentMethods.Resource),
        new("Update Payment Methods", ActionConstants.Update, PaymentMethods.Resource),
        new("Activate Payment Methods", "Activate", PaymentMethods.Resource),
        new("Delete Payment Methods", ActionConstants.Delete, PaymentMethods.Resource),

        new("View Number Sequences", ActionConstants.View, NumberSequences.Resource, IsBasic: true),
        new("Create Number Sequences", ActionConstants.Create, NumberSequences.Resource),
        new("Update Number Sequences", ActionConstants.Update, NumberSequences.Resource),
        new("Activate Number Sequences", "Activate", NumberSequences.Resource),
        new("Delete Number Sequences", ActionConstants.Delete, NumberSequences.Resource),
        new("Manage Sequence Counters", "ManageCounters", NumberSequences.Resource),

        new("View Holiday Calendars", ActionConstants.View, HolidayCalendars.Resource, IsBasic: true),
        new("Create Holiday Calendars", ActionConstants.Create, HolidayCalendars.Resource),
        new("Update Holiday Calendars", ActionConstants.Update, HolidayCalendars.Resource),
        new("Activate Holiday Calendars", "Activate", HolidayCalendars.Resource),
        new("Delete Holiday Calendars", ActionConstants.Delete, HolidayCalendars.Resource),

        new("Seed Master Data Defaults", "SeedDefaults", Admin.Resource)
    ];
}
