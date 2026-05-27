using System.ComponentModel;
using FurnitureProductionSystem.Models;
using FurnitureProductionSystem.Services;

namespace FurnitureProductionSystem.Forms;

public sealed class ProductEditForm : Form
{
    private readonly ComboBox _typeComboBox = new();
    private readonly ComboBox _materialComboBox = new();
    private readonly TextBox _nameTextBox = new();
    private readonly TextBox _articleTextBox = new();
    private readonly NumericUpDown _costNumeric = new();
    private readonly ComboBox _workshopComboBox = new();
    private readonly NumericUpDown _timeNumeric = new();
    private readonly BindingList<ProductWorkshopEditItem> _workshops;
    private readonly IReadOnlyList<ProductWorkshopEditItem> _workshopOptions;
    private readonly Label _totalTimeLabel = new();
    private readonly DataGridView _workshopsGrid = new();
    private readonly Product? _sourceProduct;

    public ProductEditForm(
        Product? product,
        IReadOnlyList<ProductTypeOption> productTypes,
        IReadOnlyList<MaterialTypeOption> materialTypes,
        IReadOnlyList<ProductWorkshopEditItem> workshopOptions,
        IReadOnlyList<ProductWorkshopEditItem> productWorkshops)
    {
        _sourceProduct = product;
        _workshopOptions = workshopOptions;
        _workshops = new BindingList<ProductWorkshopEditItem>(productWorkshops.Select(CloneWorkshop).ToList());
        Product = product == null ? new Product() : new Product
        {
            ProductID = product.ProductID,
            ProductTypeID = product.ProductTypeID,
            ProductName = product.ProductName,
            Article = product.Article,
            PartnerMinCost = product.PartnerMinCost,
            MaterialTypeID = product.MaterialTypeID
        };
        InitializeComponent(productTypes, materialTypes);
        FillValues();
        UpdateTotalTime();
    }

    public Product Product { get; private set; }

    public IReadOnlyList<ProductWorkshopEditItem> Workshops => _workshops.ToList();

