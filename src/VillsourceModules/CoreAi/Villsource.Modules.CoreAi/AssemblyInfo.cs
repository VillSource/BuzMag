using System.Runtime.CompilerServices;
using FSH.Framework.Web.Modules;
using Villsource.Modules.CoreAi;

[assembly: FshModule(typeof(CoreAiModule))]
[assembly: InternalsVisibleTo("CoreAi.Tests")]