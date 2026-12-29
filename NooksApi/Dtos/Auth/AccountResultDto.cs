namespace NooksApi.Dtos.Auth;

public sealed record AccountResultDto(Dictionary<string, string[]>? Errors = null)
{
    public static AccountResultDto Success { get; } = new();

    public bool Succeeded => Errors is null;

    public static AccountResultDto Failed(string field, string message) =>
        new(new Dictionary<string, string[]> { [field] = [message] });
}
