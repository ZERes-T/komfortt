using Microsoft.Data.Sqlite;
using FurnitureProductionSystem.Data;
using FurnitureProductionSystem.Models;
using FurnitureProductionSystem.Services;

namespace FurnitureProductionSystem.Forms;

public sealed class MainForm : Form
{
    private readonly DatabaseService _database;
    private readonly User _currentUser;
    private readonly BindingSource _productsSource = new();
    private readonly BindingSource _productWorkshopsSource = new();
    private readonly BindingSource _workshopsSource = new();

    private TextBox? _searchTextBox;
    private ComboBox? _typeFilter;
    private ComboBox? _sortComboBox;
    private DataGridView? _productsGrid;
    private Label? _detailTitle;
    private Label? _detailSummary;
    private bool _loadingFilters;

    public MainForm(DatabaseService database, User currentUser)
    {
        _database = database;
        _currentUser = currentUser;
        InitializeComponent();
        LoadProducts();
        LoadWorkshops();
    }

    public bool IsLogoutRequested { get; private set; }

    private void InitializeComponent()
    {
        UiTheme.ApplyForm(this);
        Text = "Информационная система - продукция";
        WindowState = FormWindowState.Maximized;
        MinimumSize = new Size(1180, 760);

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 2,
            ColumnCount = 1
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 76));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        Controls.Add(root);

        root.Controls.Add(BuildHeader(), 0, 0);

        var tabs = new TabControl
        {
            Dock = DockStyle.Fill,
            Padding = new Point(18, 7),
            Font = UiTheme.HeaderFont,
            Appearance = TabAppearance.FlatButtons,
            BackColor = UiTheme.Background
        };
        root.Controls.Add(tabs, 0, 1);

        var productsTab = new TabPage("Продукция") { BackColor = UiTheme.Background };
        BuildProductsTab(productsTab);
        tabs.TabPages.Add(productsTab);

        var workshopsTab = new TabPage("Цеха") { BackColor = UiTheme.Background };
        BuildWorkshopsTab(workshopsTab);
        tabs.TabPages.Add(workshopsTab);
    }

    private Control BuildHeader()
    {
        var header = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = UiTheme.Header,
            Padding = new Padding(18, 10, 18, 10),
            ColumnCount = 4
        };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 58));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 420));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));

        header.Controls.Add(UiTheme.LogoMark("К", 24F), 0, 0);

        header.Controls.Add(new Label
        {
            Text = "Комфорт",
            Dock = DockStyle.Fill,
            Font = new Font("Times New Roman", 22F, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Color.White
        }, 1, 0);

        header.Controls.Add(new Label
        {
            Text = $"Роль: {RoleHelper.Normalize(_currentUser.Role)}\nПользователь: {_currentUser.FullName}",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleRight,
            Font = UiTheme.HeaderFont,
            ForeColor = Color.FromArgb(238, 232, 220)
        }, 2, 0);

        var logoutButton = UiTheme.NeutralButton("Выйти");
        logoutButton.Dock = DockStyle.Fill;
        logoutButton.Margin = new Padding(10, 10, 0, 10);
        logoutButton.Click += (_, _) =>
        {
            IsLogoutRequested = true;
            Close();
        };
        header.Controls.Add(logoutButton, 3, 0);

        return header;
    }

    private void BuildProductsTab(TabPage tab)
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 2,
            ColumnCount = 1,
            Padding = new Padding(14),
            BackColor = UiTheme.Background
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, RoleHelper.CanEditProducts(_currentUser) ? 112 : 64));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        tab.Controls.Add(root);

        root.Controls.Add(BuildProductFilters(), 0, 0);

        var content = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = UiTheme.Background
        };
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 430));
        root.Controls.Add(content, 0, 1);

        _productsGrid = new DataGridView { Dock = DockStyle.Fill, DataSource = _productsSource };
        UiTheme.StyleGrid(_productsGrid);
        ConfigureProductsGrid(_productsGrid);
        _productsGrid.SelectionChanged += (_, _) => LoadSelectedProductWorkshops();
        content.Controls.Add(_productsGrid, 0, 0);

        content.Controls.Add(BuildProductDetailsPanel(), 1, 0);
    }

    private Control BuildProductFilters()
    {
        var canEditProducts = RoleHelper.CanEditProducts(_currentUser);
        var canDeleteProducts = RoleHelper.CanDeleteProducts(_currentUser);
        var filters = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = canEditProducts ? 2 : 1,
            BackColor = UiTheme.Background,
            Padding = new Padding(0, 6, 0, 6)
        };
        filters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        filters.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
        if (canEditProducts)
        {
            filters.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
        }

        var filterFields = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = UiTheme.Background
        };

        _searchTextBox = new TextBox
        {
            Width = 220,
            PlaceholderText = "Поиск: название, артикул, материал",
            Margin = new Padding(0, 6, 8, 6)
        };
        _searchTextBox.TextChanged += (_, _) => LoadProducts();
        filterFields.Controls.Add(_searchTextBox);

        _typeFilter = new ComboBox
        {
            Width = 170,
            DropDownStyle = ComboBoxStyle.DropDownList,
            Margin = new Padding(0, 6, 8, 6)
        };
        _typeFilter.SelectedIndexChanged += (_, _) =>
        {
            if (!_loadingFilters) LoadProducts();
        };
        filterFields.Controls.Add(_typeFilter);

        _sortComboBox = new ComboBox
        {
            Width = 170,
            DropDownStyle = ComboBoxStyle.DropDownList,
            Margin = new Padding(0, 6, 8, 6)
        };
        _sortComboBox.Items.AddRange(new object[]
        {
            "Без сортировки",
            "Стоимость по возрастанию",
            "Стоимость по убыванию",
            "Время по возрастанию",
            "Время по убыванию"
        });
        _sortComboBox.SelectedIndex = 0;
        _sortComboBox.SelectedIndexChanged += (_, _) => LoadProducts();
        filterFields.Controls.Add(_sortComboBox);

        var reset = UiTheme.NeutralButton("Сбросить");
        reset.AutoSize = false;
        reset.Size = new Size(126, 34);
        reset.Margin = new Padding(0, 5, 8, 5);
        reset.Click += (_, _) =>
        {
            _searchTextBox.Text = "";
            _typeFilter.SelectedIndex = 0;
            _sortComboBox.SelectedIndex = 0;
            LoadProducts();
        };
        filterFields.Controls.Add(reset);
        filters.Controls.Add(filterFields, 0, 0);

        if (canEditProducts)
        {
            var actions = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = UiTheme.Background,
                ColumnCount = canDeleteProducts ? 4 : 3,
                RowCount = 1,
                Padding = new Padding(0),
                Margin = new Padding(0)
            };
            actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            for (var i = 1; i < actions.ColumnCount; i++)
            {
                actions.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140));
            }
            actions.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            var add = UiTheme.PrimaryButton("Добавить");
            add.AutoSize = false;
            add.Dock = DockStyle.Fill;
            add.Margin = new Padding(5, 4, 0, 4);
            add.Click += (_, _) => AddProduct();

            var edit = UiTheme.NeutralButton("Изменить");
            edit.AutoSize = false;
            edit.Dock = DockStyle.Fill;
            edit.Margin = new Padding(5, 4, 5, 4);
            edit.Click += (_, _) => EditSelectedProduct();

            if (canDeleteProducts)
            {
                var delete = UiTheme.DangerButton("Удалить");
                delete.AutoSize = false;
                delete.Dock = DockStyle.Fill;
                delete.Margin = new Padding(0, 4, 5, 4);
                delete.Click += (_, _) => DeleteSelectedProduct();
                actions.Controls.Add(delete, 1, 0);
                actions.Controls.Add(edit, 2, 0);
                actions.Controls.Add(add, 3, 0);
            }
            else
            {
                actions.Controls.Add(edit, 1, 0);
                actions.Controls.Add(add, 2, 0);
            }

            filters.Controls.Add(actions, 0, 1);
        }

        return filters;
    }

    private Control BuildProductDetailsPanel()
    {
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = UiTheme.Panel,
            Padding = new Padding(18),
            RowCount = 4,
            ColumnCount = 1
        };
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 70));
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 132));
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        _detailTitle = new Label
        {
            Text = "Выберите продукцию",
            Dock = DockStyle.Fill,
            Font = new Font("Times New Roman", 16F, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true,
            ForeColor = UiTheme.Header
        };
        panel.Controls.Add(_detailTitle, 0, 0);

        _detailSummary = new Label
        {
            Text = "Здесь появится расчет времени изготовления и ключевые параметры выбранной позиции.",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.TopLeft,
            ForeColor = UiTheme.Ink
        };
        panel.Controls.Add(_detailSummary, 0, 1);

        panel.Controls.Add(new Label
        {
            Text = "Цеха производства",
            Dock = DockStyle.Fill,
            Font = UiTheme.HeaderFont,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = UiTheme.AccentDark
        }, 0, 2);

        var workshopsGrid = new DataGridView { Dock = DockStyle.Fill, DataSource = _productWorkshopsSource };
        UiTheme.StyleGrid(workshopsGrid);
        ConfigureProductWorkshopsGrid(workshopsGrid);
        panel.Controls.Add(workshopsGrid, 0, 3);

        return panel;
    }

    private void BuildWorkshopsTab(TabPage tab)
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 2,
            ColumnCount = 1,
            Padding = new Padding(16),
            BackColor = UiTheme.Background
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        tab.Controls.Add(root);

        root.Controls.Add(new Label
        {
            Text = "Справочник производственных цехов",
            Dock = DockStyle.Fill,
            Font = new Font("Times New Roman", 16F, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = UiTheme.Header
        }, 0, 0);

        var grid = new DataGridView { Dock = DockStyle.Fill, DataSource = _workshopsSource };
        UiTheme.StyleGrid(grid);
        ConfigureWorkshopsGrid(grid);
        root.Controls.Add(grid, 0, 1);
    }

    private void LoadProducts()
    {
        _loadingFilters = true;
        try
        {
            if (_typeFilter != null && _typeFilter.Items.Count == 0)
            {
                _typeFilter.Items.AddRange(_database.GetProductTypeNames().Cast<object>().ToArray());
                _typeFilter.SelectedIndex = 0;
            }

            var search = _searchTextBox?.Text;
            var type = _typeFilter?.SelectedItem?.ToString();
            var sort = _sortComboBox?.SelectedItem?.ToString();
            _productsSource.DataSource = _database.GetProducts(search, type, sort);
            LoadSelectedProductWorkshops();
        }
        finally
        {
            _loadingFilters = false;
        }
    }

    private void LoadWorkshops()
    {
        _workshopsSource.DataSource = _database.GetWorkshops();
    }

    private void LoadSelectedProductWorkshops()
    {
        if (_productsSource.Current is not ProductListItem product)
        {
            _productWorkshopsSource.DataSource = new List<ProductWorkshopListItem>();
            if (_detailTitle != null) _detailTitle.Text = "Выберите продукцию";
            if (_detailSummary != null) _detailSummary.Text = "";
            return;
        }

        _detailTitle!.Text = product.ProductName;
        _detailSummary!.Text =
            $"Артикул: {product.Article}\n" +
            $"Тип: {product.ProductType}, коэффициент {product.ProductTypeCoeff:N1}\n" +
            $"Материал: {product.MaterialType}, потери сырья {product.RawPercentLost:P2}\n" +
            $"Мин. стоимость для партнера: {product.PartnerMinCost:N2} руб.\n" +
            $"Время изготовления: {product.ProductionTime} ч.";
        _productWorkshopsSource.DataSource = _database.GetProductWorkshops(product.ProductID);
    }

    private void AddProduct()
    {
        using var form = new ProductEditForm(
            null,
            _database.GetProductTypes(),
            _database.GetMaterialTypes(),
            _database.GetWorkshopOptions(),
            Array.Empty<ProductWorkshopEditItem>());
        if (form.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            _database.InsertProduct(form.Product, form.Workshops);
            LoadProducts();
            LoadWorkshops();
        }
        catch (SqliteException ex)
        {
            MessageBox.Show("Не удалось добавить продукцию.\n\n" + ex.Message, "Продукция", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void EditSelectedProduct()
    {
        if (_productsSource.Current is not ProductListItem row)
        {
            return;
        }

        var product = _database.GetProduct(row.ProductID);
        if (product == null)
        {
            MessageBox.Show("Продукция не найдена в базе.", "Продукция", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        using var form = new ProductEditForm(
            product,
            _database.GetProductTypes(),
            _database.GetMaterialTypes(),
            _database.GetWorkshopOptions(),
            _database.GetProductWorkshopsForEdit(product.ProductID));
        if (form.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            _database.UpdateProduct(form.Product, form.Workshops);
            LoadProducts();
            LoadWorkshops();
        }
        catch (SqliteException ex)
        {
            MessageBox.Show("Не удалось сохранить продукцию.\n\n" + ex.Message, "Продукция", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void DeleteSelectedProduct()
    {
        if (_productsSource.Current is not ProductListItem row)
        {
            return;
        }

        var answer = MessageBox.Show(
            $"Удалить продукцию \"{row.ProductName}\"?",
            "Удаление",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);
        if (answer != DialogResult.Yes)
        {
            return;
        }

        try
        {
            _database.DeleteProduct(row.ProductID);
            LoadProducts();
            LoadWorkshops();
        }
        catch (SqliteException ex)
        {
            MessageBox.Show("Не удалось удалить продукцию.\n\n" + ex.Message, "Продукция", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private static void ConfigureProductsGrid(DataGridView grid)
    {
        grid.AutoGenerateColumns = false;
        grid.Columns.Add(TextColumn("ID", nameof(ProductListItem.ProductID), 50));
        grid.Columns.Add(TextColumn("Тип", nameof(ProductListItem.ProductType), 115));
        grid.Columns.Add(TextColumn("Наименование", nameof(ProductListItem.ProductName), 250));
        grid.Columns.Add(TextColumn("Артикул", nameof(ProductListItem.Article), 95));
        grid.Columns.Add(TextColumn("Материал", nameof(ProductListItem.MaterialType), 150));
        grid.Columns.Add(TextColumn("Мин. стоимость", nameof(ProductListItem.PartnerMinCost), 110, "N2"));
        grid.Columns.Add(TextColumn("Время, ч.", nameof(ProductListItem.ProductionTime), 75));
    }

    private static void ConfigureProductWorkshopsGrid(DataGridView grid)
    {
        grid.AutoGenerateColumns = false;
        grid.Columns.Add(TextColumn("Цех", nameof(ProductWorkshopListItem.Workshop), 135));
        grid.Columns.Add(TextColumn("Тип", nameof(ProductWorkshopListItem.WorkshopType), 100));
        grid.Columns.Add(TextColumn("Людей", nameof(ProductWorkshopListItem.AmountPeopleDevelopment), 60));
        grid.Columns.Add(TextColumn("Время", nameof(ProductWorkshopListItem.TimeDevelopment), 70, "N1"));
    }

    private static void ConfigureWorkshopsGrid(DataGridView grid)
    {
        grid.AutoGenerateColumns = false;
        grid.Columns.Add(TextColumn("ID", nameof(WorkshopListItem.WorkshopID), 50));
        grid.Columns.Add(TextColumn("Цех", nameof(WorkshopListItem.Workshop), 180));
        grid.Columns.Add(TextColumn("Тип цеха", nameof(WorkshopListItem.WorkshopType), 140));
        grid.Columns.Add(TextColumn("Кол-во людей", nameof(WorkshopListItem.AmountPeopleDevelopment), 90));
        grid.Columns.Add(TextColumn("Продукции", nameof(WorkshopListItem.ProductsCount), 90));
    }

    private static DataGridViewTextBoxColumn TextColumn(string header, string property, int width, string? format = null) => new()
    {
        HeaderText = header,
        DataPropertyName = property,
        MinimumWidth = Math.Min(width, 140),
        FillWeight = width,
        DefaultCellStyle = { Format = format ?? "" }
    };
}

