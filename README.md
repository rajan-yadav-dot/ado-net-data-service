# ADO.NET Data Service with Caching and Web API

A reusable data access layer built with ADO.NET (connected and disconnected models), exposed through an ASP.NET Core Web API with in-memory caching.

## Features
- Repository class with CRUD using `SqlConnection` and `SqlCommand` (parameterized queries, prevents SQL injection)
- Disconnected data retrieval using `SqlDataAdapter` and `DataSet`
- Transaction handling (`PlaceOrder`): stock update + order insert, with commit and rollback
- 7 REST endpoints returning JSON
- Memory cache with configurable expiration (`Cache:ExpirationSeconds` in appsettings.json)

## Project Structure
- `Models/Product.cs` - Product model
- `Database/setup.sql` - SQL Server script (tables and sample data)
- `Repositories/ProductRepository.cs` - ADO.NET data access layer
- `Controllers/ProductsController.cs` - Web API endpoints and caching
- `Program.cs` - App startup and dependency injection
- `appsettings.json` - Connection string and cache settings

## API Endpoints
| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | /api/products | Get all products (cached) |
| GET | /api/products/{id} | Get one product |
| POST | /api/products | Add product |
| PUT | /api/products/{id} | Update product |
| DELETE | /api/products/{id} | Delete product |
| GET | /api/products/report | Products via DataSet (disconnected) |
| POST | /api/products/order | Place order (transaction) |

## How to Run
1. Run `Database/setup.sql` in SQL Server.
2. Update the connection string in `appsettings.json` if needed.
3. Run `dotnet run`.
