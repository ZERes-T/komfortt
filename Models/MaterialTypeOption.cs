namespace FurnitureProductionSystem.Models;

public sealed class MaterialTypeOption
{
    public int MaterialTypeID { get; set; }
    public string MaterialType { get; set; } = "";
    public double RawPercentLost { get; set; }

    public override string ToString() => MaterialType;
}

