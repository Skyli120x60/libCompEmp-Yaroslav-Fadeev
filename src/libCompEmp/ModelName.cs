namespace libCompEmp;

internal static class ModelName
{
    internal static string Require(string? name, string parameter)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Имя или название должно содержать хотя бы один непробельный символ.", parameter);
        }

        return name;
    }
}
