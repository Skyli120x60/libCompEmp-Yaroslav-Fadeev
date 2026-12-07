namespace libCompEmp;

public class Employee
{
    private string fullName;

    public Employee(string name, int id, int companyId)
    {
        fullName = ModelName.Require(name, nameof(name));
        Id = id;
        CompanyId = companyId;
    }

    public Employee(string name, int id, Company company)
        : this(name, id, (company ?? throw new ArgumentNullException(nameof(company))).Id)
    {
        Company = company;
    }

    public int Id { get; private set; }

    internal ApplicationContext? Owner { get; set; }

    public string Name
    {
        get => fullName;
        set => fullName = ModelName.Require(value, nameof(value));
    }

    public int CompanyId { get; set; }
    public Company? Company { get; set; }

    internal void AssignTo(Company company)
    {
        CompanyId = company.Id;
        Company = company;
    }

    internal void ReleaseFrom(Company company)
    {
        if (ReferenceEquals(Company, company))
        {
            Company = null;
        }
    }
}
