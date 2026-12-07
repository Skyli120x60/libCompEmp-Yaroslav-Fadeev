namespace libCompEmp;

public sealed class CEFactory : IDisposable
{
    private readonly Repository repository;
    private bool closed;

    public CEFactory(Repository repository)
    {
        ArgumentNullException.ThrowIfNull(repository);
        this.repository = repository;
    }

    internal ApplicationContext Context => repository.Context;

    public Company CreateCompany(string companyName)
    {
        ObjectDisposedException.ThrowIf(closed, this);

        var destination = Context.Companies;
        var created = new Company(companyName, NextId(destination.Select(item => item.Id))) { Owner = Context };
        destination.Add(created);
        return created;
    }

    public Employee? CreateEmployee(string employeeName, Company company)
    {
        ObjectDisposedException.ThrowIf(closed, this);
        return CreateEmployeeInCompany(employeeName, repository.FindStoredCompany(company));
    }

    public Employee? CreateEmployee(string employeeName, int companyId)
    {
        ObjectDisposedException.ThrowIf(closed, this);

        return CreateEmployeeInCompany(employeeName, repository.GetCompany(companyId));
    }

    private Employee? CreateEmployeeInCompany(string employeeName, Company? company)
    {
        if (string.IsNullOrWhiteSpace(employeeName) || company is null)
        {
            return null;
        }

        var created = new Employee(employeeName, NextId(company.Employees.Select(item => item.Id)), company)
        {
            Owner = Context
        };
        company.Enroll(created);
        return created;
    }

    private static int NextId(IEnumerable<int> identifiers) =>
        checked(identifiers.DefaultIfEmpty(0).Max() + 1);

    public void Dispose()
    {
        closed = true;
    }
}
