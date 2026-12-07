using libCompEmp;

namespace CEConsole;

internal sealed class AppContextInitializer : IDisposable
{
    private readonly ApplicationContext context = new();
    private readonly CEFactory factory;

    public AppContextInitializer()
    {
        var repository = new Repository(context);
        factory = new CEFactory(repository);
        repository.FactoryRegistration(factory);
        Repository = repository;
    }

    public IRepository Repository { get; }

    public void Dispose()
    {
        factory.Dispose();
        context.Dispose();
    }
}
