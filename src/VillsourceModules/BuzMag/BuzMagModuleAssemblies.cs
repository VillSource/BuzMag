using System.Reflection;
using Villsource.BuzMag.Organization;
using Villsource.BuzMag.Organization.Contracts;
using Villsource.BuzMag.People;
using Villsource.BuzMag.People.Contracts;

namespace BuzMag;

public static class BuzMagModuleAssemblies
{
    public static IReadOnlyCollection<Type> RuntimeType { get; } =
    [
        typeof(OrganizationModule),
        typeof(PeopleModule)
    ];

    public static IReadOnlyCollection<Type> ContractType { get; } =
    [
        typeof(OrganizationContractsMarker),
        typeof(PeopleContractsMarker)
    ];

    public static IReadOnlyCollection<Assembly> RuntimeAssemblies { get; } =
        [.. RuntimeType.Select(t => t.Assembly)];

    public static IReadOnlyCollection<Assembly> ContractAssemblies { get; } =
        [.. ContractType.Select(t => t.Assembly)];
}