# Stage 1: build the app with the full SDK
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/BillingApi/BillingApi.csproj src/BillingApi/
RUN dotnet restore src/BillingApi/BillingApi.csproj
COPY src/ src/
RUN dotnet publish src/BillingApi/BillingApi.csproj -c Release -o /app --no-restore

# Stage 2: run it on the smaller ASP.NET runtime
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "BillingApi.dll"]