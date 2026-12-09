using System.Collections.Concurrent;
using System.Reflection;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using MudBlazor;
using MudExtensions.Docs.Services;

namespace MudExtensions.Docs.Components
{
    public partial class DocsApiTable
    {
        // The XML docs are the same for every table, so they are loaded once instead of once per table instance.
        private static readonly ConcurrentDictionary<string, Task<SimpleXmlDocReader?>> _docReaderCache = new();

        private static readonly string[] _xmlFiles =
        {
            "CodeBeam.MudBlazor.Extensions.xml",
            "CodeBeam.MudBlazor.Extensions.Qr.xml",
            "CodeBeam.MudBlazor.Extensions.Code.xml",
            "CodeBeam.MudBlazor.Extensions.CsvMapper.xml"
        };

        private static readonly HashSet<string> _excludedMethods = new()
        {
            "SetParametersAsync", "Equals", "GetHashCode", "GetType", "ToString"
        };

        private readonly Dictionary<string, SimpleXmlDocReader> _docReaders = new();
        private object? _defaultInstance;
        private Type? _defaultInstanceType;
        private string? _search;

        [Inject] private HttpClient Http { get; set; } = default!;

        [Parameter] public Type? Type { get; set; }

        [Parameter] public MudExtensionComponentInfo? Component { get; set; }

        private Type? SafeComponentType =>
            (Type?.IsGenericTypeDefinition == true)
                ? Type?.MakeGenericType(Type.GetGenericArguments().Select(_ => typeof(string)).ToArray())
                : Type;

        private IEnumerable<PropertyInfo> SafeProperties =>
            SafeComponentType?.GetProperties()
                .Where(x => !x.PropertyType.Name.Contains("EventCallback") &&
                            x.Name != "FieldId" && x.Name != "UserAttributes")
                .OrderBy(x => x.Name) ?? Enumerable.Empty<PropertyInfo>();

        private IEnumerable<PropertyInfo> SafeEventProperties =>
            SafeComponentType?.GetProperties()
                .Where(x => x.PropertyType.Name.Contains("EventCallback"))
                .OrderBy(x => x.Name) ?? Enumerable.Empty<PropertyInfo>();

        private IEnumerable<MethodInfo> SafeMethods =>
            SafeComponentType?.GetMethods()
                .Where(x => !x.IsSpecialName &&
                            !_excludedMethods.Contains(x.Name) &&
                            Regex.IsMatch(x.Name[0].ToString(), "[A-Z]"))
                .OrderBy(x => x.Name)
                .ThenBy(x => x.GetParameters().Length) ?? Enumerable.Empty<MethodInfo>();

        protected override async Task OnInitializedAsync()
        {
            foreach (var file in _xmlFiles)
            {
                var reader = await _docReaderCache.GetOrAdd(file, LoadDocReaderAsync);
                if (reader != null)
                {
                    _docReaders[file] = reader;
                }
                else
                {
                    // Don't cache a failed load, so a later table can try again.
                    _docReaderCache.TryRemove(file, out _);
                }
            }
        }

        private async Task<SimpleXmlDocReader?> LoadDocReaderAsync(string file)
        {
            try
            {
                string? xmlContent = null;

                if (OperatingSystem.IsBrowser())
                {
                    xmlContent = await Http.GetStringAsync(file);
                }
                else
                {
                    var xmlPath = Path.Combine(AppContext.BaseDirectory, file);
                    if (File.Exists(xmlPath))
                        xmlContent = await File.ReadAllTextAsync(xmlPath);
                }

                return string.IsNullOrWhiteSpace(xmlContent) ? null : new SimpleXmlDocReader(xmlContent);
            }
            catch
            {
                return null;
            }
        }

