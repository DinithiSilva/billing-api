# Running locally

1. Start SQL Server in Docker (choose your own local password):

   ```
   docker run -d --name billing-sql -e ACCEPT_EULA=Y -e MSSQL_SA_PASSWORD="<local password>" -p 1433:1433 mcr.microsoft.com/mssql/server:2022-latest
   ```

2. Restore the EF Core tool:

   ```
   dotnet tool restore
   ```

3. Store the local secrets with User Secrets (kept outside the repo, never committed-Option A only):

   ```
   dotnet user-secrets set "ApiKey:Key" "<any long random string>" --project src/BillingApi
   dotnet user-secrets set "ConnectionStrings:Billing" "Server=localhost,1433;Database=Billing;User Id=sa;Password=<local password>;TrustServerCertificate=True" --project src/BillingApi
   ```

4. Run the API (migrations are applied on startup in Development), using either option:

   **Option A: .NET SDK**

   ```
   dotnet run --project src/BillingApi --launch-profile http
   ```

   **Option B: Docker** (doesn't use User Secrets, so pass the values in; the quotes work in PowerShell and Bash)

   ```
   docker build -t billing-api .
   docker run --rm -p 5145:8080 -e ASPNETCORE_ENVIRONMENT=Development -e 'ApiKey__Key=<your key>' -e 'ConnectionStrings__Billing=Server=host.docker.internal,1433;Database=Billing;User Id=sa;Password=<local password>;TrustServerCertificate=True' billing-api
   ```

5. Open http://localhost:5145/swagger, click **Authorize**, and enter your API key.
   Health check: http://localhost:5145/health

## Adding a migration after changing the model

```
dotnet ef migrations add <Name> --project src/BillingApi -o Data/Migrations
```