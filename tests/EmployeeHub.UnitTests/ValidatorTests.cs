using EmployeeHub.Application.Departments;
using EmployeeHub.Application.Employees;

namespace EmployeeHub.UnitTests;

public class ValidatorTests
{
    private readonly CreateEmployeeValidator _validator = new();

    private static CreateEmployeeDto Valid() =>
        new("Asha", "Rao", "asha.rao@test.com", "+91 98765 43210", "Developer", 50000, DateTime.UtcNow.Date, 1, null);

    [Fact]
    public void ValidEmployee_Passes() => Assert.True(_validator.Validate(Valid()).IsValid);

    [Fact]
    public void NegativeSalary_Fails()
    {
        var result = _validator.Validate(Valid() with { Salary = -1 });
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateEmployeeDto.Salary));
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-an-email")]
    public void InvalidEmail_Fails(string email)
    {
        var result = _validator.Validate(Valid() with { Email = email });
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateEmployeeDto.Email));
    }

    [Fact]
    public void HireDateFarInFuture_Fails()
    {
        var result = _validator.Validate(Valid() with { HireDate = DateTime.UtcNow.AddYears(1) });
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateEmployeeDto.HireDate));
    }

    [Fact]
    public void PhoneWithLetters_Fails()
    {
        var result = _validator.Validate(Valid() with { Phone = "call-me-maybe" });
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateEmployeeDto.Phone));
    }

    [Fact]
    public void Department_EmptyName_Fails() =>
        Assert.False(new SaveDepartmentValidator().Validate(new SaveDepartmentDto("", null)).IsValid);
}
