using Microsoft.Data.Sqlite;
using FurnitureProductionSystem.Models;

namespace FurnitureProductionSystem.Data;

public sealed class DatabaseService
{
    private readonly string _databasePath;
    private readonly string _connectionString;

    public DatabaseService()
    {
        _databasePath = Path.Combine(AppContext.BaseDirectory, "furniture.sqlite");
        _connectionString = new SqliteConnectionStringBuilder { DataSource = _databasePath }.ToString();
    }

    public string DatabasePath => _databasePath;

    public void Initialize()
    {
        Directory.CreateDirectory(AppContext.BaseDirectory);
        var seedPath = Path.Combine(AppContext.BaseDirectory, "DataFiles", "DataBaseProject.db");
        EnsureDatabaseFile(seedPath);

        using var connection = OpenConnection();
        CreateSchema(connection);
    }

    private void EnsureDatabaseFile(string seedPath)
    {
        if (!File.Exists(_databasePath))
        {
            CopySeedDatabase(seedPath);
            return;
        }

        if (IsValidDatabase(_databasePath))
        {
            return;
        }

        var brokenPath = _databasePath + ".broken";
        if (File.Exists(brokenPath))
        {
            File.Delete(brokenPath);
        }

        File.Move(_databasePath, brokenPath);
        CopySeedDatabase(seedPath);
    }

    private void CopySeedDatabase(string seedPath)
    {
        if (!File.Exists(seedPath))
        {
            return;
        }

        File.Copy(seedPath, _databasePath, overwrite: true);
        if (!IsValidDatabase(_databasePath))
        {
            throw new InvalidOperationException("Файл DataFiles/DataBaseProject.db поврежден или не является базой SQLite.");
        }
    }

    private static bool IsValidDatabase(string path)
    {
        try
        {
            var connectionString = new SqliteConnectionStringBuilder { DataSource = path, Mode = SqliteOpenMode.ReadOnly }.ToString();
            using var connection = new SqliteConnection(connectionString);
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT name FROM sqlite_master LIMIT 1;";
            command.ExecuteScalar();
            return true;
        }
        catch (SqliteException)
        {
            return false;
        }
    }

