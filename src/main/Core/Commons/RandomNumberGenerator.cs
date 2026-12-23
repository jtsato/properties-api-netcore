using System.Security.Cryptography;

namespace Core.Commons;

public static class RandomNumberGeneratorInPercentageRange
{
    public static int Generate(int min, int max)
    {
        return RandomNumberGenerator.GetInt32(min, max + 1);
    }
}