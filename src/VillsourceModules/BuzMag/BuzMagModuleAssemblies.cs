using System.Reflection;
using Villsource.BuzMag.Organization;
using Villsource.BuzMag.Organization.Contracts;
using Villsource.BuzMag.People;
using Villsource.BuzMag.People.Contracts;
using Villsource.BuzMag.Leave;
using Villsource.BuzMag.Leave.Contracts;
using Villsource.BuzMag.TimeAttendance;
using Villsource.BuzMag.TimeAttendance.Contracts;

namespace BuzMag;

public static class BuzMagModuleAssemblies
{
    public static IReadOnlyCollection<Type> RuntimeType { get; } =
    [
        typeof(OrganizationModule),
        typeof(PeopleModule),
        typeof(TimeAttendanceModule),
        typeof(LeaveModule)
    ];

    public static IReadOnlyCollection<Type> ContractType { get; } =
    [
        typeof(OrganizationContractsMarker),
        typeof(PeopleContractsMarker),
        typeof(TimeAttendanceContractsMarker),
        typeof(LeaveContractsMarker)
    ];

    public static IReadOnlyCollection<Assembly> RuntimeAssemblies { get; } =
        [.. RuntimeType.Select(t => t.Assembly)];

    public static IReadOnlyCollection<Assembly> ContractAssemblies { get; } =
        [.. ContractType.Select(t => t.Assembly)];
}