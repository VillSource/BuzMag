using System.Runtime.CompilerServices;
using FSH.Framework.Web.Modules;
using Villsource.BuzMag.Organization;

[assembly: FshModule(typeof(OrganizationModule), 2000)]
[assembly: InternalsVisibleTo("Villsource.BuzMag.Organization.Tests")]
