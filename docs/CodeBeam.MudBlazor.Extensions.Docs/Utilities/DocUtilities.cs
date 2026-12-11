
using System.Collections;
using System.Globalization;

namespace MudExtensions.Docs
{
    public static class DocUtilities
    {
        public static string FormatDefaultValue(object? value)
        {
            switch (value)
            {
                case null:
                    return "null";
                case string text:
                    return $"\"{text}\"";
                case bool flag:
                    return flag ? "true" : "false";
                case Enum enumValue:
                    return $"{enumValue.GetType().Name}.{enumValue}";
                case IFormattable formattable:
                    return formattable.ToString(null, CultureInfo.InvariantCulture);
                case Delegate:
                    return "delegate";
                case IEnumerable enumerable:
                    return enumerable.Cast<object?>().Any() ? "[...]" : "[]";
            }

            // Plain objects only print their type name, which reads better as a constructor call.
            var result = value.ToString();
            return string.IsNullOrEmpty(result) || result == value.GetType().ToString()
                ? $"new {GetFriendlyTypeName(value.GetType())}()"
                : result;
        }

        public static string GetFriendlyTypeName(Type type)
        {
            if (type.IsGenericType)
            {
                var genericTypeName = type.GetGenericTypeDefinition().Name;
                var backtickIndex = genericTypeName.IndexOf('`');
                if (backtickIndex > 0)
                    genericTypeName = genericTypeName.Substring(0, backtickIndex);

                var genericArgs = type.GetGenericArguments()
                                      .Select(GetFriendlyTypeName)
                                      .ToArray();

                return $"{genericTypeName}<{string.Join(", ", genericArgs)}>";
            }

            if (type.IsArray)
            {
                return $"{GetFriendlyTypeName(type.GetElementType()!)}[]";
            }

            return type.Name switch
            {
                "String" => "string",
                "Int32" => "int",
                "Boolean" => "bool",
                "Object" => "object",
                "Void" => "void",
                "Decimal" => "decimal",
                "Double" => "double",
                "Single" => "float",
                "Int64" => "long",
                "Int16" => "short",
                "Byte" => "byte",
                _ => type.Name
            };
        }

    }
}
