using System.Security.Cryptography;

namespace Shortify.BLL.Services;

public interface IShortCodeGenerator
{
    string Generate();
}

public sealed class ShortCodeGenerator : IShortCodeGenerator
{
    private const string Alphabet = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";

    public string Generate() => RandomNumberGenerator.GetString(Alphabet, 7);
}
