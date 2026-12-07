namespace libCompEmp.Tests;

public class ReferenceSafetyTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void WrongCompanyCannotChangeAnEmployee(bool rename)
    {
        using var scope = new RepositoryScope();
        var a = scope.CreateCompany("А");
        var b = scope.CreateCompany("Б");
        var anna = scope.Hire(a, "Анна");
        var boris = scope.Hire(b, "Борис");
        Assert.Equal(anna.Id, boris.Id);

        if (rename)
            Assert.Null(scope.Repository.UpdateEmployee(boris, a));
        else
            scope.Repository.RemoveEmployee(boris, a);

        Assert.Equal("Анна", anna.Name);
        Assert.Equal("Борис", boris.Name);
        AssertMember(a, anna);
        AssertMember(b, boris);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void RemovedEmployeeCannotTargetReusedId(bool rename)
    {
        using var scope = new RepositoryScope();
        var company = scope.CreateCompany();
        var previous = scope.Hire(company, "Первая запись");
        scope.Repository.RemoveEmployee(previous, company);
        var current = scope.Hire(company, "Новая запись");
        Assert.Equal(previous.Id, current.Id);

        if (rename)
            Assert.Null(scope.Repository.UpdateEmployee(previous, company));
        else
            scope.Repository.RemoveEmployee(previous, company);

        AssertMember(company, current);
        Assert.Null(previous.Company);
        Assert.Equal("Новая запись", current.Name);
    }

    [Theory]
    [InlineData("remove")]
    [InlineData("rename")]
    [InlineData("hire")]
    public void RemovedCompanyCannotTargetReusedId(string operation)
    {
        using var scope = new RepositoryScope();
        var previous = scope.CreateCompany("Первая компания");
        scope.Repository.RemoveCompany(previous);
        var current = scope.CreateCompany("Новая компания");
        var member = scope.Hire(current);
        Assert.Equal(previous.Id, current.Id);

        switch (operation)
        {
            case "remove": scope.Repository.RemoveCompany(previous); break;
            case "rename": Assert.Null(scope.Repository.UpdateCompany(previous)); break;
            case "hire": Assert.Null(scope.Repository.AddEmployee("Сотрудник", previous)); break;
        }

        Assert.Same(current, Assert.Single(scope.Context.Companies));
        Assert.Equal("Новая компания", current.Name);
        AssertMember(current, member);
    }

    [Theory]
    [InlineData("employee")]
    [InlineData("company")]
    [InlineData("nested")]
    public void BatchWithForeignRecordLeavesBothContextsIntact(string kind)
    {
        using var local = new RepositoryScope();
        using var foreign = new RepositoryScope();
        var localCompany = local.CreateCompany();
        var localMember = local.Hire(localCompany);
        var foreignCompany = foreign.CreateCompany();
        var foreignMember = foreign.Hire(foreignCompany);
        var first = new Company("Допустимая компания", 20);
        var employee = new Employee("Допустимый сотрудник", 20, first.Id);
        first.Employees.Add(employee);

        if (kind == "employee")
            Assert.Throws<ArgumentException>(() => local.Repository.AddEmployees([employee, foreignMember], localCompany));
        else if (kind == "company")
            Assert.Throws<ArgumentException>(() => local.Repository.AddCompanies([first, foreignCompany]));
        else
        {
            var nested = new Company("Оболочка", 30) { Employees = [foreignMember] };
            Assert.Throws<ArgumentException>(() => local.Repository.AddCompanies([first, nested]));
        }

        Assert.Same(localCompany, Assert.Single(local.Context.Companies));
        Assert.Same(foreignCompany, Assert.Single(foreign.Context.Companies));
        AssertMember(localCompany, localMember);
        AssertMember(foreignCompany, foreignMember);
        Assert.Null(employee.Company);
    }

    private static void AssertMember(Company company, Employee employee)
    {
        Assert.Same(employee, Assert.Single(company.Employees));
        Assert.Same(company, employee.Company);
        Assert.Equal(company.Id, employee.CompanyId);
    }
}
