# Multi-stage build: the SDK image compiles, the small runtime image runs.
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copy project files first so `dotnet restore` is cached when only code changes.
COPY EmployeeHub.sln ./
COPY src/EmployeeHub.Domain/EmployeeHub.Domain.csproj src/EmployeeHub.Domain/
COPY src/EmployeeHub.Application/EmployeeHub.Application.csproj src/EmployeeHub.Application/
COPY src/EmployeeHub.Infrastructure/EmployeeHub.Infrastructure.csproj src/EmployeeHub.Infrastructure/
COPY src/EmployeeHub.Api/EmployeeHub.Api.csproj src/EmployeeHub.Api/
RUN dotnet restore src/EmployeeHub.Api/EmployeeHub.Api.csproj

COPY src/ src/
RUN dotnet publish src/EmployeeHub.Api/EmployeeHub.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app
COPY --from=build /app .
RUN mkdir -p /app/data && chown -R app:app /app
USER app
ENV ASPNETCORE_URLS=http://+:8080 \
    ConnectionStrings__Default="Data Source=/app/data/employeehub.db"
EXPOSE 8080
ENTRYPOINT ["dotnet", "EmployeeHub.Api.dll"]