        private SimpleXmlDocReader? GetDocReaderFor(Type memberType)
        {
            var asmName = memberType.Assembly.GetName().Name;

            return asmName switch
            {
                "CodeBeam.MudBlazor.Extensions" => _docReaders.GetValueOrDefault("CodeBeam.MudBlazor.Extensions.xml"),
                "CodeBeam.MudBlazor.Extensions.Qr" => _docReaders.GetValueOrDefault("CodeBeam.MudBlazor.Extensions.Qr.xml"),
                "CodeBeam.MudBlazor.Extensions.Code" => _docReaders.GetValueOrDefault("CodeBeam.MudBlazor.Extensions.Code.xml"),
                "CodeBeam.MudBlazor.Extensions.CsvMapper" => _docReaders.GetValueOrDefault("CodeBeam.MudBlazor.Extensions.CsvMapper.xml"),
                _ => null
            };
        }

        private bool Matches(string name, string? summary) =>
            string.IsNullOrWhiteSpace(_search) ||
            name.Contains(_search, StringComparison.OrdinalIgnoreCase) ||
            (summary?.Contains(_search, StringComparison.OrdinalIgnoreCase) ?? false);

        private bool FilterProperty(PropertyInfo property) =>
            Matches(property.Name, GetDocReaderFor(property.DeclaringType!)?.GetSummary(property));

        private bool FilterMethod(MethodInfo method) =>
            Matches(method.Name, GetDocReaderFor(method.DeclaringType!)?.GetSummary(method));

        // Inherited members get a tooltip that tells where they come from.
        private RenderFragment MemberName(MemberInfo member) => builder =>
        {
            var text = member is MethodInfo method ? MethodSignature(method) : member.Name;

            if (member.DeclaringType != null && member.DeclaringType != SafeComponentType)
            {
                builder.OpenComponent<MudTooltip>(0);
                builder.AddAttribute(1, nameof(MudTooltip.Text), "From " + DocUtilities.GetFriendlyTypeName(member.DeclaringType));
                builder.AddAttribute(2, nameof(MudTooltip.ChildContent), (RenderFragment)(inner => AddCode(inner, text)));
                builder.CloseComponent();
            }
            else
            {
                AddCode(builder, text);
            }
        };

        private static void AddCode(RenderTreeBuilder builder, string text)
        {
            builder.OpenElement(0, "code");
            builder.AddAttribute(1, "class", "docs-api-code");
            builder.AddContent(2, text);
            builder.CloseElement();
        }

        // Overloads share a name, so the parameter list is what tells them apart.
        private static string MethodSignature(MethodInfo method)
        {
            var parameters = method.GetParameters()
                .Select(p => $"{DocUtilities.GetFriendlyTypeName(p.ParameterType)} {p.Name}");
            return $"{method.Name}({string.Join(", ", parameters)})";
        }

        private RenderFragment Description(MemberInfo member) => builder =>
        {
            var summary = member.DeclaringType == null ? null : GetDocReaderFor(member.DeclaringType)?.GetSummary(member);
            AddTextOrPlaceholder(builder, summary);
        };

        private static void AddTextOrPlaceholder(RenderTreeBuilder builder, string? text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                builder.OpenElement(0, "span");
                builder.AddAttribute(1, "class", "docs-api-empty");
                builder.AddContent(2, "—");
                builder.CloseElement();
            }
            else
            {
                builder.AddContent(3, text);
            }
        }

        private string DefaultValue(PropertyInfo property)
        {
            if (_defaultInstanceType != SafeComponentType)
            {
                _defaultInstance = TryCreateInstance(SafeComponentType);
                _defaultInstanceType = SafeComponentType;
            }

            if (_defaultInstance == null)
            {
                return "—";
            }

            try
            {
                return DocUtilities.FormatDefaultValue(property.GetValue(_defaultInstance));
            }
            catch
            {
                // A getter that depends on the render context (or throws) has no meaningful default to show.
                return "—";
            }
        }

        private static object? TryCreateInstance(Type? type)
        {
            try
            {
                return (type?.ContainsGenericParameters == false)
                    ? Activator.CreateInstance(type)
                    : null;
            }
            catch
            {
                return null;
            }
        }
    }
}
