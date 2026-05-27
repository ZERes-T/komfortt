namespace FurnitureProductionSystem.Models;

public sealed class ProductListItem
{
    public int ProductID { get; set; }
    public string ProductType { get; set; } = "";
    public string ProductName { get; set; } = "";
    public string Article { get; set; } = "";
    public decimal PartnerMinCost { get; set; }
    public string MaterialType { get; set; } = "";
    public double ProductTypeCoeff { get; set; }
    public double RawPercentLost { get; set; }
    public int ProductionTime { get; set; }
}

