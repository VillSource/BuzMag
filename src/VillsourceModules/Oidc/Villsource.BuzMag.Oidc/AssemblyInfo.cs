using System.Runtime.CompilerServices;
using FSH.Framework.Web.Modules;
using Villsource.BuzMag.Oidc;

[assembly: FshModule(typeof(OidcModule), 150)]
[assembly: InternalsVisibleTo("Villsource.BuzMag.Oidc.Tests")]