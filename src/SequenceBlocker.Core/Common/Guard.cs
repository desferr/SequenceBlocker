using System.Diagnostics.CodeAnalysis;

namespace SequenceBlocker.Core.Common;

internal static class Guard
{
    public static T NotNull<T>([NotNull] T? value, string paramName) where T : class => value ?? throw new ArgumentNullException(paramName);
    public static string NotBlank([NotNull] string? value, string paramName)
    {
        if (string.IsNullOrWhiteSpace(value)) throw new ArgumentException("The value cannot be empty.", paramName);
        return value.Trim();
    }
    public static int NonNegative(int value, string paramName) => value >= 0 ? value : throw new ArgumentOutOfRangeException(paramName, value, "The value cannot be negative.");
    public static int InRange(int value, int min, int max, string paramName) => value >= min && value <= max ? value : throw new ArgumentOutOfRangeException(paramName, value, $"The value must be between {min} and {max}");
    public static TEnum Defined<TEnum>(TEnum value, string paramName) where TEnum : struct, Enum => Enum.IsDefined(value) ? value : throw new ArgumentOutOfRangeException(paramName, value, "Invalid enumeration value.");
}