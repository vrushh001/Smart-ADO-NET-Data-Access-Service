using System.Data;
using Microsoft.Data.SqlClient;
using SmartAdoNetApi.Models;

namespace SmartAdoNetApi.Data;

/// <summary>
/// ADO.NET data layer. CRUD uses parameterized SqlCommand objects.
/// GetAllDataSet demonstrates the disconnected SqlDataAdapter/DataSet model.
/// </summary>
public sealed class ProductRepository
{
    private readonly string _connectionString;

    public ProductRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("DefaultConnection is missing.");
    }

    public List<Product> GetAll()
    {
        var products = new List<Product>();
        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand(
            "SELECT Id, Name, Description, Price, Stock, CreatedAt FROM dbo.Products ORDER BY Id DESC;",
            connection);

        connection.Open();
        using var reader = command.ExecuteReader();
        while (reader.Read())
            products.Add(MapProduct(reader));

        return products;
    }

    public Product? GetById(int id)
    {
        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand(
            "SELECT Id, Name, Description, Price, Stock, CreatedAt FROM dbo.Products WHERE Id = @Id;",
            connection);
        command.Parameters.Add("@Id", SqlDbType.Int).Value = id;

        connection.Open();
        using var reader = command.ExecuteReader();
        return reader.Read() ? MapProduct(reader) : null;
    }

    // A transaction keeps the product and its audit entry consistent.
    public Product Create(ProductCreateRequest request)
    {
        using var connection = new SqlConnection(_connectionString);
        connection.Open();
        using var transaction = connection.BeginTransaction();

        try
        {
            const string insertSql = """
                INSERT INTO dbo.Products (Name, Description, Price, Stock)
                OUTPUT INSERTED.Id, INSERTED.Name, INSERTED.Description,
                       INSERTED.Price, INSERTED.Stock, INSERTED.CreatedAt
                VALUES (@Name, @Description, @Price, @Stock);
                """;

            Product created;
            using (var command = new SqlCommand(insertSql, connection, transaction))
            {
                AddProductParameters(command, request.Name, request.Description, request.Price, request.Stock);
                using var reader = command.ExecuteReader();
                reader.Read();
                created = MapProduct(reader);
            }

            using (var logCommand = new SqlCommand(
                "INSERT INTO dbo.ProductLogs (ProductId, Action, Details) VALUES (@ProductId, @Action, @Details);",
                connection, transaction))
            {
                logCommand.Parameters.Add("@ProductId", SqlDbType.Int).Value = created.Id;
                logCommand.Parameters.Add("@Action", SqlDbType.NVarChar, 20).Value = "CREATE";
                logCommand.Parameters.Add("@Details", SqlDbType.NVarChar, 500).Value = $"Created product: {created.Name}";
                logCommand.ExecuteNonQuery();
            }

            transaction.Commit();
            return created;
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public bool Update(int id, ProductUpdateRequest request)
    {
        using var connection = new SqlConnection(_connectionString);
        connection.Open();
        using var transaction = connection.BeginTransaction();

        try
        {
            const string sql = """
                UPDATE dbo.Products
                SET Name = @Name, Description = @Description, Price = @Price, Stock = @Stock
                WHERE Id = @Id;
                """;

            int affected;
            using (var command = new SqlCommand(sql, connection, transaction))
            {
                AddProductParameters(command, request.Name, request.Description, request.Price, request.Stock);
                command.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                affected = command.ExecuteNonQuery();
            }

            if (affected > 0)
            {
                using var logCommand = new SqlCommand(
                    "INSERT INTO dbo.ProductLogs (ProductId, Action, Details) VALUES (@ProductId, @Action, @Details);",
                    connection, transaction);
                logCommand.Parameters.Add("@ProductId", SqlDbType.Int).Value = id;
                logCommand.Parameters.Add("@Action", SqlDbType.NVarChar, 20).Value = "UPDATE";
                logCommand.Parameters.Add("@Details", SqlDbType.NVarChar, 500).Value = $"Updated product: {request.Name}";
                logCommand.ExecuteNonQuery();
            }

            transaction.Commit();
            return affected > 0;
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public bool Delete(int id)
    {
        using var connection = new SqlConnection(_connectionString);
        connection.Open();
        using var transaction = connection.BeginTransaction();

        try
        {
            int affected;
            using (var command = new SqlCommand("DELETE FROM dbo.Products WHERE Id = @Id;", connection, transaction))
            {
                command.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                affected = command.ExecuteNonQuery();
            }

            if (affected > 0)
            {
                using var logCommand = new SqlCommand(
                    "INSERT INTO dbo.ProductLogs (ProductId, Action, Details) VALUES (@ProductId, @Action, @Details);",
                    connection, transaction);
                logCommand.Parameters.Add("@ProductId", SqlDbType.Int).Value = id;
                logCommand.Parameters.Add("@Action", SqlDbType.NVarChar, 20).Value = "DELETE";
                logCommand.Parameters.Add("@Details", SqlDbType.NVarChar, 500).Value = $"Deleted product ID {id}";
                logCommand.ExecuteNonQuery();
            }

            transaction.Commit();
            return affected > 0;
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    // Disconnected model: adapter fills a DataSet, then the connection is closed.
    public DataSet GetAllDataSet()
    {
        using var connection = new SqlConnection(_connectionString);
        using var adapter = new SqlDataAdapter(
            "SELECT Id, Name, Description, Price, Stock, CreatedAt FROM dbo.Products ORDER BY Id DESC;",
            connection);
        var dataSet = new DataSet("ProductData");
        adapter.Fill(dataSet, "Products");
        return dataSet;
    }

    private static void AddProductParameters(SqlCommand command, string name, string? description, decimal price, int stock)
    {
        command.Parameters.Add("@Name", SqlDbType.NVarChar, 100).Value = name;
        command.Parameters.Add("@Description", SqlDbType.NVarChar, 500).Value =
            (object?)description ?? DBNull.Value;
        var priceParameter = command.Parameters.Add("@Price", SqlDbType.Decimal);
        priceParameter.Precision = 18;
        priceParameter.Scale = 2;
        priceParameter.Value = price;
        command.Parameters.Add("@Stock", SqlDbType.Int).Value = stock;
    }

    private static Product MapProduct(SqlDataReader reader) => new()
    {
        Id = reader.GetInt32(reader.GetOrdinal("Id")),
        Name = reader.GetString(reader.GetOrdinal("Name")),
        Description = reader.IsDBNull(reader.GetOrdinal("Description"))
            ? null : reader.GetString(reader.GetOrdinal("Description")),
        Price = reader.GetDecimal(reader.GetOrdinal("Price")),
        Stock = reader.GetInt32(reader.GetOrdinal("Stock")),
        CreatedAt = reader.GetDateTime(reader.GetOrdinal("CreatedAt"))
    };
}
