using System.Runtime.CompilerServices;
using FSH.Framework.Web.Modules;
using Villsource.BuzMag.MasterData;

[assembly: FshModule(typeof(MasterDataModule), 1900)]
[assembly: InternalsVisibleTo("Villsource.BuzMag.MasterData.Tests")]
