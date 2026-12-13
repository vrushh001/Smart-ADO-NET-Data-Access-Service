# Smart ADO.NET Data Access Service with Caching and RESTful Web API

A reusable data-access layer built with **C#, ADO.NET, SQL Server, ASP.NET Core Web API (.NET 8)** and **in-memory caching**.

## Features

- Connected ADO.NET access using `SqlConnection`, `SqlCommand` and `SqlDataReader`.
- Disconnected access using `SqlDataAdapter` and `DataSet`.
- Parameterized SQL commands for CRUD operations.
- SQL transactions that commit or roll back product and audit-log changes together.
- RESTful JSON API endpoints for product management.
- `IMemoryCache` caching for product lists and individual product records.
- Cache invalidation after create, update and delete operations.
- Swagger UI for API testing.

## Requirements

- .NET 8 SDK
- SQL Server Express / LocalDB / SQL Server
- Visual Studio 2022 or VS Code
- Optional: Postman

## Setup

1. Open SQL Server Management Studio (SSMS).
2. Run `Database/Database.sql` to create the database, tables and sample records.
3. Open `appsettings.json` and update `ConnectionStrings:DefaultConnection` for your SQL Server instance.
   - The included value uses Windows LocalDB: `(localdb)\\MSSQLLocalDB`.
4. Open a terminal in this project folder and run:

```bash
dotnet restore
dotnet run
```

5. Open the Swagger URL printed in the terminal (usually `https://localhost:<port>/swagger`).

## API Endpoints

Base route: `/api/products`

| Method | Endpoint | Description |
|---|---|---|
| GET | `/api/products` | Get all products (cached) |
| GET | `/api/products/{id}` | Get one product (cached) |
| POST | `/api/products` | Create a product |
| PUT | `/api/products/{id}` | Update a product |
| DELETE | `/api/products/{id}` | Delete a product |
| GET | `/api/products/datatable` | Get products through disconnected DataSet/DataTable access |

### Example POST body

```json
{
  "name": "Monitor",
  "description": "24-inch LED monitor",
  "price": 8999.00,
  "stock": 12
}
```

### Example PUT body

```json
{
  "name": "Monitor Pro",
  "description": "24-inch full HD LED monitor",
  "price": 9999.00,
  "stock": 8
}
```

## How caching works

- Product list uses the key `products:all`.
- A product uses the key `products:{id}`.
- Cache duration is configured in `appsettings.json` under `CacheSettings:DurationSeconds`.
- Successful create, update and delete operations clear the affected cache entries.

## Transaction handling

Create, update and delete operations use SQL transactions. Product changes and their corresponding `ProductLogs` audit records are committed together. If an operation fails, the transaction is rolled back.

## Project structure

```text
Smart-ADO-NET-Data-Access-Service/
├── Controllers/
│   └── ProductsController.cs
├── Data/
│   └── ProductRepository.cs
├── Database/
│   └── Database.sql
├── Models/
│   ├── Product.cs
│   ├── ProductCreateRequest.cs
│   └── ProductUpdateRequest.cs
├── Services/
│   └── ProductService.cs
├── appsettings.json
├── Program.cs
└── SmartAdoNetApi.csproj
```

## Notes

- This starter project uses SQL Server and .NET 8.
- Do not commit real database passwords or production secrets to GitHub.
- Configure a connection string that matches your local SQL Server installation.