    public User? Authenticate(string login, string password)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT u.Login, r.Role, u.FullName, u.Password
            FROM Users u
            INNER JOIN Roles r ON r.RoleID = u.RoleID
            WHERE u.Login = $login AND u.Password = $password
            LIMIT 1;
            """;
        command.Parameters.AddWithValue("$login", login);
        command.Parameters.AddWithValue("$password", password);

        using var reader = command.ExecuteReader();
        return reader.Read() ? ReadUser(reader) : null;
    }

    public void EnsureFallbackAdministrator()
    {
        using var connection = OpenConnection();
        ExecuteNonQuery(connection, """
            INSERT OR IGNORE INTO Roles (RoleID, Role) VALUES
            (1, 'Администратор'),
            (2, 'Менеджер'),
            (3, 'Авторизированный клиент');
            """);

        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT OR IGNORE INTO Users (Login, RoleID, FullName, Password)
            VALUES ('admin', 1, 'Локальный администратор', 'admin');
            """;
        command.ExecuteNonQuery();
    }

    public List<ProductListItem> GetProducts(string? search, string? type, string? sort)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        var conditions = new List<string>();

        if (!string.IsNullOrWhiteSpace(search))
        {
            conditions.Add("(p.ProductName LIKE $search OR p.Article LIKE $search OR mt.MaterialType LIKE $search)");
            command.Parameters.AddWithValue("$search", $"%{search.Trim()}%");
        }

        if (!string.IsNullOrWhiteSpace(type) && type != "Все типы продукции")
        {
            conditions.Add("pt.ProductType = $type");
            command.Parameters.AddWithValue("$type", type);
        }

        var where = conditions.Count == 0 ? "" : "WHERE " + string.Join(" AND ", conditions);
        var orderBy = sort switch
        {
            "Стоимость по возрастанию" => "p.PartnerMinCost ASC",
            "Стоимость по убыванию" => "p.PartnerMinCost DESC",
            "Время по возрастанию" => "TotalProductionTime ASC",
            "Время по убыванию" => "TotalProductionTime DESC",
            _ => "p.ProductName COLLATE NOCASE ASC"
        };

        command.CommandText = $"""
            SELECT p.ProductID, pt.ProductType, p.ProductName, p.Article, p.PartnerMinCost,
                   mt.MaterialType, pt.ProductTypeCoeff, mt.RawPercentLost,
                   COALESCE(SUM(pw.TimeDevelopment), 0) AS TotalProductionTime
            FROM Products p
            INNER JOIN ProductTypes pt ON pt.ProductTypeID = p.ProductTypeID
            INNER JOIN MaterialTypes mt ON mt.MaterialTypeID = p.MaterialTypeID
            LEFT JOIN ProductWorkshops pw ON pw.ProductID = p.ProductID
            {where}
            GROUP BY p.ProductID, pt.ProductType, p.ProductName, p.Article, p.PartnerMinCost,
                     mt.MaterialType, pt.ProductTypeCoeff, mt.RawPercentLost
            ORDER BY {orderBy};
            """;

        var products = new List<ProductListItem>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            products.Add(new ProductListItem
            {
                ProductID = reader.GetInt32(0),
                ProductType = reader.GetString(1),
                ProductName = reader.GetString(2),
                Article = reader.GetString(3),
                PartnerMinCost = reader.GetDecimal(4),
                MaterialType = reader.GetString(5),
                ProductTypeCoeff = reader.GetDouble(6),
                RawPercentLost = reader.GetDouble(7),
                ProductionTime = Math.Max(0, (int)Math.Ceiling(reader.GetDouble(8)))
            });
        }

        return products;
    }

    public Product? GetProduct(int id)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT ProductID, ProductTypeID, ProductName, Article, PartnerMinCost, MaterialTypeID
            FROM Products
            WHERE ProductID = $id
            LIMIT 1;
            """;
        command.Parameters.AddWithValue("$id", id);
        using var reader = command.ExecuteReader();
        return reader.Read() ? ReadProduct(reader) : null;
    }

    public int InsertProduct(Product product, IReadOnlyList<ProductWorkshopEditItem> workshops)
    {
        using var connection = OpenConnection();
        using var transaction = connection.BeginTransaction();
        try
        {
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = """
                INSERT INTO Products (ProductTypeID, ProductName, Article, PartnerMinCost, MaterialTypeID)
                VALUES ($productTypeId, $name, $article, $cost, $materialTypeId);
                """;
            AddProductParameters(command, product);
            command.ExecuteNonQuery();

            var productId = GetLastInsertRowId(connection, transaction);
            ReplaceProductWorkshops(connection, transaction, productId, workshops);
            transaction.Commit();
            return productId;
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public void InsertProduct(Product product)
    {
        InsertProduct(product, Array.Empty<ProductWorkshopEditItem>());
    }

    public void UpdateProduct(Product product, IReadOnlyList<ProductWorkshopEditItem> workshops)
    {
        using var connection = OpenConnection();
        using var transaction = connection.BeginTransaction();
        try
        {
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = """
                UPDATE Products SET
                    ProductTypeID = $productTypeId,
                    ProductName = $name,
                    Article = $article,
                    PartnerMinCost = $cost,
                    MaterialTypeID = $materialTypeId
                WHERE ProductID = $id;
                """;
            AddProductParameters(command, product);
            command.Parameters.AddWithValue("$id", product.ProductID);
            command.ExecuteNonQuery();

            ReplaceProductWorkshops(connection, transaction, product.ProductID, workshops);
            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public void UpdateProduct(Product product)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE Products SET
                ProductTypeID = $productTypeId,
                ProductName = $name,
                Article = $article,
                PartnerMinCost = $cost,
                MaterialTypeID = $materialTypeId
            WHERE ProductID = $id;
            """;
        AddProductParameters(command, product);
        command.Parameters.AddWithValue("$id", product.ProductID);
        command.ExecuteNonQuery();
    }

    public List<ProductWorkshopEditItem> GetProductWorkshopsForEdit(int productId)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT w.WorkshopID, w.Workshop, wt.WorkshopType, w.AmountPeopleDevelopment, pw.TimeDevelopment
            FROM ProductWorkshops pw
            INNER JOIN Workshops w ON w.WorkshopID = pw.WorkshopID
            INNER JOIN WorkshopTypes wt ON wt.WorkshopTypesID = w.WorkshopTypesID
            WHERE pw.ProductID = $productId
            ORDER BY wt.WorkshopType, w.Workshop;
            """;
        command.Parameters.AddWithValue("$productId", productId);
        using var reader = command.ExecuteReader();
        var result = new List<ProductWorkshopEditItem>();
        while (reader.Read())
        {
            result.Add(new ProductWorkshopEditItem
            {
                WorkshopID = reader.GetInt32(0),
                Workshop = reader.GetString(1),
                WorkshopType = reader.GetString(2),
                AmountPeopleDevelopment = reader.GetInt32(3),
                TimeDevelopment = reader.GetDouble(4)
            });
        }

        return result;
    }

    public void DeleteProduct(int id)
    {
        using var connection = OpenConnection();
        using var transaction = connection.BeginTransaction();
        try
        {
            using var deleteWorkshops = connection.CreateCommand();
            deleteWorkshops.Transaction = transaction;
            deleteWorkshops.CommandText = "DELETE FROM ProductWorkshops WHERE ProductID = $id;";
            deleteWorkshops.Parameters.AddWithValue("$id", id);
            deleteWorkshops.ExecuteNonQuery();

            using var deleteProduct = connection.CreateCommand();
            deleteProduct.Transaction = transaction;
            deleteProduct.CommandText = "DELETE FROM Products WHERE ProductID = $id;";
            deleteProduct.Parameters.AddWithValue("$id", id);
            deleteProduct.ExecuteNonQuery();

            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public List<string> GetProductTypeNames()
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT ProductType FROM ProductTypes ORDER BY ProductType;";
        using var reader = command.ExecuteReader();
        var result = new List<string> { "Все типы продукции" };
        while (reader.Read())
        {
            result.Add(reader.GetString(0));
        }

        return result;
    }

    public List<ProductTypeOption> GetProductTypes()
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT ProductTypeID, ProductType, ProductTypeCoeff FROM ProductTypes ORDER BY ProductType;";
        using var reader = command.ExecuteReader();
        var result = new List<ProductTypeOption>();
        while (reader.Read())
        {
            result.Add(new ProductTypeOption
            {
                ProductTypeID = reader.GetInt32(0),
                ProductType = reader.GetString(1),
                ProductTypeCoeff = reader.GetDouble(2)
            });
        }

        return result;
    }

    public List<MaterialTypeOption> GetMaterialTypes()
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT MaterialTypeID, MaterialType, RawPercentLost FROM MaterialTypes ORDER BY MaterialType;";
        using var reader = command.ExecuteReader();
        var result = new List<MaterialTypeOption>();
        while (reader.Read())
        {
            result.Add(new MaterialTypeOption
            {
                MaterialTypeID = reader.GetInt32(0),
                MaterialType = reader.GetString(1),
                RawPercentLost = reader.GetDouble(2)
            });
        }

        return result;
    }

    public List<ProductWorkshopListItem> GetProductWorkshops(int productId)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT w.WorkshopID, w.Workshop, wt.WorkshopType, w.AmountPeopleDevelopment, pw.TimeDevelopment
            FROM ProductWorkshops pw
            INNER JOIN Workshops w ON w.WorkshopID = pw.WorkshopID
            INNER JOIN WorkshopTypes wt ON wt.WorkshopTypesID = w.WorkshopTypesID
            WHERE pw.ProductID = $productId
            ORDER BY wt.WorkshopType, w.Workshop;
            """;
        command.Parameters.AddWithValue("$productId", productId);
        using var reader = command.ExecuteReader();
        var result = new List<ProductWorkshopListItem>();
        while (reader.Read())
        {
            result.Add(new ProductWorkshopListItem
            {
                WorkshopID = reader.GetInt32(0),
                Workshop = reader.GetString(1),
                WorkshopType = reader.GetString(2),
                AmountPeopleDevelopment = reader.GetInt32(3),
                TimeDevelopment = reader.GetDouble(4)
            });
        }

        return result;
    }

    public List<WorkshopListItem> GetWorkshops()
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT w.WorkshopID, w.Workshop, wt.WorkshopType, w.AmountPeopleDevelopment,
                   COUNT(pw.ProductID) AS ProductsCount
            FROM Workshops w
            INNER JOIN WorkshopTypes wt ON wt.WorkshopTypesID = w.WorkshopTypesID
            LEFT JOIN ProductWorkshops pw ON pw.WorkshopID = w.WorkshopID
            GROUP BY w.WorkshopID, w.Workshop, wt.WorkshopType, w.AmountPeopleDevelopment
            ORDER BY wt.WorkshopType, w.Workshop;
            """;
        using var reader = command.ExecuteReader();
        var result = new List<WorkshopListItem>();
        while (reader.Read())
        {
            result.Add(new WorkshopListItem
            {
                WorkshopID = reader.GetInt32(0),
                Workshop = reader.GetString(1),
                WorkshopType = reader.GetString(2),
                AmountPeopleDevelopment = reader.GetInt32(3),
                ProductsCount = reader.GetInt32(4)
            });
        }

        return result;
    }

    public List<ProductWorkshopEditItem> GetWorkshopOptions()
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT w.WorkshopID, w.Workshop, wt.WorkshopType, w.AmountPeopleDevelopment
            FROM Workshops w
            INNER JOIN WorkshopTypes wt ON wt.WorkshopTypesID = w.WorkshopTypesID
            ORDER BY wt.WorkshopType, w.Workshop;
            """;
        using var reader = command.ExecuteReader();
        var result = new List<ProductWorkshopEditItem>();
        while (reader.Read())
        {
            result.Add(new ProductWorkshopEditItem
            {
                WorkshopID = reader.GetInt32(0),
                Workshop = reader.GetString(1),
                WorkshopType = reader.GetString(2),
                AmountPeopleDevelopment = reader.GetInt32(3)
            });
        }

        return result;
    }

    private static User ReadUser(SqliteDataReader reader) => new()
    {
        Login = reader.GetString(0),
        Role = reader.GetString(1),
        FullName = reader.GetString(2),
        Password = reader.GetString(3)
    };

    private static Product ReadProduct(SqliteDataReader reader) => new()
    {
        ProductID = reader.GetInt32(0),
        ProductTypeID = reader.GetInt32(1),
        ProductName = reader.GetString(2),
        Article = reader.GetString(3),
        PartnerMinCost = reader.GetDecimal(4),
        MaterialTypeID = reader.GetInt32(5)
    };

    private static void AddProductParameters(SqliteCommand command, Product product)
    {
        command.Parameters.AddWithValue("$productTypeId", product.ProductTypeID);
        command.Parameters.AddWithValue("$name", product.ProductName.Trim());
        command.Parameters.AddWithValue("$article", product.Article.Trim());
        command.Parameters.AddWithValue("$cost", product.PartnerMinCost);
        command.Parameters.AddWithValue("$materialTypeId", product.MaterialTypeID);
    }

    private static int GetLastInsertRowId(SqliteConnection connection, SqliteTransaction transaction)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "SELECT last_insert_rowid();";
        return Convert.ToInt32(command.ExecuteScalar());
    }

    private static void ReplaceProductWorkshops(SqliteConnection connection, SqliteTransaction transaction, int productId, IReadOnlyList<ProductWorkshopEditItem> workshops)
    {
        using var deleteCommand = connection.CreateCommand();
        deleteCommand.Transaction = transaction;
        deleteCommand.CommandText = "DELETE FROM ProductWorkshops WHERE ProductID = $productId;";
        deleteCommand.Parameters.AddWithValue("$productId", productId);
        deleteCommand.ExecuteNonQuery();

        foreach (var workshop in workshops.Where(w => w.WorkshopID > 0 && w.TimeDevelopment > 0).GroupBy(w => w.WorkshopID).Select(g => g.First()))
        {
            using var insertCommand = connection.CreateCommand();
            insertCommand.Transaction = transaction;
            insertCommand.CommandText = """
                INSERT INTO ProductWorkshops (ProductID, WorkshopID, TimeDevelopment)
                VALUES ($productId, $workshopId, $timeDevelopment);
                """;
            insertCommand.Parameters.AddWithValue("$productId", productId);
            insertCommand.Parameters.AddWithValue("$workshopId", workshop.WorkshopID);
            insertCommand.Parameters.AddWithValue("$timeDevelopment", workshop.TimeDevelopment);
            insertCommand.ExecuteNonQuery();
        }
    }

    private SqliteConnection OpenConnection()
    {
        var connection = new SqliteConnection(_connectionString);
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA foreign_keys = ON;";
        command.ExecuteNonQuery();
        return connection;
    }

    private static void CreateSchema(SqliteConnection connection)
    {
        ExecuteNonQuery(connection, """
            CREATE TABLE IF NOT EXISTS Roles (
                RoleID INTEGER PRIMARY KEY,
                Role TEXT NOT NULL
            );
            """);

        ExecuteNonQuery(connection, """
            CREATE TABLE IF NOT EXISTS Users (
                Login TEXT PRIMARY KEY,
                RoleID INTEGER NOT NULL,
                FullName TEXT NOT NULL,
                Password TEXT NOT NULL,
                FOREIGN KEY (RoleID) REFERENCES Roles(RoleID)
            );
            """);

        ExecuteNonQuery(connection, """
            CREATE TABLE IF NOT EXISTS MaterialTypes (
                MaterialTypeID INTEGER PRIMARY KEY,
                MaterialType TEXT NOT NULL,
                RawPercentLost REAL NOT NULL
            );
            """);

        ExecuteNonQuery(connection, """
            CREATE TABLE IF NOT EXISTS ProductTypes (
                ProductTypeID INTEGER PRIMARY KEY,
                ProductType TEXT NOT NULL,
                ProductTypeCoeff REAL NOT NULL
            );
            """);

        ExecuteNonQuery(connection, """
            CREATE TABLE IF NOT EXISTS Products (
                ProductID INTEGER PRIMARY KEY,
                ProductTypeID INTEGER NOT NULL,
                ProductName TEXT NOT NULL,
                Article TEXT NOT NULL,
                PartnerMinCost REAL NOT NULL,
                MaterialTypeID INTEGER NOT NULL,
                FOREIGN KEY (ProductTypeID) REFERENCES ProductTypes(ProductTypeID),
                FOREIGN KEY (MaterialTypeID) REFERENCES MaterialTypes(MaterialTypeID)
            );
            """);

        ExecuteNonQuery(connection, """
            CREATE TABLE IF NOT EXISTS WorkshopTypes (
                WorkshopTypesID INTEGER PRIMARY KEY,
                WorkshopType TEXT NOT NULL
            );
            """);

        ExecuteNonQuery(connection, """
            CREATE TABLE IF NOT EXISTS Workshops (
                WorkshopID INTEGER PRIMARY KEY,
                Workshop TEXT NOT NULL,
                WorkshopTypesID INTEGER NOT NULL,
                AmountPeopleDevelopment INTEGER NOT NULL,
                FOREIGN KEY (WorkshopTypesID) REFERENCES WorkshopTypes(WorkshopTypesID)
            );
            """);

        ExecuteNonQuery(connection, """
            CREATE TABLE IF NOT EXISTS ProductWorkshops (
                ProductID INTEGER NOT NULL,
                WorkshopID INTEGER NOT NULL,
                TimeDevelopment REAL NOT NULL,
                PRIMARY KEY (ProductID, WorkshopID),
                FOREIGN KEY (ProductID) REFERENCES Products(ProductID),
                FOREIGN KEY (WorkshopID) REFERENCES Workshops(WorkshopID)
            );
            """);
    }

    private static void ExecuteNonQuery(SqliteConnection connection, string sql)
    {
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }
}

