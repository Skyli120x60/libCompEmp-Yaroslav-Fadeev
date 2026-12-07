namespace libCompEmp.Tests;

internal sealed class RepositoryScope : IDisposable
{
    internal RepositoryScope(bool register = true)
    {
        Repository = new Repository(Context);
        Factory = new CEFactory(Repository);
        if (register)
        {
            Repository.FactoryRegistration(Factory);
        }
    }

    internal ApplicationContext Context { get; } = new();
    internal Repository Repository { get; }
    internal CEFactory Factory { get; }

    internal Company CreateCompany(string title = "Вектор") => Factory.CreateCompany(title);

    internal Employee Hire(Company company, string name = "Специалист А") =>
        Factory.CreateEmployee(name, company) ?? throw new InvalidOperationException("Не удалось подготовить запись для теста.");

    public void Dispose()
    {
        Factory.Dispose();
        Context.Dispose();
    }
}
