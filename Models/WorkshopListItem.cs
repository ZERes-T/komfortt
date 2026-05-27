namespace FurnitureProductionSystem.Models;

public sealed class WorkshopListItem
{
    public int WorkshopID { get; set; }
    public string Workshop { get; set; } = "";
    public string WorkshopType { get; set; } = "";
    public int AmountPeopleDevelopment { get; set; }
    public int ProductsCount { get; set; }
}

