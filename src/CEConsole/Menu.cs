using libCompEmp;

namespace CEConsole;

internal sealed class Menu(IRepository repository)
{
    public void Run() => Browse(
        "Компании и сотрудники",
        "Выход",
        ("Управление компаниями", ManageCompanies),
        ("Управление сотрудниками", ManageEmployees),
        ("Просмотр данных", () => ShowCompanies(showStaff: true)),
        ("Очистка всех данных", ClearAll));

    private void ManageCompanies() => Browse(
        "Управление компаниями",
        "Назад",
        ("Добавить компанию", AddCompany),
        ("Показать список компаний", () => ShowCompanies(showStaff: false)),
        ("Обновить компанию", RenameCompany),
        ("Удалить компанию", DeleteCompany));

    private void ManageEmployees() => Browse(
        "Управление сотрудниками",
        "Назад",
        ("Добавить сотрудника", AddEmployee),
        ("Показать сотрудников", ShowEmployees),
        ("Обновить сотрудника", RenameEmployee),
        ("Удалить сотрудника", DeleteEmployee));

    private static void Browse(string title, string exitLabel, params (string Title, Action Open)[] options)
    {
        var exit = options.Length + 1;
        while (true)
        {
            ViewUtils.PrintHeader(title);
            for (var index = 0; index < options.Length; index++)
            {
                Console.WriteLine($"{index + 1}. {options[index].Title}");
            }

            Console.WriteLine($"{exit}. {exitLabel}");
            var option = ConsoleInput.ReadInt("Пункт меню: ");
            if (option == exit)
            {
                return;
            }

            if (option >= 1 && option <= options.Length)
            {
                options[option - 1].Open();
            }
            else
            {
                ViewUtils.PrintError("Такого пункта в меню нет.");
                ConsoleInput.Continue();
            }
        }
    }

    private static void Operation(string title, Action run)
    {
        ViewUtils.PrintHeader(title);
        run();
        ConsoleInput.Continue();
    }

    private void AddCompany() => Operation("Добавление компании", () =>
    {
        var name = ConsoleInput.ReadName("Название компании: ");
        var company = repository.AddCompany(name);
        ViewUtils.PrintMessage(company is null
            ? "Компания не создана."
            : $"Добавлена компания #{company.Id} «{company.Name}».");
    });

    private void RenameCompany() => Operation("Изменение компании", () =>
    {
        if (ReadCompany() is not { } company)
        {
            return;
        }

        var name = ConsoleInput.ReadName($"Новое название для «{company.Name}»: ");
        var changed = repository.UpdateCompany(new Company(name, company.Id));
        if (changed is not null)
        {
            ViewUtils.PrintMessage($"Компания #{changed.Id} теперь называется «{changed.Name}».");
        }
    });

    private void DeleteCompany() => Operation("Удаление компании", () =>
    {
        if (ReadCompany() is not { } company)
        {
            return;
        }

        if (ConfirmRemoval($"Удалить «{company.Name}» вместе с её сотрудниками?"))
        {
            repository.RemoveCompany(company);
            ViewUtils.PrintMessage($"Компания #{company.Id} и её сотрудники удалены.");
        }
    });

    private void AddEmployee() => Operation("Добавление сотрудника", () =>
    {
        if (ReadCompany() is not { } company)
        {
            return;
        }

        var name = ConsoleInput.ReadName("Имя сотрудника: ");
        var employee = repository.AddEmployee(name, company.Id);
        ViewUtils.PrintMessage(employee is null
            ? "Сотрудник не создан."
            : $"Добавлен сотрудник #{employee.Id} «{employee.Name}» в компанию #{company.Id}.");
    });

    private void RenameEmployee() => Operation("Изменение сотрудника", () =>
    {
        if (ReadCompany() is not { } company || ReadEmployee(company.Id) is not { } employee)
        {
            return;
        }

        var name = ConsoleInput.ReadName($"Новое имя для «{employee.Name}»: ");
        var changed = repository.UpdateEmployee(new Employee(name, employee.Id, company.Id), company);
        if (changed is not null)
        {
            ViewUtils.PrintMessage($"Сотрудник #{changed.Id} теперь «{changed.Name}».");
        }
    });

    private void DeleteEmployee() => Operation("Удаление сотрудника", () =>
    {
        if (ReadCompany() is not { } company || ReadEmployee(company.Id) is not { } employee)
        {
            return;
        }

        if (ConfirmRemoval($"Удалить сотрудника «{employee.Name}»?"))
        {
            repository.RemoveEmployee(employee, company);
            ViewUtils.PrintMessage($"Сотрудник #{employee.Id} удалён из компании #{company.Id}.");
        }
    });

    private void ShowCompanies(bool showStaff) => Operation(showStaff ? "Просмотр данных" : "Список компаний", () =>
    {
        var companies = repository.GetCompanies().ToArray();
        ViewUtils.PrintMessage($"Всего компаний: {companies.Length}");
        foreach (var company in companies)
        {
            Console.WriteLine();
            ViewUtils.PrintCompanyInfo(company);
            if (showStaff)
            {
                PrintStaff(company);
            }
        }
    });

    private void ShowEmployees() => Operation("Список сотрудников компании", () =>
    {
        if (ReadCompany() is { } company)
        {
            ViewUtils.PrintCompanyInfo(company);
            PrintStaff(company);
        }
    });

    private void PrintStaff(Company company)
    {
        foreach (var member in repository.GetEmployees(company))
        {
            ViewUtils.PrintEmployeeInfo(member);
        }
    }

    private void ClearAll() => Operation("Очистка всех данных", () =>
    {
        if (ConfirmRemoval("Удалить все компании и всех сотрудников?"))
        {
            repository.AddCompanies([]);
            ViewUtils.PrintMessage("Все данные очищены.");
        }
    });

    private static bool ConfirmRemoval(string prompt)
    {
        var confirmed = ConsoleInput.Confirm(prompt);
        if (!confirmed)
        {
            ViewUtils.PrintMessage("Операция отменена.");
        }

        return confirmed;
    }

    private Company? ReadCompany()
    {
        var id = ConsoleInput.ReadInt("ID компании: ");
        if (id <= 0)
        {
            ViewUtils.PrintError("ID компании должен быть положительным.");
            return null;
        }

        var company = repository.GetCompany(id);
        if (company is null)
        {
            ViewUtils.PrintError("Компания не найдена.");
        }

        return company;
    }

    private Employee? ReadEmployee(int companyId)
    {
        var id = ConsoleInput.ReadInt("ID сотрудника: ");
        if (id <= 0)
        {
            ViewUtils.PrintError("ID сотрудника должен быть положительным.");
            return null;
        }

        var employee = repository.GetEmployee(id, companyId);
        if (employee is null)
        {
            ViewUtils.PrintError("Сотрудник не найден в выбранной компании.");
        }

        return employee;
    }
}
