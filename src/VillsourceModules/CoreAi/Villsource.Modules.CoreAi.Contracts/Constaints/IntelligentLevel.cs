using Thinktecture;

namespace Villsource.Modules.CoreAi.Contracts.Constaints;

[SmartEnum<string>]
public sealed partial class IntelligentLevel
{
    public static readonly IntelligentLevel Normal     = new("NORMAL");
    public static readonly IntelligentLevel Analysis   = new("ANALYSIS");
    public static readonly IntelligentLevel Specialist = new("SPECIALIST");
}