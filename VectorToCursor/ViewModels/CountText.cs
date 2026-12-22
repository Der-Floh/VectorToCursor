using System.Globalization;

namespace VectorToCursor.ViewModels;

internal static class CountText
{
    public static string Of(int count, string singular, string plural) => string.Create(CultureInfo.InvariantCulture, $"{count:N0} {(count == 1 ? singular : plural)}");

    public static string ListOf(IReadOnlyList<string> names, int maximumListed)
    {
        ArgumentNullException.ThrowIfNull(names);

        string listed = string.Join(", ", names.Take(maximumListed));
        return names.Count > maximumListed ? $"{listed} and {names.Count - maximumListed} more" : listed;
    }
}
