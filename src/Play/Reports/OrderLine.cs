using System.Collections;
using System.Globalization;
using System.Reflection;
using Terra.Sim.Orders;

namespace Terra.Play.Reports;

/// <summary>An order as one short line for a report. It leaves out each text, because a text can be a name that the player wrote.</summary>
public static class OrderLine
{
    private const int Deepest = 3;

    public static (string Kind, string Text) Of(Order order) => (order.GetType().Name, string.Join(", ", Parts(order, 0)));

    private static IEnumerable<string> Parts(object value, int depth) => value.GetType()
        .GetProperties(BindingFlags.Public | BindingFlags.Instance)
        .Where(part => part.GetIndexParameters().Length == 0 && part.CanWrite)
        .Select(part => Words(part.GetValue(value), depth + 1))
        .Where(text => text.Length > 0);

    private static string Words(object? value, int depth) => value switch
    {
        null or string => "",
        Enum or bool or int or long => Convert.ToString(value, CultureInfo.InvariantCulture)!,
        IEnumerable many => string.Create(CultureInfo.InvariantCulture, $"{many.Cast<object>().Count()} items"),
        _ when depth < Deepest && string.Join(", ", Parts(value, depth)) is { Length: > 0 } inner => $"{value.GetType().Name}({inner})",
        _ => value.GetType().Name,
    };
}
