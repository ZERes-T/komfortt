namespace FurnitureProductionSystem.Models;

public sealed class Product
{
    public int ProductID { get; set; }
    public int ProductTypeID { get; set; }
    public string ProductName { get; set; } = "";
    public string Article { get; set; } = "";
    public decimal PartnerMinCost { get; set; }
    public int MaterialTypeID { get; set; }
}

