namespace Shortify.BLL.Services;

public sealed class CurrentUser(string? id)
{
    public string RequiredId => id ?? throw new InvalidOperationException("An authenticated user is required.");
}
