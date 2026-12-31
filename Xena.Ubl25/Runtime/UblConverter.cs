using System.Collections;
using System.Reflection;

namespace Xena.Ubl25;

/// <summary>
/// Copies the members of an object of one schema type into a new object of another one, member by member of the same name
/// (or of a name mapped): e.g. an invoice into a credit note. A member the target has not is left out; the values are deep copies.
/// </summary>
public static class UblConverter
{
    /// <summary>Makes a <typeparamref name="T"/> of the members of the source.</summary>
    /// <param name="source">The object copied.</param>
    /// <param name="renames">Source member name -> target member name (e.g. InvoiceLine -> CreditNoteLine), applied at every level.</param>
    public static T Convert<T>(UblObject source, IReadOnlyDictionary<string, string>? renames = null)
        where T : UblObject, new()
    {
        var target = new T();
        CopyMembers(source, target, renames ?? new Dictionary<string, string>());
        return target;
    }

    /// <summary>Copies the members of the source into the target (members of the target the source has not stay as they are).</summary>
    public static void CopyMembers(UblObject source, UblObject target, IReadOnlyDictionary<string, string>? renames = null)
    {
        renames ??= new Dictionary<string, string>();
        var sourceProperties = Properties(source.GetType()).ToDictionary(p => renames.GetValueOrDefault(p.Name, p.Name), StringComparer.Ordinal);
        foreach (var property in Properties(target.GetType()))
        {
            if (!sourceProperties.TryGetValue(property.Name, out var sourceProperty))
            {
                continue;
            }

            var value = sourceProperty.GetValue(source);
            if (value is null)
            {
                continue;
            }

            var targetIsList = IsList(property.PropertyType);
            if (value is IList list and not Array && !targetIsList)
            {
                // A repeated member becomes a single one: its first value
                value = list.Count == 0 ? null : list[0];
            }
            else if ((value is not IList || value is Array) && targetIsList)
            {
                // A single member becomes a repeated one of one value
                var wrapped = new List<object> { value };
                value = wrapped;
            }

            property.SetValue(target, ConvertValue(value, property.PropertyType, renames));
        }
    }

    private static bool IsList(Type type) => type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>);

    private static IEnumerable<PropertyInfo> Properties(Type type) =>
        type.GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(p => p.CanRead && p.CanWrite && p.GetIndexParameters().Length == 0);

    private static object? ConvertValue(object? value, Type targetType, IReadOnlyDictionary<string, string> renames)
    {
        if (value is null)
        {
            return null;
        }

        var nullable = Nullable.GetUnderlyingType(targetType);
        if (nullable is not null)
        {
            targetType = nullable;
        }

        if (value is IList list and not Array && IsList(targetType))
        {
            var itemType = targetType.GetGenericArguments()[0];
            var result = (IList)Activator.CreateInstance(targetType)!;
            foreach (var item in list)
            {
                result.Add(ConvertValue(item, itemType, renames));
            }

            return result;
        }

        if (targetType.IsInstanceOfType(value))
        {
            return UblXmlValue.CopyValue(value);
        }

        if (value is UblObject obj && typeof(UblObject).IsAssignableFrom(targetType) && !targetType.IsAbstract)
        {
            var target = (UblObject)Activator.CreateInstance(targetType)!;
            CopyMembers(obj, target, renames);
            return target;
        }

        throw new InvalidOperationException($"A {value.GetType()} can not be converted to a {targetType}.");
    }
}
