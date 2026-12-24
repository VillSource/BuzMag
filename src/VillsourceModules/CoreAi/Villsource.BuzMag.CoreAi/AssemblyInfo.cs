using System.Runtime.CompilerServices;
using FSH.Framework.Web.Modules;
using Villsource.BuzMag.CoreAi;

[assembly: FshModule(typeof(CoreAiModule))]
[assembly: InternalsVisibleTo("Villsource.BuzMag.CoreAi.Tests")]