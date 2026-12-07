namespace libCompEmp;

public class CompanyDto
{
    public string Name { get; set; } = "";
    public int Id { get; set; }
    public List<EmployeeDto> Employees { get; set; } = [];
}
