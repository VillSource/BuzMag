using System.Runtime.CompilerServices;
using FSH.Framework.Web.Modules;
using Villsource.BuzMag.People;

[assembly: FshModule(typeof(PeopleModule), 2050)]
[assembly: InternalsVisibleTo("Villsource.BuzMag.People.Tests")]
