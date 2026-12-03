namespace NCalc.Helpers;

public static partial class TypeHelper
{
    private static bool IsNullOrWhiteSpace(object? x)
    {
        switch (x)
        {
            case null:
            case string s when string.IsNullOrWhiteSpace(s):
            case char c when char.IsWhiteSpace(c):
                return true;
            default:
                return false;
        }
    }

    public static bool HasNullOrTypeConflict(object? a, object? b, bool strictTypeMatching)
    {
        var na = IsNullOrWhiteSpace(a);
        var nb = IsNullOrWhiteSpace(b);

        if (strictTypeMatching && !na && !nb && a!.GetType() != b!.GetType())
            return true;

        return na != nb;
    }

    public static bool IsOrdinal(StringComparer comparer)
    {
        return ReferenceEquals(comparer, StringComparer.Ordinal) ||
               ReferenceEquals(comparer, StringComparer.OrdinalIgnoreCase);
    }

    internal static bool TryCompareLegacyText(object? left, object? right, StringComparer comparer, out bool equal)
    {
        if (left is string leftText && right is not string)
        {
            equal = comparer.Compare(leftText, right?.ToString()) == 0;
            return true;
        }

        if (right is string rightText && left is not string)
        {
            equal = comparer.Compare(rightText, left?.ToString()) == 0;
            return true;
        }

        equal = false;
        return false;
    }

    internal static ComparisonResult CompareUsingLegacyScorbRules(object? left, object? right, StringComparer comparer,
        CultureInfo cultureInfo)
    {
        var type = GetLegacyComparisonType(left, right);
        if (type == typeof(double) || type == typeof(float))
            return CompareUsingMostPreciseType(left, right, comparer, cultureInfo);

        var convertedLeft = left is null ? null : Convert.ChangeType(left, type, cultureInfo);
        var convertedRight = right is null ? null : Convert.ChangeType(right, type, cultureInfo);
        return comparer.Compare(convertedLeft, convertedRight) switch
        {
            < 0 => ComparisonResult.Less,
            > 0 => ComparisonResult.Greater,
            _ => ComparisonResult.Equal
        };
    }
}
