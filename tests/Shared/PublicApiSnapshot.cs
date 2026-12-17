using System.Reflection;
using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FluentX.TitleBar.Tests;

/// <summary>Creates and checks a deterministic snapshot of a control's declared CLR API.</summary>
internal static class PublicApiSnapshot
{
    /// <summary>Compares a control's public API with its embedded baseline.</summary>
    public static void AssertMatches(Type type)
    {
        var resourceName = type.Assembly.GetManifestResourceNames()
            .Single(name => name.EndsWith(".PublicApi.snapshot", StringComparison.Ordinal));
        using var resource = type.Assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"The public API snapshot resource '{resourceName}' is missing.");
        using var reader = new StreamReader(resource, Encoding.UTF8);
        var expected = Normalize(reader.ReadToEnd());
        var actual = Normalize(Create(type));

        Assert.AreEqual(expected, actual, $"The public API for '{type.FullName}' changed. Review the change and update its snapshot intentionally.");
    }

    /// <summary>Formats the public declared members as a stable text snapshot.</summary>
    public static string Create(Type type)
    {
        const BindingFlags publicDeclared = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        var nullability = new NullabilityInfoContext();
        var lines = new List<string>
        {
            $"type {type.FullName} : {FormatType(type.BaseType ?? typeof(object))}"
        };

        lines.AddRange(type.GetConstructors(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Select(constructor => $"constructor {type.Name}({FormatParameters(constructor.GetParameters(), nullability)})"));
        lines.AddRange(type.GetFields(publicDeclared)
            .Where(field => !field.IsSpecialName)
            .Select(field => $"field {(field.IsStatic ? "static " : string.Empty)}{FormatType(field.FieldType, nullability.Create(field).ReadState)} {field.Name}"));
        lines.AddRange(type.GetProperties(publicDeclared)
            .Select(property =>
            {
                var hasPublicGetter = property.GetMethod?.IsPublic == true;
                var hasPublicSetter = property.SetMethod?.IsPublic == true;
                var accessors = $"{(hasPublicGetter ? "get;" : string.Empty)}{(hasPublicSetter ? " set;" : string.Empty)}";
                return $"property {FormatType(property.PropertyType, nullability.Create(property).ReadState)} {property.Name} {{{accessors}}}";
            }));
        lines.AddRange(type.GetMethods(publicDeclared)
            .Where(method => !method.IsSpecialName)
            .Select(method =>
                $"method {FormatType(method.ReturnType, nullability.Create(method).ReadState)} {method.Name}({FormatParameters(method.GetParameters(), nullability)})"));

        lines.Sort(StringComparer.Ordinal);
        return string.Join(Environment.NewLine, lines) + Environment.NewLine;
    }

    /// <summary>Formats parameter names and nullable types for snapshot output.</summary>
    private static string FormatParameters(IEnumerable<ParameterInfo> parameters, NullabilityInfoContext nullability) =>
        string.Join(", ", parameters.Select(parameter =>
        {
            var typeName = FormatType(parameter.ParameterType, nullability.Create(parameter).WriteState);
            return $"{typeName} {parameter.Name}";
        }));

    /// <summary>Converts a CLR type and its nullable annotation into stable text.</summary>
    private static string FormatType(Type type, NullabilityState nullableState = NullabilityState.Unknown)
    {
        var name = type.FullName ?? type.Name;
        if (type.IsGenericType)
        {
            var definitionName = type.GetGenericTypeDefinition().FullName ?? type.Name;
            var tick = definitionName.IndexOf('`');
            if (tick >= 0)
            {
                definitionName = definitionName[..tick];
            }

            name = $"{definitionName}<{string.Join(", ", type.GetGenericArguments().Select(argument => FormatType(argument)))}>";
        }

        return nullableState == NullabilityState.Nullable && !type.IsValueType ? $"{name}?" : name;
    }

    /// <summary>Removes platform-specific line endings and trailing newlines.</summary>
    private static string Normalize(string value) => value.Replace("\r\n", "\n", StringComparison.Ordinal).TrimEnd('\n');
}
