using System.Runtime.CompilerServices;
using FSH.Framework.Web.Modules;
using Villsource.BuzMag.Template;

[assembly: FshModule(typeof(BuzMagTemplateModule))]
[assembly: InternalsVisibleTo("Villsource.BuzMag.Template.Tests")]
