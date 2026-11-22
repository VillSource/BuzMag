using Thinktecture;

namespace Villsource.Modules.CoreAi.Contracts.Constaints;

[SmartEnum<string>]
public sealed partial class MessageType
{
    public static readonly MessageType System = new("SYS");
    public static readonly MessageType User = new("USR");
    public static readonly MessageType Assistant = new("AI");
}