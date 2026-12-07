namespace libCompEmp;

public class Repository : IRepository
{
    private CEFactory? registeredFactory;

    public Repository(ApplicationContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        Context = context;
    }

    public ApplicationContext Context { get; }

    public void FactoryRegistration(CEFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        if (!ReferenceEquals(Context, factory.Context))
        {
            throw new ArgumentException("У репозитория и фабрики должен быть общий контекст.", nameof(factory));
        }

        registeredFactory = factory;
    }

    public Company? AddCompany(string companyName) =>
        registeredFactory?.CreateCompany(companyName);

    public Employee? AddEmployee(string employeeName, Company company) =>
        registeredFactory?.CreateEmployee(employeeName, company);

    public Employee? AddEmployee(string employeeName, int companyId) =>
        registeredFactory?.CreateEmployee(employeeName, companyId);

    public int AddCompanies(List<Company> companieslist)
    {
        ArgumentNullException.ThrowIfNull(companieslist);
        var snapshots = ReadCompanyBatch(companieslist);

        var companies = Context.Companies;
        foreach (var existing in companies)
        {
            existing.ReplaceStaff(Array.Empty<Employee>());
        }

        companies.Clear();
        foreach (var entry in snapshots)
        {
            entry.Company.Owner = Context;
            StoreStaff(entry.Company, entry.Employees);
            companies.Add(entry.Company);
        }

        return snapshots.Count;
    }

    public int AddEmployees(List<Employee> emplist, Company company)
    {
        ArgumentNullException.ThrowIfNull(emplist);
        ArgumentNullException.ThrowIfNull(company);

        if (FindStoredCompany(company) is not { } current)
        {
            return 0;
        }

        var incoming = ReadEmployeeBatch(emplist, nameof(emplist));
        StoreStaff(current, incoming);
        return incoming.Length;
    }

    public IEnumerable<Company> GetCompanies() => Context.Companies.ToArray();

    public Company? GetCompany(int id) =>
        id > 0 ? Context.Companies.FirstOrDefault(item => item.Id == id) : null;

    public IEnumerable<Employee> GetEmployees(Company company) =>
        (company is null ? null : GetCompany(company.Id))?.Employees.ToArray() ?? Array.Empty<Employee>();

    public Employee? GetEmployee(int employeeId, int companyId) =>
        employeeId > 0 ? GetCompany(companyId)?.Employees.Find(member => member.Id == employeeId) : null;

    public Company? UpdateCompany(Company company)
    {
        ArgumentNullException.ThrowIfNull(company);
        var stored = FindStoredCompany(company);
        if (stored is not null)
        {
            stored.Name = company.Name;
        }

        return stored;
    }

    public Employee? UpdateEmployee(Employee employee, Company company)
    {
        ArgumentNullException.ThrowIfNull(employee);
        ArgumentNullException.ThrowIfNull(company);
        var stored = FindEmployeeForChange(employee, FindStoredCompany(company));
        if (stored is not null)
        {
            stored.Name = employee.Name;
        }

        return stored;
    }

    public void RemoveCompany(Company company)
    {
        if (FindStoredCompany(company) is { } stored)
        {
            stored.ClearStaff();
            Context.Companies.Remove(stored);
        }
    }

    public void RemoveEmployee(Employee employee, Company company)
    {
        if (employee is not null && FindStoredCompany(company) is { } stored)
        {
            var member = FindEmployeeForChange(employee, stored);
            if (member is not null)
            {
                stored.Dismiss(member);
            }
        }
    }

    internal Company? FindStoredCompany(Company? company)
    {
        if (company is null)
        {
            return null;
        }

        var stored = GetCompany(company.Id);
        return company.Owner is null || ReferenceEquals(company, stored) ? stored : null;
    }

    private Employee? FindEmployeeForChange(Employee employee, Company? company)
    {
        if (company is null || employee.Id <= 0 || employee.CompanyId != company.Id)
        {
            return null;
        }

        if (employee.Company is { } employer && !ReferenceEquals(FindStoredCompany(employer), company))
        {
            return null;
        }

        // Удалённая запись сохраняет Owner. По ID можно искать только новый объект с данными.
        var stored = company.Employees.Find(member => member.Id == employee.Id);
        return employee.Owner is null || ReferenceEquals(employee, stored) ? stored : null;
    }

    private void StoreStaff(Company company, Employee[] employees)
    {
        company.ReplaceStaff(employees);
        foreach (var employee in employees)
        {
            employee.Owner = Context;
        }
    }

    private List<(Company Company, Employee[] Employees)> ReadCompanyBatch(List<Company> companies)
    {
        var batch = new List<(Company Company, Employee[] Employees)>(companies.Count);
        var ids = new HashSet<int>();
        var members = new HashSet<Employee>(ReferenceEqualityComparer.Instance);

        foreach (var item in companies)
        {
            if (item is null || item.Id <= 0 || !ids.Add(item.Id))
            {
                throw new ArgumentException("Пакет должен содержать компании с разными положительными ID.", nameof(companies));
            }

            if (item.Owner is not null && !ReferenceEquals(item.Owner, Context))
            {
                throw new ArgumentException("Компания принадлежит другому контексту.", nameof(companies));
            }

            var roster = ReadEmployeeBatch(item.Employees, nameof(companies));
            if (roster.Any(member => !members.Add(member)))
            {
                throw new ArgumentException("Один объект сотрудника должен принадлежать одной компании.", nameof(companies));
            }

            batch.Add((item, roster));
        }

        return batch;
    }

    private Employee[] ReadEmployeeBatch(List<Employee> employees, string parameter)
    {
        var used = new HashSet<int>();
        foreach (var employee in employees)
        {
            if (employee is null || employee.Id <= 0 || !used.Add(employee.Id))
            {
                throw new ArgumentException("Сотрудники одной компании должны иметь разные положительные ID.", parameter);
            }

            var owner = employee.Owner ?? employee.Company?.Owner;
            if (owner is not null && !ReferenceEquals(owner, Context))
            {
                throw new ArgumentException("Сотрудник принадлежит другому контексту.", parameter);
            }
        }

        return employees.ToArray();
    }
}