    private void InitializeComponent(IReadOnlyList<ProductTypeOption> productTypes, IReadOnlyList<MaterialTypeOption> materialTypes)
    {
        UiTheme.ApplyForm(this);
        Text = _sourceProduct == null ? "Добавление продукции" : "Редактирование продукции";
        MinimumSize = new Size(820, 680);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(24),
            ColumnCount = 2,
            RowCount = 11,
            BackColor = UiTheme.Panel
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 170));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        for (var i = 0; i < 5; i++)
        {
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
        }
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));
        Controls.Add(root);

        var title = new Label
        {
            Text = _sourceProduct == null ? "Новая позиция каталога" : "Карточка продукции",
            Dock = DockStyle.Fill,
            Font = new Font("Times New Roman", 16F, FontStyle.Bold),
            ForeColor = UiTheme.Header,
            TextAlign = ContentAlignment.MiddleLeft
        };
        root.SetColumnSpan(title, 2);
        root.Controls.Add(title, 0, 0);

        AddLabel(root, "Тип продукции", 1);
        _typeComboBox.Dock = DockStyle.Fill;
        _typeComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
        _typeComboBox.DataSource = productTypes.ToList();
        _typeComboBox.DisplayMember = nameof(ProductTypeOption.ProductType);
        root.Controls.Add(_typeComboBox, 1, 1);

        AddLabel(root, "Наименование", 2);
        _nameTextBox.Dock = DockStyle.Fill;
        root.Controls.Add(_nameTextBox, 1, 2);

        AddLabel(root, "Артикул", 3);
        _articleTextBox.Dock = DockStyle.Fill;
        root.Controls.Add(_articleTextBox, 1, 3);

        AddLabel(root, "Мин. стоимость", 4);
        _costNumeric.Dock = DockStyle.Left;
        _costNumeric.Width = 180;
        _costNumeric.DecimalPlaces = 2;
        _costNumeric.Maximum = 100000000;
        _costNumeric.ThousandsSeparator = true;
        root.Controls.Add(_costNumeric, 1, 4);

        AddLabel(root, "Материал", 5);
        _materialComboBox.Dock = DockStyle.Fill;
        _materialComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
        _materialComboBox.DataSource = materialTypes.ToList();
        _materialComboBox.DisplayMember = nameof(MaterialTypeOption.MaterialType);
        root.Controls.Add(_materialComboBox, 1, 5);

        var workshopHeader = new Label
        {
            Text = "Цеха производства",
            Dock = DockStyle.Fill,
            Font = UiTheme.HeaderFont,
            ForeColor = UiTheme.AccentDark,
            TextAlign = ContentAlignment.MiddleLeft
        };
        root.SetColumnSpan(workshopHeader, 2);
        root.Controls.Add(workshopHeader, 0, 6);

        var workshopEditor = BuildWorkshopEditor();
        root.SetColumnSpan(workshopEditor, 2);
        root.Controls.Add(workshopEditor, 0, 7);

        _workshopsGrid.Dock = DockStyle.Fill;
        _workshopsGrid.DataSource = _workshops;
        _workshopsGrid.AutoGenerateColumns = false;
        UiTheme.StyleGrid(_workshopsGrid);
        _workshopsGrid.Columns.Add(TextColumn("Цех", nameof(ProductWorkshopEditItem.Workshop), 190));
        _workshopsGrid.Columns.Add(TextColumn("Тип", nameof(ProductWorkshopEditItem.WorkshopType), 130));
        _workshopsGrid.Columns.Add(TextColumn("Людей", nameof(ProductWorkshopEditItem.AmountPeopleDevelopment), 70));
        _workshopsGrid.Columns.Add(TextColumn("Время", nameof(ProductWorkshopEditItem.TimeDevelopment), 80, "N1"));
        root.SetColumnSpan(_workshopsGrid, 2);
        root.Controls.Add(_workshopsGrid, 0, 8);

        _totalTimeLabel.Dock = DockStyle.Fill;
        _totalTimeLabel.Font = UiTheme.HeaderFont;
        _totalTimeLabel.TextAlign = ContentAlignment.MiddleRight;
        root.SetColumnSpan(_totalTimeLabel, 2);
        root.Controls.Add(_totalTimeLabel, 0, 9);

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false
        };
        var save = UiTheme.PrimaryButton("Сохранить");
        save.AutoSize = false;
        save.Size = new Size(130, 36);
        save.Click += (_, _) => Save();
        var cancel = UiTheme.NeutralButton("Отмена");
        cancel.AutoSize = false;
        cancel.Size = new Size(110, 36);
        cancel.Click += (_, _) =>
        {
            DialogResult = DialogResult.Cancel;
            Close();
        };
        buttons.Controls.Add(save);
        buttons.Controls.Add(cancel);
        root.SetColumnSpan(buttons, 2);
        root.Controls.Add(buttons, 0, 10);
    }

    private Control BuildWorkshopEditor()
    {
        var editor = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 5,
            RowCount = 1,
            BackColor = UiTheme.Panel
        };
        editor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        editor.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 92));
        editor.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 126));
        editor.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 126));
        editor.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 126));

        _workshopComboBox.Dock = DockStyle.Fill;
        _workshopComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
        _workshopComboBox.DataSource = _workshopOptions.ToList();
        _workshopComboBox.DisplayMember = nameof(ProductWorkshopEditItem.Workshop);
        _workshopComboBox.Margin = new Padding(0, 8, 8, 8);
        editor.Controls.Add(_workshopComboBox, 0, 0);

        _timeNumeric.Dock = DockStyle.Fill;
        _timeNumeric.DecimalPlaces = 1;
        _timeNumeric.Increment = 0.1M;
        _timeNumeric.Minimum = 0.1M;
        _timeNumeric.Maximum = 1000M;
        _timeNumeric.Value = 1M;
        _timeNumeric.Margin = new Padding(0, 8, 8, 8);
        editor.Controls.Add(_timeNumeric, 1, 0);

        var addButton = UiTheme.PrimaryButton("Добавить цех");
        addButton.AutoSize = false;
        addButton.Dock = DockStyle.Fill;
        addButton.Margin = new Padding(0, 8, 8, 8);
        addButton.Click += (_, _) => AddWorkshop();
        editor.Controls.Add(addButton, 2, 0);

        var removeButton = UiTheme.DangerButton("Удалить цех");
        removeButton.AutoSize = false;
        removeButton.Dock = DockStyle.Fill;
        removeButton.Margin = new Padding(0, 8, 8, 8);
        removeButton.Click += (_, _) => RemoveSelectedWorkshop();
        editor.Controls.Add(removeButton, 3, 0);

        var clearButton = UiTheme.NeutralButton("Очистить");
        clearButton.AutoSize = false;
        clearButton.Dock = DockStyle.Fill;
        clearButton.Margin = new Padding(0, 8, 0, 8);
        clearButton.Click += (_, _) =>
        {
            _workshops.Clear();
            UpdateTotalTime();
        };
        editor.Controls.Add(clearButton, 4, 0);

        return editor;
    }

    private void FillValues()
    {
        _nameTextBox.Text = Product.ProductName;
        _articleTextBox.Text = Product.Article;
        _costNumeric.Value = Math.Min(_costNumeric.Maximum, Math.Max(_costNumeric.Minimum, Product.PartnerMinCost));

        SelectComboItem(_typeComboBox, item => item is ProductTypeOption option && option.ProductTypeID == Product.ProductTypeID);
        SelectComboItem(_materialComboBox, item => item is MaterialTypeOption option && option.MaterialTypeID == Product.MaterialTypeID);
    }

    private static void AddLabel(TableLayoutPanel root, string text, int row)
    {
        root.Controls.Add(new Label
        {
            Text = text,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = UiTheme.HeaderFont,
            ForeColor = UiTheme.MutedInk
        }, 0, row);
    }

    private void AddWorkshop()
    {
        if (_workshopComboBox.SelectedItem is not ProductWorkshopEditItem selected)
        {
            MessageBox.Show("Выберите цех.", "Цеха производства", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        if (_workshops.Any(w => w.WorkshopID == selected.WorkshopID))
        {
            MessageBox.Show("Этот цех уже добавлен для продукции.", "Цеха производства", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        _workshops.Add(new ProductWorkshopEditItem
        {
            WorkshopID = selected.WorkshopID,
            Workshop = selected.Workshop,
            WorkshopType = selected.WorkshopType,
            AmountPeopleDevelopment = selected.AmountPeopleDevelopment,
            TimeDevelopment = (double)_timeNumeric.Value
        });
        UpdateTotalTime();
    }

    private void RemoveSelectedWorkshop()
    {
        if (_workshops.Count == 0)
        {
            return;
        }

        if (_workshopsGrid.CurrentRow?.DataBoundItem is ProductWorkshopEditItem selected)
        {
            _workshops.Remove(selected);
        }
        else
        {
            _workshops.RemoveAt(_workshops.Count - 1);
        }

        UpdateTotalTime();
    }

    private void UpdateTotalTime()
    {
        var total = Math.Max(0, (int)Math.Ceiling(_workshops.Sum(w => w.TimeDevelopment)));
        _totalTimeLabel.Text = $"Время изготовления: {total} ч.";
    }

    private void Save()
    {
        if (_typeComboBox.SelectedItem is not ProductTypeOption productType)
        {
            MessageBox.Show("Выберите тип продукции.", "Продукция", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        if (_materialComboBox.SelectedItem is not MaterialTypeOption materialType)
        {
            MessageBox.Show("Выберите материал.", "Продукция", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var name = _nameTextBox.Text.Trim();
        var article = _articleTextBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(article))
        {
            MessageBox.Show("Заполните наименование и артикул.", "Продукция", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        if (_workshops.Count == 0)
        {
            MessageBox.Show("Добавьте хотя бы один цех производства и время изготовления.", "Цеха производства", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        Product.ProductTypeID = productType.ProductTypeID;
        Product.ProductName = name;
        Product.Article = article;
        Product.PartnerMinCost = _costNumeric.Value;
        Product.MaterialTypeID = materialType.MaterialTypeID;
        DialogResult = DialogResult.OK;
        Close();
    }

    private static ProductWorkshopEditItem CloneWorkshop(ProductWorkshopEditItem source) => new()
    {
        WorkshopID = source.WorkshopID,
        Workshop = source.Workshop,
        WorkshopType = source.WorkshopType,
        AmountPeopleDevelopment = source.AmountPeopleDevelopment,
        TimeDevelopment = source.TimeDevelopment
    };

    private static void SelectComboItem(ComboBox comboBox, Func<object?, bool> predicate)
    {
        for (var i = 0; i < comboBox.Items.Count; i++)
        {
            if (predicate(comboBox.Items[i]))
            {
                comboBox.SelectedIndex = i;
                break;
            }
        }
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
