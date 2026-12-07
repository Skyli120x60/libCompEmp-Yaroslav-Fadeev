namespace libCompEmp.Tests;

public class RepositoryIntegrationTests
{
    [Fact]
    public void MultipleRepositoriesAndFactorySeeOneGraphOfCompanies()
    {
        using var scope = new RepositoryScope();
        var creation = scope.Repository;
        var reading = new Repository(scope.Context);

        var west = Assert.IsType<Company>(creation.AddCompany("Вектор"));
        var east = Assert.IsType<Company>(creation.AddCompany("Меридиан"));
        var westStaff = new[]
        {
            Assert.IsType<Employee>(creation.AddEmployee("Специалист А", west)),
            Assert.IsType<Employee>(creation.AddEmployee("Специалист Б", west.Id))
        };
        var eastStaff = Assert.IsType<Employee>(creation.AddEmployee("Специалист В", east.Id));

        Assert.Equal(new[] { west, east }, scope.Context.Companies);
        Assert.Same(west, reading.GetCompany(west.Id));
        Assert.Same(east, reading.GetCompany(east.Id));
        Assert.Equal(westStaff, reading.GetEmployees(west));
        Assert.Same(eastStaff, Assert.Single(reading.GetEmployees(east)));
        Assert.All(westStaff, member =>
        {
            Assert.Same(west, member.Company);
            Assert.Same(member, reading.GetEmployee(member.Id, west.Id));
        });
        Assert.Same(east, eastStaff.Company);
        Assert.Same(eastStaff, reading.GetEmployee(eastStaff.Id, east.Id));
    }

    [Fact]
    public void CascadingDeleteReleasesEveryMemberAndKeepsTheNeighbouringCompany()
    {
        using var scope = new RepositoryScope();
        var deleted = scope.CreateCompany();
        var retained = scope.CreateCompany("Меридиан");
        var first = scope.Hire(deleted);
        var second = scope.Hire(deleted, "Специалист Б");
        var survivor = scope.Hire(retained, "Специалист В");

        scope.Repository.RemoveCompany(deleted);

        Assert.Null(scope.Repository.GetCompany(deleted.Id));
        Assert.Null(scope.Repository.GetEmployee(first.Id, deleted.Id));
        Assert.Null(scope.Repository.GetEmployee(second.Id, deleted.Id));
        Assert.Null(first.Company);
        Assert.Null(second.Company);
        Assert.Empty(deleted.Employees);
        Assert.Same(retained, Assert.Single(scope.Context.Companies));
        Assert.Same(survivor, scope.Repository.GetEmployee(survivor.Id, retained.Id));
    }

    [Fact]
    public void ForeignFactoryCannotRedirectTheRepository()
    {
        using var local = new RepositoryScope();
        using var foreign = new RepositoryScope();

        Assert.Throws<ArgumentException>(() => local.Repository.FactoryRegistration(foreign.Factory));

        Assert.NotNull(local.Repository.AddCompany("Вектор"));
        Assert.Single(local.Context.Companies);
        Assert.Empty(foreign.Context.Companies);
    }

    [Fact]
    public void DisposedFactoryCannotCreateAnyRecords()
    {
        using var scope = new RepositoryScope();
        var company = scope.CreateCompany();
        scope.Factory.Dispose();

        Assert.Throws<ObjectDisposedException>(() => scope.Factory.CreateCompany("Меридиан"));
        Assert.Throws<ObjectDisposedException>(() => scope.Factory.CreateEmployee("Специалист А", company));
        Assert.Throws<ObjectDisposedException>(() => scope.Factory.CreateEmployee("Специалист А", company.Id));
        Assert.Same(company, Assert.Single(scope.Context.Companies));
        Assert.Empty(company.Employees);
    }

    [Fact]
    public void ClosedContextRejectsAccess()
    {
        using var scope = new RepositoryScope();
        scope.Context.Dispose();

        Assert.Throws<ObjectDisposedException>(() => scope.Repository.GetCompanies());
    }

    [Fact]
    public void ImportCannotShareAnEmployeeBetweenCompanies()
    {
        using var scope = new RepositoryScope();
        var primary = scope.CreateCompany();
        var member = scope.Hire(primary);
        var duplicate = new Company("Меридиан", 2) { Employees = [member] };

        Assert.Throws<ArgumentException>(() => scope.Repository.AddCompanies([primary, duplicate]));

        Assert.Same(primary, Assert.Single(scope.Repository.GetCompanies()));
        Assert.Same(primary, member.Company);
    }
}
