# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy csproj files first for layer caching
COPY src/FlowCare.Domain/FlowCare.Domain.csproj FlowCare.Domain/
COPY src/FlowCare.Application/FlowCare.Application.csproj FlowCare.Application/
COPY src/FlowCare.Infrastructure/FlowCare.Infrastructure.csproj FlowCare.Infrastructure/
COPY src/FlowCare.API/FlowCare.API.csproj FlowCare.API/

# Restore dependencies
RUN dotnet restore FlowCare.API/FlowCare.API.csproj

# Copy all source code
COPY src/FlowCare.Domain/ FlowCare.Domain/
COPY src/FlowCare.Application/ FlowCare.Application/
COPY src/FlowCare.Infrastructure/ FlowCare.Infrastructure/
COPY src/FlowCare.API/ FlowCare.API/

# Publish
RUN dotnet publish FlowCare.API/FlowCare.API.csproj -c Release -o /app/publish

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

# Install Kerberos library required by Npgsql for PostgreSQL connections
RUN apt-get update && apt-get install -y --no-install-recommends libgssapi-krb5-2 && rm -rf /var/lib/apt/lists/*

COPY --from=build /app/publish .

EXPOSE 8080

ENTRYPOINT ["dotnet", "FlowCare.API.dll"]
