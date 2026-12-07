namespace libCompEmp.Tests;

public class CompanyTests
{
    [Fact]
    public void CreatingThroughAnUnconfiguredRepositoryReturnsNull()
    {
        using var scope = new RepositoryScope(register: false);

        var result = scope.Repository.AddCompany("Вектор");

        Assert.Null(result);
        Assert.Empty(scope.Context.Companies);
    }

    [Fact]
    public void FirstCompanyIsImmediatelyVisibleInContext()
    {
        using var scope = new RepositoryScope();

        var created = scope.Repository.AddCompany("Вектор");

        var company = Assert.IsType<Company>(created);
        Assert.Equal(1, company.Id);
        Assert.Equal("Вектор", company.Name);
        Assert.Same(company, Assert.Single(scope.Context.Companies));
        Assert.Empty(company.Employees);
    }

    [Fact]
    public void FactoryIssuesThreeConsecutiveIdentifiers()
    {
        using var scope = new RepositoryScope();

        var records = new[] { "Вектор", "Меридиан", "Кварц" }
            .Select(scope.CreateCompany)
            .ToArray();

        Assert.Equal(new[] { 1, 2, 3 }, records.Select(record => record.Id));
    }

    [Fact]
    public void CompanyListRepresentsTheMomentItWasRequested()
    {
        using var scope = new RepositoryScope();
        var first = scope.CreateCompany();
        var second = scope.CreateCompany("Меридиан");

        var page = scope.Repository.GetCompanies();
        scope.CreateCompany("Кварц");

        Assert.Equal(new[] { first, second }, page);
        Assert.Equal(3, scope.Repository.GetCompanies().Count());
    }

    [Fact]
    public void CompanyLookupReturnsTheStoredInstance()
    {
        using var scope = new RepositoryScope();
        var expected = scope.CreateCompany();

        var company = scope.Repository.GetCompany(expected.Id);

        Assert.Same(expected, company);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(999)]
    public void UnknownCompanyIdentifiersReturnNull(int identifier)
    {
        using var scope = new RepositoryScope();
        scope.CreateCompany();

        var company = scope.Repository.GetCompany(identifier);

        Assert.Null(company);
    }

    [Fact]
    public void RenameKeepsCompanyIdentityAndRoster()
    {
        using var scope = new RepositoryScope();
        var company = scope.CreateCompany();
        var employee = scope.Hire(company);
        var changes = new Company("Вектор Сервис", company.Id);

        var updated = scope.Repository.UpdateCompany(changes);

        Assert.Same(company, updated);
        Assert.Equal(changes.Id, company.Id);
        Assert.Equal("Вектор Сервис", company.Name);
        Assert.Same(employee, Assert.Single(company.Employees));
    }

    [Fact]
    public void DeleteUsesTheIdentifierAndReleasesStaff()
    {
        using var scope = new RepositoryScope();
        var company = scope.CreateCompany();
        var employee = scope.Hire(company);

        scope.Repository.RemoveCompany(new Company("Запись для поиска", company.Id));

        Assert.Empty(scope.Context.Companies);
        Assert.Null(scope.Repository.GetCompany(company.Id));
        Assert.Empty(company.Employees);
        Assert.Null(employee.Company);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  \t")]
    public void InvalidCompanyNamesAreRejectedAtBothEntryPoints(string? name)
    {
        using var scope = new RepositoryScope();
        var company = scope.CreateCompany();

        Assert.Throws<ArgumentException>(() => new Company(name!, 8));
        Assert.Throws<ArgumentException>(() => company.Name = name!);
        Assert.Equal("Вектор", company.Name);
    }

    [Fact]
    public void ClearingWithAnEmptyBatchRestartsCompanyNumbering()
    {
        using var scope = new RepositoryScope();
        var previous = scope.CreateCompany();
        var employee = scope.Hire(previous);

        var count = scope.Repository.AddCompanies([]);

        Assert.Equal(0, count);
        Assert.Empty(scope.Context.Companies);
        Assert.Empty(previous.Employees);
        Assert.Null(employee.Company);
        Assert.Equal(1, scope.CreateCompany("Меридиан").Id);
    }

    [Fact]
    public void CompanyBatchReplacesStateAndUsesMaximumIdentifierForSubsequentAdds()
    {
        using var scope = new RepositoryScope();
        var first = new Company("Реестр А", 12);
        var second = new Company("Реестр Б", 3);
        scope.CreateCompany();

        var count = scope.Repository.AddCompanies([first, second]);

        Assert.Equal(2, count);
        Assert.Equal(new[] { first, second }, scope.Repository.GetCompanies());
        Assert.Equal(13, scope.CreateCompany().Id);
    }

    [Fact]
    public void RejectedCompanyBatchPreservesCurrentState()
    {
        using var scope = new RepositoryScope();
        var original = scope.CreateCompany();
        var staff = scope.Hire(original);
        var duplicate = new Company("Второй экземпляр", original.Id);

        Assert.Throws<ArgumentException>(() => scope.Repository.AddCompanies([original, duplicate]));
        Assert.Same(original, Assert.Single(scope.Context.Companies));
        Assert.Same(staff, Assert.Single(original.Employees));
        Assert.Same(original, staff.Company);
    }

    [Fact]
    public void CompanyReplacementCanUseAnExistingRosterList()
    {
        using var scope = new RepositoryScope();
        var old = scope.CreateCompany();
        var member = scope.Hire(old);
        var replacement = new Company("Правопреемник", 20) { Employees = old.Employees };

        scope.Repository.AddCompanies([replacement]);

        Assert.Empty(old.Employees);
        Assert.Same(member, Assert.Single(replacement.Employees));
        Assert.Same(replacement, member.Company);
        Assert.Equal(20, member.CompanyId);
    }
}
