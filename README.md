A subscription billing REST API built with ASP.NET Core and .NET 10.
It manages customers, plans and subscriptions, and runs a monthly billing process that issues one invoice per active subscription.

Status: the core API works locally. Automated tests, containerisation and Azure deployment are next

Tech stack
.NET 10, ASP.NET Core Web API
Entity Framework Core 10 with migrations
SQL Server 2022(Docker for local development)
OpenAPI with Swagger UI


| Method | Path | Purpose |
|---|---|---|
| POST | `/customers` | Register a customer |
| GET | `/customers`, `/customers/{id}` | List or fetch customers |
| POST | `/plans` | Create a plan |
| GET | `/plans`, `/plans/{id}` | List or fetch plans |
| POST | `/subscriptions` | Subscribe a customer to a plan |
| GET | `/subscriptions/{id}` | Fetch a subscription |
| POST | `/subscriptions/{id}/change-plan` | Move to another plan |
| POST | `/subscriptions/{id}/cancel` | Cancel a subscription |
| POST | `/billing/run` | Issue invoices for a given month |
| GET | `/invoices?customerId={id}` | List a customer's invoices |
| POST | `/invoices/{id}/pay` | Record an invoice as paid |
| GET | `/health` | Health check, including the database |

- **Billing runs are safe to repeat.** Subscriptions already invoiced for the month are skipped, and a unique database index on subscription and period prevents duplicates if two runs overlap.
- **Invoices keep their own amount and currency.** Later plan changes don't alter past invoices.
- **Billing history is protected.** Cancelling keeps the subscription record, and foreign keys block cascade deletes.
- **Endpoints are secure by default.** A fallback authorization policy requires an API key unless an endpoint opts out.

Next Steps:
- Unit and integration tests with xUnit and Testcontainers
- Dockerfile
- Invoice events through Azure Service Bus, handled by an Azure Functio
-  Monitoring with Application Insights
-  Azure infrastructure
-  CI/CD pipeline that tests and deploys to Azure
