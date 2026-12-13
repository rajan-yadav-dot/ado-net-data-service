using System.Data;
using Microsoft.Data.SqlClient;
using AdoNetDataService.Models;

namespace AdoNetDataService.Repositories
{
    public class ProductRepository
    {
        private readonly string _connectionString;

        public ProductRepository(IConfiguration config)
        {
            _connectionString = config.GetConnectionString("ShopDb")
                ?? throw new InvalidOperationException("Connection string missing.");
        }

        // READ ALL (connected model)
        public List<Product> GetAll()
        {
            var list = new List<Product>();
            using var con = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand("SELECT Id, Name, Price, Stock FROM Products", con);
            con.Open();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new Product
                {
                    Id = reader.GetInt32(0),
                    Name = reader.GetString(1),
                    Price = reader.GetDecimal(2),
                    Stock = reader.GetInt32(3)
                });
            }
            return list;
        }

        // READ ONE
        public Product? GetById(int id)
        {
            using var con = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand(
                "SELECT Id, Name, Price, Stock FROM Products WHERE Id = @Id", con);
            cmd.Parameters.AddWithValue("@Id", id);
            con.Open();
            using var reader = cmd.ExecuteReader();
            if (!reader.Read()) return null;
            return new Product
            {
                Id = reader.GetInt32(0),
                Name = reader.GetString(1),
                Price = reader.GetDecimal(2),
                Stock = reader.GetInt32(3)
            };
        }

        // CREATE
        public int Add(Product p)
        {
            using var con = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand(
                @"INSERT INTO Products (Name, Price, Stock)
                  OUTPUT INSERTED.Id
                  VALUES (@Name, @Price, @Stock)", con);
            cmd.Parameters.AddWithValue("@Name", p.Name);
            cmd.Parameters.AddWithValue("@Price", p.Price);
            cmd.Parameters.AddWithValue("@Stock", p.Stock);
            con.Open();
            return (int)cmd.ExecuteScalar()!;
        }

        // UPDATE
        public bool Update(Product p)
        {
            using var con = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand(
                @"UPDATE Products
                  SET Name = @Name, Price = @Price, Stock = @Stock
                  WHERE Id = @Id", con);
            cmd.Parameters.AddWithValue("@Id", p.Id);
            cmd.Parameters.AddWithValue("@Name", p.Name);
            cmd.Parameters.AddWithValue("@Price", p.Price);
            cmd.Parameters.AddWithValue("@Stock", p.Stock);
            con.Open();
            return cmd.ExecuteNonQuery() > 0;
        }

        // DELETE
        public bool Delete(int id)
        {
            using var con = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand("DELETE FROM Products WHERE Id = @Id", con);
            cmd.Parameters.AddWithValue("@Id", id);
            con.Open();
            return cmd.ExecuteNonQuery() > 0;
        }

        // DISCONNECTED MODEL (SqlDataAdapter + DataSet)
        public DataSet GetProductsDataSet()
        {
            var ds = new DataSet();
            using var con = new SqlConnection(_connectionString);
            using var adapter = new SqlDataAdapter(
                "SELECT Id, Name, Price, Stock FROM Products", con);
            adapter.Fill(ds, "Products");
            return ds;
        }

        // TRANSACTION (Orders + Stock dono ek saath)
        public bool PlaceOrder(int productId, int quantity)
        {
            using var con = new SqlConnection(_connectionString);
            con.Open();
            using var tx = con.BeginTransaction();
            try
            {
                using var stockCmd = new SqlCommand(
                    @"UPDATE Products SET Stock = Stock - @Qty
                      WHERE Id = @Id AND Stock >= @Qty", con, tx);
                stockCmd.Parameters.AddWithValue("@Id", productId);
                stockCmd.Parameters.AddWithValue("@Qty", quantity);

                if (stockCmd.ExecuteNonQuery() == 0)
                {
                    tx.Rollback();
                    return false; // stock kam hai ya product nahi mila
                }

                using var orderCmd = new SqlCommand(
                    "INSERT INTO Orders (ProductId, Quantity) VALUES (@Id, @Qty)", con, tx);
                orderCmd.Parameters.AddWithValue("@Id", productId);
                orderCmd.Parameters.AddWithValue("@Qty", quantity);
                orderCmd.ExecuteNonQuery();

                tx.Commit();
                return true;
            }
            catch
            {
                tx.Rollback();
                throw;
            }
        }
    }
}
