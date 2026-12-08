using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using Microsoft.Data.Sqlite;

namespace PracticeShop;

internal sealed class ShopDatabase
{
    private readonly string connectionString;

    public string DataFolder { get; }

    public ShopDatabase()
    {
        string appFolder = AppContext.BaseDirectory;
        DataFolder = Path.Combine(appFolder, "data");
        Directory.CreateDirectory(DataFolder);
        var databasePath = Path.Combine(DataFolder, "shop.db");
        if (!File.Exists(databasePath))
        {
            var source = Path.Combine(appFolder, "Assets", "products");
            var target = Directory.CreateDirectory(Path.Combine(DataFolder, "products")).FullName;
            foreach (string path in Directory.EnumerateFiles(source))
            {
                string image = Path.Combine(target, Path.GetFileName(path));
                if (!File.Exists(image))
                {
                    File.Copy(path, image);
                }
            }
            string staged = Path.Combine(DataFolder, $"seed-{Guid.NewGuid():N}.db");
            try
            {
                File.Copy(Path.Combine(appFolder, "Seed", "initial.db"), staged);
                File.Move(staged, databasePath);
            }
            finally
            {
                File.Delete(staged);
            }
        }

        connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            Mode = SqliteOpenMode.ReadWrite,
            ForeignKeys = true,
            DefaultTimeout = 5
        }.ToString();
    }

    public UserSession? SignIn(string login, string password)
    {
        using var connection = Open();
        using var command = Command(connection, null, """
            SELECT role_id, full_name, password_salt, password_hash
            FROM users WHERE login = $login
            """, ("$login", login.Trim()));
        using var reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }
        const int iterations = 600000;
        byte[] expected = Convert.FromHexString(reader.GetString(3));
        byte[] actual = Rfc2898DeriveBytes.Pbkdf2(password, Convert.FromHexString(reader.GetString(2)),
            iterations, HashAlgorithmName.SHA256, expected.Length);
        if (!CryptographicOperations.FixedTimeEquals(expected, actual))
        {
            return null;
        }
        Role role = reader.GetInt32(0) switch
        {
            1 => Role.Administrator,
            2 => Role.Manager,
            3 => Role.Customer,
            _ => throw new InvalidDataException("Неизвестная роль пользователя.")
        };
        return new UserSession(role, reader.GetString(1));
    }

    public List<Product> Products()
    {
        using var connection = Open();
        using var command = Command(connection, null, """
            SELECT p.id, p.sku, p.name, u.id, u.name, p.price_minor, s.id, s.name,
                   m.id, m.name, c.id, c.name, p.discount_bp, p.stock, p.description, p.image_path
            FROM products p
            JOIN units u ON u.id = p.unit_id
            JOIN suppliers s ON s.id = p.supplier_id
            JOIN manufacturers m ON m.id = p.manufacturer_id
            JOIN categories c ON c.id = p.category_id
            ORDER BY p.id
            """);
        using var reader = command.ExecuteReader();
        var result = new List<Product>();
        while (reader.Read())
        {
            result.Add(new Product(reader.GetInt32(0), reader.GetString(1), reader.GetString(2),
                ReadLookup(reader, 3), reader.GetInt64(5), ReadLookup(reader, 6), ReadLookup(reader, 8),
                ReadLookup(reader, 10), reader.GetInt32(12), reader.GetInt32(13), reader.GetString(14),
                reader.IsDBNull(15) ? null : reader.GetString(15)));
        }
        return result;
    }

    public List<Lookup> Categories() => Options("SELECT id, name FROM categories ORDER BY name");
    public List<Lookup> Manufacturers() => Options("SELECT id, name FROM manufacturers ORDER BY name");
    public List<Lookup> Suppliers() => Options("SELECT id, name FROM suppliers ORDER BY name");
    public List<Lookup> Units() => Options("SELECT id, name FROM units ORDER BY name");
    public List<Lookup> PickupPoints() => Options("SELECT id, address FROM pickup_points ORDER BY id");
    public List<Lookup> OrderStatuses() => Options("SELECT id, name FROM order_statuses ORDER BY id");

    /// <summary>Сохраняет карточку товара внутри транзакции.</summary>
    /// <param name="user">Пользователь, выполняющий сохранение.</param>
    /// <param name="productId">Код изменяемой записи или null для новой карточки.</param>
    /// <param name="draft">Проверенные значения полей карточки.</param>
    public void SaveProduct(UserSession user, int? productId, ProductDraft draft)
    {
        RequireAdministrator(user);
        using var connection = Open();
        using var transaction = connection.BeginTransaction(deferred: false);
        using var duplicate = Command(connection, transaction,
            "SELECT 1 FROM products WHERE sku = $sku AND id != $id",
            ("$sku", draft.Sku), ("$id", productId ?? 0));
        if (duplicate.ExecuteScalar() is not null)
        {
            throw new ValidationException("Такой артикул уже есть. Укажите уникальный артикул.");
        }
        string sql = productId is null
            ? """
                INSERT INTO products
                    (id, sku, name, unit_id, price_minor, supplier_id, manufacturer_id, category_id,
                     discount_bp, stock, description, image_path)
                SELECT IFNULL(MAX(id), 0) + 1, $sku, $name, $unit, $price, $supplier, $maker, $category,
                       $discount, $stock, $description, $image
                FROM products
                """
            : """
                UPDATE products
                SET sku=$sku, name=$name, unit_id=$unit, price_minor=$price, supplier_id=$supplier,
                    manufacturer_id=$maker, category_id=$category, discount_bp=$discount, stock=$stock,
                    description=$description, image_path=$image
                WHERE id=$id
                """;
        var parameters = new List<(string, object?)>
        {
            ("$sku", draft.Sku), ("$name", draft.Name), ("$unit", draft.Unit.Id), ("$price", draft.PriceMinor),
            ("$supplier", draft.Supplier.Id), ("$maker", draft.Manufacturer.Id), ("$category", draft.Category.Id),
            ("$discount", draft.DiscountBp), ("$stock", draft.Stock), ("$description", draft.Description),
            ("$image", draft.ImagePath)
        };
        if (productId.HasValue)
        {
            parameters.Add(("$id", productId.Value));
        }
        using var command = Command(connection, transaction, sql, parameters.ToArray());
        RequireChanged(command.ExecuteNonQuery(), "Товар");
        transaction.Commit();
    }

    public void DeleteProduct(UserSession user, int id)
    {
        RequireAdministrator(user);
        using var connection = Open();
        using var transaction = connection.BeginTransaction(deferred: false);
        using var reference = Command(connection, transaction,
            "SELECT 1 FROM order_items WHERE product_id = $id LIMIT 1", ("$id", id));
        if (reference.ExecuteScalar() is not null)
        {
            throw new ValidationException("Этот товар входит в заказ. Откройте список заказов и проверьте его состав.");
        }
        using var command = Command(connection, transaction, "DELETE FROM products WHERE id = $id", ("$id", id));
        RequireChanged(command.ExecuteNonQuery(), "Товар");
        transaction.Commit();
    }

    public bool IsImageUsed(string imagePath)
    {
        using var connection = Open();
        using var command = Command(connection, null,
            "SELECT 1 FROM products WHERE image_path = $path LIMIT 1", ("$path", imagePath));
        return command.ExecuteScalar() is not null;
    }

    public List<Order> Orders(UserSession user)
    {
        if (!user.CanBrowseOrders)
        {
            throw new ValidationException("Список заказов доступен менеджеру и администратору.");
        }
        using var connection = Open();
        using var command = Command(connection, null, """
            SELECT o.id, o.order_date, o.pickup_date, pp.id, pp.address, s.id, s.name,
                   p.id, p.sku, i.quantity
            FROM orders o
            JOIN pickup_points pp ON pp.id = o.pickup_id
            JOIN order_statuses s ON s.id = o.status_id
            LEFT JOIN order_items i ON i.order_id = o.id
            LEFT JOIN products p ON p.id = i.product_id
            ORDER BY o.id, p.id
            """);
        using var reader = command.ExecuteReader();
        var result = new List<Order>();
        Order? order = null;
        while (reader.Read())
        {
            int id = reader.GetInt32(0);
            if (order?.Id != id)
            {
                order = new Order(id, ReadDate(reader, 1), ReadDate(reader, 2),
                    ReadLookup(reader, 3), ReadLookup(reader, 5), []);
                result.Add(order);
            }
            if (!reader.IsDBNull(7))
            {
                order!.Items.Add(new OrderItem(reader.GetInt32(7), reader.GetString(8), reader.GetInt32(9)));
            }
        }
        return result;
    }

    /// <summary>Сохраняет реквизиты и позиции заказа одной транзакцией.</summary>
    /// <param name="user">Текущий администратор.</param>
    /// <param name="orderId">Номер изменяемого заказа или null для нового заказа.</param>
    /// <param name="draft">Реквизиты и позиции заказа.</param>
    public void SaveOrder(UserSession user, int? orderId, OrderDraft draft)
    {
        RequireAdministrator(user);
        using var connection = Open();
        using var transaction = connection.BeginTransaction(deferred: false);
        if (orderId is null)
        {
            using var next = Command(connection, transaction, "SELECT IFNULL(MAX(id), 0) + 1 FROM orders");
            orderId = Convert.ToInt32(next.ExecuteScalar(), CultureInfo.InvariantCulture);
            using var insert = Command(connection, transaction, """
                INSERT INTO orders (id, order_date, pickup_date, pickup_id, status_id)
                VALUES ($id, $ordered, $pickup, $point, $status)
                """, OrderParameters(orderId.Value, draft));
            insert.ExecuteNonQuery();
        }
        else
        {
            using var update = Command(connection, transaction, """
                UPDATE orders SET order_date=$ordered, pickup_date=$pickup, pickup_id=$point, status_id=$status
                WHERE id=$id
                """, OrderParameters(orderId.Value, draft));
            RequireChanged(update.ExecuteNonQuery(), "Заказ");
            using var clear = Command(connection, transaction, "DELETE FROM order_items WHERE order_id = $id", ("$id", orderId));
            clear.ExecuteNonQuery();
        }
        foreach (OrderItem item in draft.Items)
        {
            using var insertItem = Command(connection, transaction, """
                INSERT INTO order_items (order_id, product_id, quantity)
                VALUES ($order, $product, $quantity)
                """, ("$order", orderId.Value), ("$product", item.ProductId), ("$quantity", item.Quantity));
            insertItem.ExecuteNonQuery();
        }
        transaction.Commit();
    }

    public void DeleteOrder(UserSession user, int id)
    {
        RequireAdministrator(user);
        using var connection = Open();
        using var command = Command(connection, null, "DELETE FROM orders WHERE id = $id", ("$id", id));
        RequireChanged(command.ExecuteNonQuery(), "Заказ");
    }

    private List<Lookup> Options(string sql)
    {
        using var connection = Open();
        using var command = Command(connection, null, sql);
        using var reader = command.ExecuteReader();
        var options = new List<Lookup>();
        while (reader.Read())
        {
            options.Add(ReadLookup(reader, 0));
        }
        return options;
    }

    private SqliteConnection Open()
    {
        var connection = new SqliteConnection(connectionString);
        try
        {
            connection.Open();
            return connection;
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }

    private static void RequireAdministrator(UserSession user)
    {
        if (!user.CanManage)
        {
            throw new ValidationException("Изменять данные может только администратор.");
        }
    }

    private static void RequireChanged(int rows, string entity)
    {
        if (rows != 1)
        {
            throw new ValidationException($"{entity} уже удалён. Обновите список.");
        }
    }

    private static Lookup ReadLookup(SqliteDataReader reader, int start) =>
        new(reader.GetInt32(start), reader.GetString(start + 1));

    private static DateTime ReadDate(SqliteDataReader reader, int index) =>
        DateTime.ParseExact(reader.GetString(index), "yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static (string, object?)[] OrderParameters(int id, OrderDraft draft) =>
    [
        ("$id", id), ("$ordered", draft.OrderDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)),
        ("$pickup", draft.PickupDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)),
        ("$point", draft.PickupPoint.Id), ("$status", draft.Status.Id)
    ];

    private static SqliteCommand Command(SqliteConnection connection, SqliteTransaction? transaction,
        string sql, params (string Name, object? Value)[] parameters)
    {
        var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value ?? DBNull.Value);
        }
        return command;
    }
}
