using System.Runtime.CompilerServices;
using FSH.Framework.Web.Modules;
using Villsource.FSH.Modules.Employees;

[assembly: FshModule(typeof(EmployeesModule), 2100)]
[assembly: InternalsVisibleTo("Villsource.FSH.Modules.Employees.Tests")]
