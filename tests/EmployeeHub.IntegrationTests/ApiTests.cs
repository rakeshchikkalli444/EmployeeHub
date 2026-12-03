using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using EmployeeHub.Application;
using EmployeeHub.Application.Auth;
using EmployeeHub.Application.Common;
using EmployeeHub.Application.Departments;
using EmployeeHub.Application.Employees;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace EmployeeHub.IntegrationTests;

/// <summary>Boots the real API in memory against a throw-away SQLite file.
/// Tests the full pipeline: routing, auth, validation, EF Core and the error handler.</summary>
public class ApiFactory : WebApplicationFactory<Program>
{
    private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"employeehub-test-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default", $"Data Source={_dbPath}");
        builder.UseSetting("RateLimiting:LoginPermitLimit", "1000");
        builder.UseSetting("Jwt:Key", "integration-test-signing-key-0123456789abcdef");
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        try { File.Delete(_dbPath); } catch (IOException) { /* best effort */ }
    }
}

public class ApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private async Task<HttpClient> ClientAs(string user, string password)
    {
        var client = factory.CreateClient();
        var login = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(user, password));
        login.EnsureSuccessStatusCode();
        var auth = await login.Content.ReadFromJsonAsync<AuthResponse>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.AccessToken);
        return client;
    }

    private Task<HttpClient> Admin() => ClientAs("admin", "Admin@123");

    [Fact]
    public async Task Health_IsHealthy()
    {
        var response = await factory.CreateClient().GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Employees_WithoutToken_Returns401()
    {
        var response = await factory.CreateClient().GetAsync("/api/employees");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_WrongPassword_Returns401()
    {
        var response = await factory.CreateClient().PostAsJsonAsync("/api/auth/login", new LoginRequest("admin", "nope"));
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Search_ReturnsPagedSeedData()
    {
        var client = await Admin();
        var page = await client.GetFromJsonAsync<PagedResult<EmployeeDto>>("/api/employees?pageSize=5&sortBy=salary&descending=true");

        Assert.NotNull(page);
        Assert.Equal(5, page.Items.Count);
        Assert.True(page.TotalCount > 5);
        Assert.True(page.Items[0].Salary >= page.Items[1].Salary);
    }

    [Fact]
    public async Task Crud_FullLifecycle()
    {
        var client = await Admin();
        var departments = await client.GetFromJsonAsync<List<DepartmentDto>>("/api/departments");
        var deptId = departments!.First().Id;

        // Create → 201 + Location
        var create = new CreateEmployeeDto("Test", "Person", "test.person@example.com", null, "Tester", 1234, DateTime.UtcNow.Date, deptId, null);
        var created = await client.PostAsJsonAsync("/api/employees", create);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.NotNull(created.Headers.Location);
        var employee = await created.Content.ReadFromJsonAsync<EmployeeDto>();

        // Duplicate email → 409
        var duplicate = await client.PostAsJsonAsync("/api/employees", create);
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);

        // Update → 204
        var update = new UpdateEmployeeDto("Test", "Renamed", employee!.Email, null, "Senior Tester", 2000, employee.HireDate, deptId, null, employee.Version);
        Assert.Equal(HttpStatusCode.NoContent, (await client.PutAsJsonAsync($"/api/employees/{employee.Id}", update)).StatusCode);

        // Same update again with the old Version → 409 (optimistic concurrency)
        Assert.Equal(HttpStatusCode.Conflict, (await client.PutAsJsonAsync($"/api/employees/{employee.Id}", update)).StatusCode);

        // Delete → 204, then 404
        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"/api/employees/{employee.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/employees/{employee.Id}")).StatusCode);
    }

    [Fact]
    public async Task Create_InvalidBody_Returns400WithFieldErrors()
    {
        var client = await Admin();
        var bad = new CreateEmployeeDto("", "X", "not-an-email", null, "Dev", -5, DateTime.UtcNow, 1, null);

        var response = await client.PostAsJsonAsync("/api/employees", bad);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("Email", body);
        Assert.Contains("Salary", body);
    }

    [Fact]
    public async Task Viewer_CannotCreateOrDelete_Returns403()
    {
        var viewer = await ClientAs("viewer", "Viewer@123");
        var create = new CreateEmployeeDto("V", "W", "v.w@example.com", null, "Dev", 1, DateTime.UtcNow.Date, 1, null);

        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.PostAsJsonAsync("/api/employees", create)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.DeleteAsync("/api/employees/1")).StatusCode);
    }

    [Fact]
    public async Task Hr_CanCreate_ButCannotDelete()
    {
        var hr = await ClientAs("hr", "Hr@12345");
        var create = new CreateEmployeeDto("Hr", "Created", "hr.created@example.com", null, "Dev", 1, DateTime.UtcNow.Date, 1, null);

        Assert.Equal(HttpStatusCode.Created, (await hr.PostAsJsonAsync("/api/employees", create)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await hr.DeleteAsync("/api/employees/1")).StatusCode);
    }

    [Fact]
    public async Task DeleteDepartment_WithEmployees_Returns409()
    {
        var client = await Admin();
        var response = await client.DeleteAsync("/api/departments/1");
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Refresh_RotatesToken()
    {
        var client = factory.CreateClient();
        var first = await (await client.PostAsJsonAsync("/api/auth/login", new LoginRequest("hr", "Hr@12345"))).Content.ReadFromJsonAsync<AuthResponse>();

        var refreshed = await client.PostAsJsonAsync("/api/auth/refresh", new RefreshRequest(first!.RefreshToken));
        Assert.Equal(HttpStatusCode.OK, refreshed.StatusCode);

        // The old refresh token is single-use.
        var reused = await client.PostAsJsonAsync("/api/auth/refresh", new RefreshRequest(first.RefreshToken));
        Assert.Equal(HttpStatusCode.Unauthorized, reused.StatusCode);
    }

    [Fact]
    public async Task Dashboard_ReturnsStats()
    {
        var client = await Admin();
        var dashboard = await client.GetFromJsonAsync<DashboardDto>("/api/dashboard");
        Assert.True(dashboard!.TotalEmployees > 0);
        Assert.NotEmpty(dashboard.ByDepartment);
    }
}
