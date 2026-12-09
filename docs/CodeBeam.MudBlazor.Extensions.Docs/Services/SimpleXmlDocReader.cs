using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace MudExtensions.Docs.Services
{
    public class SimpleXmlDocReader
    {
        private readonly Dictionary<string, string> _summaries;

        public SimpleXmlDocReader(string xmlContent)
        {
            var doc = XDocument.Parse(xmlContent);

            _summaries = doc.Descendants("member")
                .Where(m => m.Attribute("name") != null)
                .ToDictionary(
                    m => m.Attribute("name")!.Value,
                    m => CleanSummaryText(m.Element("summary"))
                );
        }

        private static string CleanSummaryText(XElement? summary)
        {
            if (summary == null)
                return "";

            // Collapse the line breaks and indentation of the XML into single spaces.
            return Regex.Replace(RenderNodes(summary.Nodes()), @"\s+", " ").Trim();
        }

        // Element.Value drops tags without text such as <see cref="..." />, so inline tags are rendered by hand.
        private static string RenderNodes(IEnumerable<XNode> nodes)
        {
            var sb = new StringBuilder();
            foreach (var node in nodes)
            {
                switch (node)
                {
                    case XText text:
                        sb.Append(text.Value);
                        break;
                    case XElement element when element.Name.LocalName is "see" or "seealso":
                        sb.Append(element.Attribute("langword")?.Value
                                  ?? ShortCrefName(element.Attribute("cref")?.Value)
                                  ?? element.Attribute("href")?.Value
                                  ?? element.Value);
                        break;
                    case XElement element when element.Name.LocalName is "paramref" or "typeparamref":
                        sb.Append(element.Attribute("name")?.Value);
                        break;
                    case XElement element:
                        sb.Append(RenderNodes(element.Nodes()));
                        break;
                }
            }

            return sb.ToString();
        }

        // "P:Ns.Type`1.Prop" and "M:Ns.Type.Method(System.String)" become "Prop" and "Method".
        private static string? ShortCrefName(string? cref)
        {
            if (string.IsNullOrWhiteSpace(cref))
                return null;

            var name = cref.Length > 1 && cref[1] == ':' ? cref[2..] : cref;
            name = Regex.Replace(name, @"\(.*\)", "");
            name = Regex.Replace(name, @"\{.*\}", "");
            name = name[(name.LastIndexOf('.') + 1)..];
            var backtick = name.IndexOf('`');
            return backtick > 0 ? name[..backtick] : name;
        }

        private static string GetParameterTypeName(Type type)
        {
            if (type.IsGenericType)
            {
                var mainType = type.GetGenericTypeDefinition().FullName;
                var genericArgs = type.GetGenericArguments().Select(GetParameterTypeName);
                // Generic format: Namespace.Type`1[System.String]
                // XML doc: Namespace.Type{System.String}
                mainType = mainType?.Split('`')[0] ?? "";
                return $"{mainType}{{{string.Join(",", genericArgs)}}}";
            }

            // Array tipi için []
            if (type.IsArray)
            {
                return $"{GetParameterTypeName(type.GetElementType()!)}[]";
            }

            return type.FullName ?? type.Name;
        }

        public string? GetSummary(MemberInfo member)
        {
            var memberName = GetMemberName(member);
            return _summaries.TryGetValue(memberName, out var summary) ? summary : null;
        }

        public string? GetSummary(string memberName)
        {
            return _summaries.TryGetValue(memberName, out var var) ? var : null;
        }

        public static string GetMemberName(MemberInfo member)
        {
            return member.MemberType switch
            {
                MemberTypes.TypeInfo or MemberTypes.NestedType => $"T:{FormatTypeName((Type)member)}",
                MemberTypes.Property => $"P:{FormatTypeName(member.DeclaringType!)}.{member.Name}",
                MemberTypes.Method => $"M:{FormatTypeName(member.DeclaringType!)}.{member.Name}{FormatMethodParameters((MethodInfo)member)}",
                _ => member.Name
            };
        }

        private static string FormatTypeName(Type type)
        {
            if (type.IsGenericType)
            {
                var baseName = type.FullName?.Split('`')[0]; // Remove `1, `2 etc.
                var argCount = type.GetGenericArguments().Length;
                return $"{baseName}`{argCount}";
            }

            return type.FullName!;
        }

        private static string FormatMethodParameters(MethodInfo method)
        {
            var parameters = method.GetParameters();
            if (parameters.Length == 0) return "";

            var formatted = string.Join(",", parameters.Select(p => FormatParameterType(p.ParameterType)));
            return $"({formatted})";
        }

        private static string FormatParameterType(Type type)
        {
            if (type.IsGenericType)
            {
                var genericTypeName = type.GetGenericTypeDefinition().FullName!.Split('`')[0];
                var args = string.Join(",", type.GetGenericArguments().Select(FormatParameterType));
                return $"{genericTypeName}{{{args}}}";
            }

            if (type.IsArray)
                return $"{FormatParameterType(type.GetElementType()!)}[]";

            return type.FullName!;
        }

    }
}
