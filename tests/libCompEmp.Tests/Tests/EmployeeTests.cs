namespace libCompEmp.Tests;

public class EmployeeTests
{
    [Fact]
    public void UnregisteredFactoryPreventsBothKindsOfEmployeeCreation()
    {
        using var scope = new RepositoryScope(register: false);
        var employer = scope.CreateCompany();

        var byObject = scope.Repository.AddEmployee("Сотрудник А", employer);
        var byId = scope.Repository.AddEmployee("Сотрудник Б", employer.Id);

        Assert.Null(byObject);
        Assert.Null(byId);
        Assert.Empty(employer.Employees);
    }

    [Fact]
    public void EmployeeAddedByCompanyObjectUsesTheContextRecord()
    {
        using var scope = new RepositoryScope();
        var employer = scope.CreateCompany();
        var key = new Company("Копия для поиска", employer.Id);

        var result = scope.Repository.AddEmployee("Специалист А", key);

        var member = Assert.IsType<Employee>(result);
        Assert.Equal(employer.Id, member.CompanyId);
        Assert.Same(employer, member.Company);
        Assert.Same(member, Assert.Single(employer.Employees));
        Assert.Empty(key.Employees);
    }

    [Fact]
    public void EmployeeAddedByCompanyIdIsAvailableForLookup()
    {
        using var scope = new RepositoryScope();
        var employer = scope.CreateCompany();

        var added = scope.Repository.AddEmployee("Специалист Б", employer.Id);

        var member = Assert.IsType<Employee>(added);
        Assert.Equal(employer.Id, member.CompanyId);
        Assert.Same(employer, member.Company);
        Assert.Same(member, scope.Repository.GetEmployee(member.Id, employer.Id));
    }

    [Fact]
    public void NumberingStartsAtOneForEachCompany()
    {
        using var scope = new RepositoryScope();
        var branchA = scope.CreateCompany();
        var branchB = scope.CreateCompany("Меридиан");

        var primary = scope.Hire(branchA, "Специалист А");
        var secondary = scope.Hire(branchA, "Специалист Б");
        var independent = scope.Hire(branchB, "Специалист В");

        Assert.Equal(1, primary.Id);
        Assert.Equal(2, secondary.Id);
        Assert.Equal(1, independent.Id);
    }

    [Fact]
    public void ListingStaffExcludesOtherCompanies()
    {
        using var scope = new RepositoryScope();
        var company = scope.CreateCompany();
        var other = scope.CreateCompany("Меридиан");
        var first = scope.Hire(company);
        var second = scope.Hire(company, "Специалист Б");
        scope.Hire(other);

        var members = scope.Repository.GetEmployees(company);

        Assert.Equal(new[] { first, second }, members);
        Assert.Empty(scope.Repository.GetEmployees(null!));
    }

    [Fact]
    public void LookupDisambiguatesIdenticalEmployeeIdentifiers()
    {
        using var scope = new RepositoryScope();
        var left = scope.CreateCompany();
        var right = scope.CreateCompany("Меридиан");
        var a = scope.Hire(left);
        var b = scope.Hire(right);

        var leftResult = scope.Repository.GetEmployee(1, left.Id);
        var rightResult = scope.Repository.GetEmployee(1, right.Id);

        Assert.Same(a, leftResult);
        Assert.Same(b, rightResult);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 0)]
    [InlineData(-1, -1)]
    [InlineData(999, 1)]
    [InlineData(1, 999)]
    public void UnresolvableEmployeeKeysReturnNull(int employeeId, int companyId)
    {
        using var scope = new RepositoryScope();
        scope.Hire(scope.CreateCompany());

        var employee = scope.Repository.GetEmployee(employeeId, companyId);

        Assert.Null(employee);
    }

    [Fact]
    public void UpdatingAnEmployeePreservesTheExistingObject()
    {
        using var scope = new RepositoryScope();
        var company = scope.CreateCompany();
        var member = scope.Hire(company);
        var changes = new Employee("Старший специалист А", member.Id, company.Id);

        var updated = scope.Repository.UpdateEmployee(changes, company);

        Assert.Same(member, updated);
        Assert.Equal(changes.Id, member.Id);
        Assert.Equal(changes.Name, member.Name);
        Assert.Same(company, member.Company);
    }

    [Fact]
    public void EmployeeDeleteIsIdempotentAndDoesNotAffectOtherStaff()
    {
        using var scope = new RepositoryScope();
        var company = scope.CreateCompany();
        var target = scope.Hire(company);
        var survivor = scope.Hire(company, "Специалист Б");

        scope.Repository.RemoveEmployee(target, company);
        scope.Repository.RemoveEmployee(target, company);

        Assert.Same(survivor, Assert.Single(company.Employees));
        Assert.Null(scope.Repository.GetEmployee(target.Id, company.Id));
        Assert.Null(target.Company);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void ModelsAndFactoryRejectBlankEmployeeNames(string? name)
    {
        using var scope = new RepositoryScope();
        var company = scope.CreateCompany();

        Assert.Throws<ArgumentException>(() => new Employee(name!, 1, company.Id));
        Assert.Throws<ArgumentException>(() => new Employee(name!, 1, company));
        Assert.Null(scope.Repository.AddEmployee(name!, company));
        Assert.Empty(company.Employees);
    }

    [Fact]
    public void ReplacingRosterAcceptsAnExistingListWithoutLosingMembers()
    {
        using var scope = new RepositoryScope();
        var company = scope.CreateCompany();
        var member = scope.Hire(company);

        var count = scope.Repository.AddEmployees(company.Employees, company);

        Assert.Equal(1, count);
        Assert.Same(member, Assert.Single(company.Employees));
        Assert.Same(company, member.Company);
    }

    [Fact]
    public void RosterImportMovesAnEmployeeAndContinuesFromTheirIdentifier()
    {
        using var scope = new RepositoryScope();
        var former = scope.CreateCompany();
        var company = scope.CreateCompany("Меридиан");
        var incoming = new Employee("Сотрудник из реестра", 9, former.Id);
        scope.Repository.AddEmployees([incoming], former);

        var inserted = scope.Repository.AddEmployees([incoming], company);

        Assert.Equal(1, inserted);
        Assert.Empty(former.Employees);
        Assert.Same(company, incoming.Company);
        Assert.Equal(company.Id, incoming.CompanyId);
        Assert.Equal(10, scope.Hire(company).Id);
    }

    [Fact]
    public void InvalidRosterDoesNotReplaceAnyMembers()
    {
        using var scope = new RepositoryScope();
        var company = scope.CreateCompany();
        var member = scope.Hire(company);
        var conflicting = new Employee("Дубликат", member.Id, company.Id);

        Assert.Throws<ArgumentException>(() => scope.Repository.AddEmployees([member, conflicting], company));
        Assert.Same(member, Assert.Single(company.Employees));
        Assert.Same(company, member.Company);
    }

    [Fact]
    public void EmployeeCannotBeAddedToAnUnknownCompany()
    {
        using var scope = new RepositoryScope();

        var result = scope.Repository.AddEmployee("Специалист А", 44);

        Assert.Null(result);
    }
}
