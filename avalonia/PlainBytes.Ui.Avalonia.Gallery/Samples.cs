using System.Reflection;
using Avalonia.Controls;
using Avalonia.LogicalTree;
using Avalonia.Markup.Xaml;

namespace PlainBytes.Ui.Gallery;

/// <summary>
/// The samples, one for each file in the Samples folder. A file is named after its component's folder under
/// <c>components/</c> and shows what that component's <c>preview.html</c> shows.
/// </summary>
public static class Samples
{
    public static IReadOnlyList<string> Components { get; } =
    [
        .. typeof(Samples).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .Where(attribute => attribute.Key.StartsWith("Samples", StringComparison.Ordinal))
            .Select(attribute => attribute.Value!)
            .Order(StringComparer.Ordinal),
    ];

    public static Control Load(string component) => Components.Contains(component)
        ? (Control)AvaloniaXamlLoader.Load(new Uri($"avares://{typeof(Samples).Assembly.GetName().Name}/Samples/{component}.axaml"))
        : throw new ArgumentException($"There is no sample for {component}.", nameof(component));

    /// <summary>The parts of a sample to compare with the preview: every control with a name, in the preview's order.</summary>
    public static IReadOnlyList<Control> Items(Control sample) =>
        [.. sample.GetLogicalDescendants().OfType<Control>().Where(control => control is { Name: not null, TemplatedParent: null })];
}
