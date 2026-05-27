using FurnitureProductionSystem.Models;

namespace FurnitureProductionSystem.Services;

public static class RoleHelper
{
    public const string Guest = "Гость";
    public const string Client = "Клиент";
    public const string Manager = "Менеджер";
    public const string Administrator = "Администратор";

    public static User CreateGuest() => new()
    {
        Login = "guest",
        FullName = "Гость",
        Role = Guest
    };

    public static string Normalize(string role)
    {
        var value = role.Trim().ToLowerInvariant();
        if (value.Contains("админ")) return Administrator;
        if (value.Contains("менедж")) return Manager;
        if (value.Contains("клиент") || value.Contains("автор")) return Client;
        if (value.Contains("guest") || value.Contains("гость")) return Guest;
        return role.Trim();
    }

    public static bool CanEditProducts(User user)
    {
        var role = Normalize(user.Role);
        return role is Manager or Administrator;
    }

    public static bool CanDeleteProducts(User user) => Normalize(user.Role) == Administrator;
}

