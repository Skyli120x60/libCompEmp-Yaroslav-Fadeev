using System.Collections.ObjectModel;

namespace libCompEmp;

public sealed class ApplicationContext : IDisposable
{
    private readonly ObservableCollection<Company> companies;
    private bool closed;

    public ApplicationContext()
    {
        companies = [];
    }

    public ObservableCollection<Company> Companies
    {
        get
        {
            ObjectDisposedException.ThrowIf(closed, this);
            return companies;
        }
    }

    public void Dispose()
    {
        closed = true;
    }
}
