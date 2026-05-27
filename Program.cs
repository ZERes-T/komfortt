using FurnitureProductionSystem.Data;
using FurnitureProductionSystem.Forms;

namespace FurnitureProductionSystem;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        var database = new DatabaseService();
        try
        {
            database.Initialize();
            database.EnsureFallbackAdministrator();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                "Не удалось подготовить локальную базу данных.\n\n" + ex.Message,
                "Ошибка запуска",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            return;
        }

        while (true)
        {
            using var loginForm = new LoginForm(database);
            if (loginForm.ShowDialog() != DialogResult.OK || loginForm.CurrentUser == null)
            {
                break;
            }

            using var mainForm = new MainForm(database, loginForm.CurrentUser);
            Application.Run(mainForm);

            if (!mainForm.IsLogoutRequested)
            {
                break;
            }
        }
    }
}

