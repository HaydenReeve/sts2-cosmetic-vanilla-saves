using System.IO;

namespace CosmeticVanillaSaves;

public sealed class Trial(BinaryReader reader)
{
    private readonly int width = reader.ReadInt32();
    private readonly int height = reader.ReadInt32();

    /// <summary>Gives a value that is wrong when the two fields swap.</summary>
    public int Difference(){ return width - height; }
}
