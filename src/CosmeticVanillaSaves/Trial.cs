namespace CosmeticVanillaSaves;

public static class Trial
{
    private static readonly int start = 2;
    private static readonly int doubled = start * 2;

    /// <summary>Gives the value that depends on the order of the fields.</summary>
    public static int Read(){ return doubled; }
}
