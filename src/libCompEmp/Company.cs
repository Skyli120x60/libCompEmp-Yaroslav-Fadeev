namespace libCompEmp;

public class Company
{
    private string title;
    private List<Employee> staff = [];

    public Company(string name, int id)
    {
        title = ModelName.Require(name, nameof(name));
        Id = id;
    }

    public int Id { get; private set; }

    internal ApplicationContext? Owner { get; set; }

    public string Name
    {
        get => title;
        set => title = ModelName.Require(value, nameof(value));
    }

    public List<Employee> Employees
    {
        get => staff;
        set => staff = value ?? throw new ArgumentNullException(nameof(value));
    }

    internal void Enroll(Employee employee)
    {
        var previousCompany = employee.Company;
        if (previousCompany is not null && !ReferenceEquals(previousCompany, this))
        {
            previousCompany.Dismiss(employee);
        }

        employee.AssignTo(this);
        staff.Add(employee);
    }

    internal void Dismiss(Employee employee)
    {
        if (staff.Remove(employee))
        {
            employee.ReleaseFrom(this);
        }
    }

    internal void ClearStaff()
    {
        foreach (var employee in staff)
        {
            employee.ReleaseFrom(this);
        }

        staff.Clear();
    }

    internal void ReplaceStaff(IReadOnlyCollection<Employee> incoming)
    {
        foreach (var employee in staff)
        {
            employee.ReleaseFrom(this);
        }

        staff = new List<Employee>(incoming.Count);
        foreach (var employee in incoming)
        {
            Enroll(employee);
        }
    }
}
