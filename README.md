# Lab 10 - Product Management System (PMS) API

An ASP.NET Core Web API for managing products, backed by SQL Server and Entity Framework Core.

## Requirements
- .NET 10 SDK
- SQL Server LocalDB (or another SQL Server instance)

## Run
1. Open this project in Visual Studio or a terminal.
2. Check the `DefaultConnection` value in `appsettings.json` and change it for your SQL Server instance if needed.
3. Create the database/schema for the `Products` entity. This project does not include EF Core migrations or automatic database creation.
4. Run `dotnet restore` and then `dotnet run`.
5. In Development, Swagger UI is at `/swagger`; the OpenAPI document is at `/openapi/v1.json`.

## Product API
Base route: `/api/products`.

| Method | Route | Purpose |
|---|---|---|
| GET | `/api/products` | List products |
| GET | `/api/products/{id}` | Get one product |
| POST | `/api/products` | Create a product (multipart form data; image required) |
| PUT | `/api/products/{id}` | Update a product (multipart form data; image optional) |
| DELETE | `/api/products/{id}` | Delete a product |

For POST and PUT, send product fields as form fields and attach the image using the form field name `photo`. Supported image formats are JPG, JPEG, PNG and WEBP, with a 5 MB limit. The API validates both extension and file signature.

Images are stored under `wwwroot/uploads` and served as static files. Do not commit real credentials or production secrets. Generated `bin/` and `obj/` folders are excluded from source control.
