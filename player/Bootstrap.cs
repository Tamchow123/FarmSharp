using System.Runtime.CompilerServices;

// Prints a signpost if you run this project on its own. The project is here only so your editor
// understands the farm API; the game compiles Scripts/*.cs itself, in memory.
// Nothing in Scripts/ needs this file, and the game never compiles it.

internal static class Bootstrap
{
    [ModuleInitializer]
    internal static void Announce()
    {
        Console.WriteLine();
        Console.WriteLine("  " + FarmException.OutsideGameMessage);
        Console.WriteLine();
        Console.WriteLine("  Edit player/Scripts/Main.cs and save it; the running game picks it up.");
        Console.WriteLine();
    }
}
