namespace FurnitureProductionSystem.Models;

public sealed class ProductTypeOption
{
    public int ProductTypeID { get; set; }
    public string ProductType { get; set; } = "";
    public double ProductTypeCoeff { get; set; }

    public override string ToString() => ProductType;
}

