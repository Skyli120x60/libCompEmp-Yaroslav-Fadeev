namespace libCompEmp;

public interface IRepository
{
    ApplicationContext Context { get; }

    Company? AddCompany(string companyName);
    int AddCompanies(List<Company> companieslist);
    IEnumerable<Company> GetCompanies();
    Company? GetCompany(int id);
    Company? UpdateCompany(Company company);
    void RemoveCompany(Company company);

    Employee? AddEmployee(string employeeName, Company company);
    Employee? AddEmployee(string employeeName, int companyId);
    int AddEmployees(List<Employee> emplist, Company company);
    IEnumerable<Employee> GetEmployees(Company company);
    Employee? GetEmployee(int employeeId, int companyId);
    Employee? UpdateEmployee(Employee employee, Company company);
    void RemoveEmployee(Employee employee, Company company);
}
