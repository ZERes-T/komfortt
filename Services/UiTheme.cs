namespace FurnitureProductionSystem.Services;

public static class UiTheme
{
    public static readonly Color Background = Color.FromArgb(246, 243, 236);
    public static readonly Color Panel = Color.FromArgb(255, 252, 247);
    public static readonly Color Header = Color.FromArgb(47, 65, 56);
    public static readonly Color Secondary = Color.FromArgb(222, 208, 185);
    public static readonly Color Accent = Color.FromArgb(204, 145, 55);
    public static readonly Color AccentDark = Color.FromArgb(148, 91, 35);
    public static readonly Color Highlight = Color.FromArgb(88, 124, 108);
    public static readonly Color Ink = Color.FromArgb(38, 45, 42);
    public static readonly Color MutedInk = Color.FromArgb(98, 103, 99);
    public static readonly Color Danger = Color.FromArgb(162, 65, 54);
    public static readonly Font DefaultFont = new("Times New Roman", 11F, FontStyle.Regular);
    public static readonly Font HeaderFont = new("Times New Roman", 12F, FontStyle.Bold);

    public static void ApplyForm(Form form)
    {
        form.Font = DefaultFont;
        form.BackColor = Background;
        form.StartPosition = FormStartPosition.CenterScreen;

        var iconPath = Path.Combine(AppContext.BaseDirectory, "DataFiles", "Images", "AppIcon.ico");
        if (File.Exists(iconPath))
        {
            form.Icon = new Icon(iconPath);
        }
    }

    public static Button PrimaryButton(string text) => StyledButton(text, Accent, Color.White);

    public static Button DangerButton(string text) => StyledButton(text, Danger, Color.White);

    public static Button NeutralButton(string text) => StyledButton(text, Color.FromArgb(91, 102, 112), Color.White);

    public static Control LogoMark(string fallbackText, float fontSize)
    {
        var logoPath = ResolveLogoPath();
        if (logoPath != null)
        {
            var pictureBox = new PictureBox
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                SizeMode = PictureBoxSizeMode.Zoom,
                Padding = new Padding(4)
            };

            using var image = Image.FromFile(logoPath);
            pictureBox.Image = new Bitmap(image);
            return pictureBox;
        }

        return new Label
        {
            Text = fallbackText,
            Dock = DockStyle.Fill,
            BackColor = Accent,
            ForeColor = Color.White,
            Font = new Font("Times New Roman", fontSize, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleCenter
        };
    }

    private static Button StyledButton(string text, Color color, Color foreColor) => new()
    {
        Text = text,
        BackColor = color,
        ForeColor = foreColor,
        FlatStyle = FlatStyle.Flat,
        FlatAppearance = { BorderSize = 0 },
        Height = 36,
        AutoSize = true,
        Padding = new Padding(14, 5, 14, 5),
        Margin = new Padding(4)
    };

    private static string? ResolveLogoPath()
    {
        var dataFiles = Path.Combine(AppContext.BaseDirectory, "DataFiles");
        var candidates = new[]
        {
            Path.Combine(dataFiles, "Images", "logo.png"),
            Path.Combine(dataFiles, "Images", "logo.jpg"),
            Path.Combine(dataFiles, "Images", "logo.jpeg"),
            Path.Combine(dataFiles, "Images", "logo.bmp"),
            Path.Combine(dataFiles, "logo.png"),
            Path.Combine(dataFiles, "logo.jpg"),
            Path.Combine(dataFiles, "logo.jpeg"),
            Path.Combine(dataFiles, "logo.bmp")
        };

        return candidates.FirstOrDefault(File.Exists);
    }

    public static void StyleGrid(DataGridView grid)
    {
        grid.BackgroundColor = Background;
        grid.BorderStyle = BorderStyle.FixedSingle;
        grid.GridColor = Color.FromArgb(226, 219, 207);
        grid.AllowUserToAddRows = false;
        grid.AllowUserToDeleteRows = false;
        grid.ReadOnly = true;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.MultiSelect = false;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        grid.RowHeadersVisible = false;
        grid.EnableHeadersVisualStyles = false;
        grid.ColumnHeadersDefaultCellStyle.BackColor = Header;
        grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Header;
        grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        grid.ColumnHeadersDefaultCellStyle.Font = HeaderFont;
        grid.DefaultCellStyle.BackColor = Panel;
        grid.DefaultCellStyle.ForeColor = Ink;
        grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(224, 211, 188);
        grid.DefaultCellStyle.SelectionForeColor = Color.Black;
        grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(250, 246, 239);
        grid.RowTemplate.Height = 31;
    }
}

