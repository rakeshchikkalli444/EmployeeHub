using EmployeeHub.Application.Common;
using EmployeeHub.Application.Employees;
using EmployeeHub.Domain.Entities;
using Moq;

namespace EmployeeHub.UnitTests;

public class EmployeeServiceTests
{
    private readonly Mock<IEmployeeRepository> _repo = new();
    private readonly EmployeeService _sut;
    private static readonly CancellationToken Ct = CancellationToken.None;

    public EmployeeServiceTests()
    {
        _sut = new EmployeeService(_repo.Object);
        _repo.Setup(r => r.DepartmentExistsAsync(It.IsAny<int>(), Ct)).ReturnsAsync(true);
    }

    private static CreateEmployeeDto NewDto(string email = "  New.Person@Test.com ") =>
        new("  New ", " Person ", email, null, "Developer", 1000, new DateTime(2025, 1, 1), 1, null);

    [Fact]
    public async Task CreateAsync_DuplicateEmail_ThrowsConflict_AndDoesNotSave()
    {
        _repo.Setup(r => r.EmailExistsAsync("new.person@test.com", null, Ct)).ReturnsAsync(true);

        await Assert.ThrowsAsync<ConflictException>(() => _sut.CreateAsync(NewDto(), Ct));

        _repo.Verify(r => r.Add(It.IsAny<Employee>()), Times.Never);
        _repo.Verify(r => r.SaveChangesAsync(Ct), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_UnknownDepartment_ThrowsNotFound()
    {
        _repo.Setup(r => r.DepartmentExistsAsync(1, Ct)).ReturnsAsync(false);

        await Assert.ThrowsAsync<NotFoundException>(() => _sut.CreateAsync(NewDto(), Ct));
    }

    [Fact]
    public async Task CreateAsync_Valid_TrimsAndNormalizesEmail_ThenSaves()
    {
        Employee? added = null;
        _repo.Setup(r => r.Add(It.IsAny<Employee>())).Callback<Employee>(e => { e.Id = 42; added = e; });
        _repo.Setup(r => r.GetByIdAsync(42, Ct)).ReturnsAsync(() => added);

        var result = await _sut.CreateAsync(NewDto(), Ct);

        Assert.Equal("new.person@test.com", result.Email);
        Assert.Equal("New", result.FirstName);
        Assert.Equal("Person", result.LastName);
        _repo.Verify(r => r.SaveChangesAsync(Ct), Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_StaleVersion_ThrowsConflict()
    {
        var existing = new Employee { Id = 5, Version = Guid.NewGuid(), DepartmentId = 1 };
        _repo.Setup(r => r.GetByIdAsync(5, Ct)).ReturnsAsync(existing);
        var dto = new UpdateEmployeeDto("A", "B", "a@b.com", null, "Dev", 1, DateTime.Today, 1, null, Guid.NewGuid());

        var ex = await Assert.ThrowsAsync<ConflictException>(() => _sut.UpdateAsync(5, dto, Ct));
        Assert.Contains("modified by another user", ex.Message);
    }

    [Fact]
    public async Task UpdateAsync_SelfAsManager_ThrowsConflict()
    {
        var version = Guid.NewGuid();
        _repo.Setup(r => r.GetByIdAsync(5, Ct)).ReturnsAsync(new Employee { Id = 5, Version = version });
        var dto = new UpdateEmployeeDto("A", "B", "a@b.com", null, "Dev", 1, DateTime.Today, 1, ManagerId: 5, version);

        await Assert.ThrowsAsync<ConflictException>(() => _sut.UpdateAsync(5, dto, Ct));
    }

    [Fact]
    public async Task UpdateAsync_Valid_ChangesFields_AndRotatesVersion()
    {
        var version = Guid.NewGuid();
        var existing = new Employee { Id = 5, FirstName = "Old", Version = version, DepartmentId = 1 };
        _repo.Setup(r => r.GetByIdAsync(5, Ct)).ReturnsAsync(existing);
        var dto = new UpdateEmployeeDto("New", "Name", "x@y.com", null, "Lead", 99, DateTime.Today, 2, null, version);

        await _sut.UpdateAsync(5, dto, Ct);

        Assert.Equal("New", existing.FirstName);
        Assert.Equal(2, existing.DepartmentId);
        Assert.NotEqual(version, existing.Version);
        _repo.Verify(r => r.SaveChangesAsync(Ct), Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_IsSoftDelete()
    {
        var existing = new Employee { Id = 7, IsActive = true };
        _repo.Setup(r => r.GetByIdAsync(7, Ct)).ReturnsAsync(existing);

        await _sut.DeleteAsync(7, Ct);

        Assert.False(existing.IsActive);
    }

    [Fact]
    public async Task GetByIdAsync_Missing_ThrowsNotFound()
    {
        _repo.Setup(r => r.GetByIdAsync(99, Ct)).ReturnsAsync((Employee?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => _sut.GetByIdAsync(99, Ct));
    }

    [Theory]
    [InlineData(0, 0, 1, 1)]
    [InlineData(-5, 500, 1, EmployeeService.MaxPageSize)]
    [InlineData(3, 20, 3, 20)]
    public async Task SearchAsync_ClampsPaging(int page, int pageSize, int expectedPage, int expectedSize)
    {
        _repo.Setup(r => r.SearchAsync(It.IsAny<EmployeeQuery>(), Ct)).ReturnsAsync((new List<Employee>(), 0));

        var result = await _sut.SearchAsync(new EmployeeQuery { Page = page, PageSize = pageSize }, Ct);

        Assert.Equal(expectedPage, result.Page);
        Assert.Equal(expectedSize, result.PageSize);
        _repo.Verify(r => r.SearchAsync(It.Is<EmployeeQuery>(q => q.Page == expectedPage && q.PageSize == expectedSize), Ct));
    }
}
