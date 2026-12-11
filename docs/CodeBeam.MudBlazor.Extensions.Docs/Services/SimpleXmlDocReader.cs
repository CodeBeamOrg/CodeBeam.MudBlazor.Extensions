using System.Collections.Concurrent;
using System.Reflection;
using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace MudExtensions.Docs.Services
{
    // One instance is shared by every table (and every circuit), so it is read-only after construction.
    public class SimpleXmlDocReader
    {
        private static readonly ConcurrentDictionary<MemberInfo, string> _memberNames = new();

        private readonly Dictionary<string, string> _summaries = new();

        public SimpleXmlDocReader(string xmlContent)
        {
            var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null };
            using var text = new StringReader(xmlContent);
            using var reader = XmlReader.Create(text, settings);
            var sb = new StringBuilder();

            // Members are read one at a time, so the whole document is never held in memory as a tree.
            reader.MoveToContent();
            while (!reader.EOF)
            {
                if (reader.NodeType != XmlNodeType.Element || reader.Name != "member")
                {
                    reader.Read();
                    continue;
                }

                var member = (XElement)XNode.ReadFrom(reader);
                var name = (string?)member.Attribute("name");
                var summary = member.Element("summary");
                if (name == null || summary == null)
                    continue;

                sb.Clear();
                AppendNodes(sb, summary.Nodes());
                if (sb.Length > 0 && sb[^1] == ' ')
                    sb.Length--;

                // Members without a summary are left out; GetSummary returns null for them.
                if (sb.Length > 0)
                    _summaries[name] = sb.ToString();
            }
        }

        // Element.Value drops tags without text such as <see cref="..." />, so inline tags are rendered by hand.
        private static void AppendNodes(StringBuilder sb, IEnumerable<XNode> nodes)
        {
            foreach (var node in nodes)
            {
                switch (node)
                {
                    case XText text:
                        AppendCollapsed(sb, text.Value);
                        break;
                    case XElement element when element.Name.LocalName is "see" or "seealso":
                        AppendCollapsed(sb, (string?)element.Attribute("langword")
                                            ?? ShortCrefName((string?)element.Attribute("cref"))
                                            ?? (string?)element.Attribute("href")
                                            ?? element.Value);
                        break;
                    case XElement element when element.Name.LocalName is "paramref" or "typeparamref":
                        AppendCollapsed(sb, (string?)element.Attribute("name"));
                        break;
                    case XElement element:
                        AppendNodes(sb, element.Nodes());
                        break;
                }
            }
        }

        // Collapses the line breaks and indentation of the XML into single spaces and drops leading whitespace.
        private static void AppendCollapsed(StringBuilder sb, string? text)
        {
            if (text == null)
                return;

            foreach (var c in text)
            {
                if (char.IsWhiteSpace(c))
                {
                    if (sb.Length > 0 && sb[^1] != ' ')
                        sb.Append(' ');
                }
                else
                {
                    sb.Append(c);
                }
            }
        }

        // "P:Ns.Type`1.Prop" and "M:Ns.Type.Method(System.String)" become "Prop" and "Method".
        private static string? ShortCrefName(string? cref)
        {
            if (string.IsNullOrWhiteSpace(cref))
                return null;

            var name = cref.AsSpan();
            if (name.Length > 1 && name[1] == ':')
                name = name[2..];

            var paren = name.IndexOf('(');
            if (paren >= 0)
                name = name[..paren];

            // Generic arguments such as {System.String} contain dots of their own.
            var brace = name.IndexOf('{');
            if (brace >= 0)
                name = name[..brace];

            name = name[(name.LastIndexOf('.') + 1)..];
            var backtick = name.IndexOf('`');
            return (backtick > 0 ? name[..backtick] : name).ToString();
        }

        public string? GetSummary(MemberInfo member) => GetSummary(GetMemberName(member));

        public string? GetSummary(string memberName) =>
            _summaries.TryGetValue(memberName, out var summary) ? summary : null;

        public static string GetMemberName(MemberInfo member) => _memberNames.GetOrAdd(member, BuildMemberName);

        private static string BuildMemberName(MemberInfo member)
        {
            var sb = new StringBuilder();

            switch (member.MemberType)
            {
                case MemberTypes.TypeInfo or MemberTypes.NestedType:
                    sb.Append("T:");
                    AppendTypeName(sb, (Type)member);
                    break;
                case MemberTypes.Property:
                    sb.Append("P:");
                    AppendTypeName(sb, member.DeclaringType!);
                    sb.Append('.').Append(member.Name);
                    break;
                case MemberTypes.Method:
                    sb.Append("M:");
                    AppendTypeName(sb, member.DeclaringType!);
                    sb.Append('.').Append(member.Name);
                    AppendMethodParameters(sb, (MethodInfo)member);
                    break;
                default:
                    return member.Name;
            }

            return sb.ToString();
        }

        // The definition's full name already has the XML doc form of generic types (Namespace.Type`1).
        private static void AppendTypeName(StringBuilder sb, Type type) =>
            sb.Append(type.IsGenericType ? type.GetGenericTypeDefinition().FullName : type.FullName);

        private static void AppendMethodParameters(StringBuilder sb, MethodInfo method)
        {
            var parameters = method.GetParameters();
            if (parameters.Length == 0)
                return;

            sb.Append('(');
            for (var i = 0; i < parameters.Length; i++)
            {
                if (i > 0)
                    sb.Append(',');
                AppendParameterType(sb, parameters[i].ParameterType);
            }

            sb.Append(')');
        }

        // Generic format: Namespace.Type`1[System.String]; XML doc: Namespace.Type{System.String}
        private static void AppendParameterType(StringBuilder sb, Type type)
        {
            if (type.IsGenericType)
            {
                var name = type.GetGenericTypeDefinition().FullName!;
                var backtick = name.IndexOf('`');
                sb.Append(backtick >= 0 ? name.AsSpan(0, backtick) : name).Append('{');

                var args = type.GetGenericArguments();
                for (var i = 0; i < args.Length; i++)
                {
                    if (i > 0)
                        sb.Append(',');
                    AppendParameterType(sb, args[i]);
                }

                sb.Append('}');
            }
            else if (type.IsArray)
            {
                AppendParameterType(sb, type.GetElementType()!);
                sb.Append("[]");
            }
            else
            {
                sb.Append(type.FullName);
            }
        }
    }
}
