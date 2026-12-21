using System.Runtime.CompilerServices;
using FSH.Framework.Web.Modules;
using Villsource.FSH.Modules.People;

[assembly: FshModule(typeof(PeopleModule), 2050)]
[assembly: InternalsVisibleTo("Villsource.FSH.Modules.People.Tests")]
