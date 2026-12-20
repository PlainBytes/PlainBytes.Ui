using Avalonia.Controls;
using Avalonia.Media;

namespace PlainBytes.Ui.Gallery;

/// <summary>A group of components in the catalogue, which is a page of the gallery.</summary>
/// <param name="Icon">Path data in a 24px square. The lines are outlines, because a PathIcon fills its data.</param>
public sealed record SampleGroup(string Name, string Icon, IReadOnlyList<string> Components)
{
    public static IReadOnlyList<SampleGroup> All { get; } =
    [
        new("App actions", "M0 0M24 24M2.75 4.25H21.25V10.75H2.75ZM4.25 5.75V9.25H19.75V5.75ZM2.75 13.25H21.25V19.75H2.75ZM4.25 14.75V18.25H19.75V14.75Z",
            ["AppButton", "IconButton", "Tooltip", "Menu"]),
        new("App feedback", "M0 0M24 24M2.75 3.75H21.25V17.75H12.28L7.25 21.77V17.75H2.75ZM4.25 5.25V16.25H8.75V18.65L11.75 16.25H19.75V5.25Z",
            ["Spinner", "ProgressBar", "StatusBadge", "Tag", "MessageBar", "Dialog", "EmptyState"]),
        new("App forms", "M0 0M24 24M2.75 6.25H21.25V17.75H2.75ZM4.25 7.75V16.25H19.75V7.75ZM6.25 9.25H7.75V14.75H6.25Z",
            ["Field", "Radio", "NumberInput", "Slider"]),
        new("App layout", "M0 0M24 24M2.75 3.75H21.25V20.25H2.75ZM4.25 5.25V18.75H8.25V5.25ZM9.75 5.25V8.25H19.75V5.25ZM9.75 9.75V18.75H19.75V9.75Z",
            ["AppShell", "Tabs", "Stepper", "Expander", "List", "SplitView", "PaneHeader", "FileTree"]),
        new("App content", "M0 0M24 24M2.75 3.75H21.25V20.25H2.75ZM4.25 5.25V18.75H19.75V5.25ZM6.44 9L7.5 7.94L11.56 12L7.5 16.06L6.44 15L9.44 12ZM12.25 14.5H17.25V16H12.25Z",
            ["Terminal"]),
        new("Actions", "M0 0M24 24M2.75 6.25H21.25V17.75H2.75ZM4.25 7.75V16.25H19.75V7.75ZM8.25 11.25H15.75V12.75H8.25Z",
            ["Button"]),
        new("Release data", "M0 0M24 24M2.75 2.75H12.31L21.56 12L12 21.56L2.75 12.31ZM4.25 4.25V11.69L12 19.44L19.44 12L11.69 4.25ZM6.5 6.5H9V9H6.5Z",
            ["VersionChip", "InstallLine"]),
    ];
}

/// <summary>An item of the sidebar.</summary>
public sealed class GalleryPage(SampleGroup group, bool isCurrent)
{
    public SampleGroup Group { get; } = group;
    public Geometry Icon { get; } = Geometry.Parse(group.Icon);
    public bool IsCurrent { get; set; } = isCurrent;
}

/// <summary>A part of a page: a component's sample under its name.</summary>
public sealed record GallerySection(string Component, Control Sample);
