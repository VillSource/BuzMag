using System.Runtime.CompilerServices;
using FSH.Framework.Web.Modules;
using Villsource.BuzMag.TimeAttendance;

[assembly: FshModule(typeof(TimeAttendanceModule), 2100)]
[assembly: InternalsVisibleTo("Villsource.BuzMag.TimeAttendance.Tests")]
