using FurnitureProductionSystem.Data;
using FurnitureProductionSystem.Models;
using FurnitureProductionSystem.Services;

namespace FurnitureProductionSystem.Forms;

public sealed class LoginForm : Form
{
    private readonly DatabaseService _database;
    private readonly TextBox _loginTextBox = new();
    private readonly TextBox _passwordTextBox = new();

    public LoginForm(DatabaseService database)
    {
        _database = database;
        InitializeComponent();
    }

    public User? CurrentUser { get; private set; }

    private void InitializeComponent()
    {
        UiTheme.ApplyForm(this);
        Text = "Информационная система - вход";
        MinimumSize = new Size(680, 390);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;

        var shell = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = UiTheme.Background
        };
        shell.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 220));
        shell.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        Controls.Add(shell);

        var brand = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = UiTheme.Header,
            Padding = new Padding(24),
            RowCount = 4,
            ColumnCount = 1
        };
        brand.RowStyles.Add(new RowStyle(SizeType.Absolute, 78));
        brand.RowStyles.Add(new RowStyle(SizeType.Absolute, 78));
        brand.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        brand.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        shell.Controls.Add(brand, 0, 0);

        brand.Controls.Add(UiTheme.LogoMark("К", 34F), 0, 0);

        brand.Controls.Add(new Label
        {
            Text = "Комфорт",
            Dock = DockStyle.Fill,
            ForeColor = Color.White,
            Font = new Font("Times New Roman", 18F, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleLeft
        }, 0, 1);

        brand.Controls.Add(new Label
        {
            Text = "Продукция, материалы и цеха мебельного производства",
            Dock = DockStyle.Fill,
            ForeColor = Color.FromArgb(230, 224, 211),
            TextAlign = ContentAlignment.BottomLeft
        }, 0, 3);

        var container = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(34, 34, 34, 24),
            RowCount = 7,
            ColumnCount = 1,
            BackColor = UiTheme.Panel
        };
        container.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
        container.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        container.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        container.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        container.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        container.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
        container.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        shell.Controls.Add(container, 1, 0);

        container.Controls.Add(new Label
        {
            Text = "Информационная система Комфорт",
            Dock = DockStyle.Fill,
            Font = new Font("Times New Roman", 14F, FontStyle.Bold),
            ForeColor = UiTheme.Header
        }, 0, 0);

        container.Controls.Add(new Label { Text = "Логин", Dock = DockStyle.Bottom }, 0, 1);
        _loginTextBox.Dock = DockStyle.Fill;
        _loginTextBox.Margin = new Padding(0, 4, 0, 8);
        container.Controls.Add(_loginTextBox, 0, 2);

        container.Controls.Add(new Label { Text = "Пароль", Dock = DockStyle.Bottom }, 0, 3);
        _passwordTextBox.Dock = DockStyle.Fill;
        _passwordTextBox.Margin = new Padding(0, 4, 0, 8);
        _passwordTextBox.PasswordChar = '*';
        _passwordTextBox.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                TryLogin();
            }
        };
        container.Controls.Add(_passwordTextBox, 0, 4);

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false
        };
        var loginButton = UiTheme.PrimaryButton("Войти");
        loginButton.AutoSize = false;
        loginButton.Size = new Size(110, 36);
        loginButton.Click += (_, _) => TryLogin();
        var guestButton = UiTheme.NeutralButton("Войти как гость");
        guestButton.AutoSize = false;
        guestButton.Size = new Size(170, 36);
        guestButton.Click += (_, _) =>
        {
            CurrentUser = RoleHelper.CreateGuest();
            DialogResult = DialogResult.OK;
            Close();
        };
        buttons.Controls.Add(loginButton);
        buttons.Controls.Add(guestButton);
        container.Controls.Add(buttons, 0, 5);
    }

    private void TryLogin()
    {
        var login = _loginTextBox.Text.Trim();
        var password = _passwordTextBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(password))
        {
            MessageBox.Show("Введите логин и пароль.", "Вход", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var user = _database.Authenticate(login, password);
        if (user == null)
        {
            MessageBox.Show("Неверный логин или пароль.", "Вход", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        CurrentUser = user;
        DialogResult = DialogResult.OK;
        Close();
    }
}

