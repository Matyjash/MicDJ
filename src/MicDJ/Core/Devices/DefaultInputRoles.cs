namespace MicDJ.Core;

internal static class DefaultInputRoles
{
    // Windows assigns consecutive values to Console, Multimedia, and Communications.
    public const int Count = 3;
    public static IEnumerable<int> All => Enumerable.Range(0, Count);
}
