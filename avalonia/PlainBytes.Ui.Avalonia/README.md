# PlainBytes.Ui.Avalonia

PlainBytes design tokens, fonts and control themes for Avalonia 12.2.1 or later, on top of the Fluent theme.

## Install

```sh
dotnet add package PlainBytes.Ui.Avalonia
```

Add the theme after `FluentTheme` in `App.axaml`. The Fluent theme comes with the package:

```xml
<Application xmlns="https://github.com/avaloniaui"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:pb="using:PlainBytes.Ui"
             x:Class="MyApp.App">
    <Application.Styles>
        <FluentTheme />
        <pb:PlainBytesTheme />
    </Application.Styles>
</Application>
```

Light and dark follow the app's theme variant, which follows the system unless you set `RequestedThemeVariant`.

## What it sets

- The design tokens, as resources.
- Archivo in weights 400, 500, 600 and 700, and JetBrains Mono in 400 and 500, as `FontSans` and `FontMono`. Both fonts are in the package.
- The Fluent accent, corner radii and focus ring.
- The look of buttons, icon buttons, scroll bars and progress bars, and classes for spinners, statuses, tags, versions, message bars and empty states. Other controls keep their Fluent look, with the accent, radii and font above.

## Buttons

A plain `Button` is the 32px app button. Classes change its kind and size:

| Class | Effect |
|---|---|
| none | secondary: a grey fill with an edge |
| `primary` | the one main action |
| `ghost` | no fill or edge |
| `danger` | red label, for opening a destructive action |
| `danger-fill` | red fill, for confirming it |
| `l` | the 40px site size |

Use one kind at a time. `l` combines with every kind:

```xml
<StackPanel Orientation="Horizontal" Spacing="{DynamicResource Space2}">
    <Button Classes="primary">Save</Button>
    <Button>Cancel</Button>
    <Button Classes="danger">Delete</Button>
    <Button Classes="ghost l">Changelog</Button>
</StackPanel>
```

To put an icon beside the label, use a `StackPanel` with the gap from the tokens:

```xml
<Button Classes="primary">
    <StackPanel Orientation="Horizontal" Spacing="{DynamicResource AppButtonIconGap}">
        <PathIcon Width="{DynamicResource IconS}" Height="{DynamicResource IconS}"
                  Data="M0 0M24 24M11 4H13V11H20V13H13V20H11V13H4V11H11Z" />
        <TextBlock VerticalAlignment="Center">Add</TextBlock>
    </StackPanel>
</Button>
```

A plain button that sets only `Background` keeps its edge. `BorderThickness="0"` removes it:

```xml
<Button Background="{DynamicResource IndigoTintBrush}" BorderThickness="0">Filter</Button>
```

## Icon buttons

`icon` makes a `Button` or a `ToggleButton` a 32px square around one 20px `PathIcon`. It combines with `s`, for a 24px square with a 16px icon, and with `danger`. The other button classes don't apply to it. Give it a tooltip and an accessible name with the same words:

```xml
<StackPanel Orientation="Horizontal" Spacing="{DynamicResource Space1}">
    <Button Classes="icon" ToolTip.Tip="Add" AutomationProperties.Name="Add">
        <PathIcon Data="M0 0M24 24M11 4H13V11H20V13H13V20H11V13H4V11H11Z" />
    </Button>
    <ToggleButton Classes="icon s" ToolTip.Tip="Split view" AutomationProperties.Name="Split view">
        <PathIcon Data="M0 0M24 24M3 4H21V20H3ZM5 6V18H11V6ZM13 6V18H19V6Z" />
    </ToggleButton>
    <Button Classes="icon danger" ToolTip.Tip="Remove" AutomationProperties.Name="Remove">
        <PathIcon Data="M0 0M24 24M4 11H20V13H4Z" />
    </Button>
</StackPanel>
```

A `PathIcon` stretches its drawing to the full size. Start the path data with `M0 0M24 24` to keep the margin of an icon drawn on a 24px grid.

## Scroll bars

Scroll bars take their own space and never hide while there is something to scroll. To let them lie over the content of one control instead, set `ScrollViewer.AllowAutoHide="True"` on it. They stay visible there too:

```xml
<ListBox ScrollViewer.AllowAutoHide="True" />
```

The theme sets Fluent's `ScrollBarSize` to 8. Controls that size their bars from it, such as a `DataGrid`, change with it.

## Spinners

`spinner` makes a `PathIcon` without `Data` a 16px spinner, for work that lasts longer than about 300ms. The hexagon is for one thing that is running, and `rhombi` for background work. `m` is 20px, for toolbars, and `l` is 32px, for a panel that is loading:

```xml
<StackPanel Orientation="Horizontal" Spacing="{DynamicResource Space2}">
    <PathIcon Classes="spinner" AutomationProperties.Name="Loading run" />
    <PathIcon Classes="spinner rhombi m" AutomationProperties.Name="Syncing" />
</StackPanel>
```

When the word is beside the spinner, set `AutomationProperties.AccessibilityView="Raw"` on it instead of a name, so a screen reader doesn't say it twice.

A spinner redraws in every frame while it is visible, and stops when it or a parent is hidden. One that is only scrolled out of view or see-through, such as with `Opacity="0"`, keeps redrawing, so set `IsVisible` to hide spinners you don't need.

A spinner is `indigo` wherever it stands, which can't be seen on a `primary` button and hardly on a `danger-fill` one. Give it the colour of the label there, `OnIndigoBrush` or `SurfaceBrush`:

```xml
<Button Classes="primary">
    <PathIcon Classes="spinner" Foreground="{DynamicResource OnIndigoBrush}" AutomationProperties.Name="Saving" />
</Button>
```

It stands still when the system asks for less motion, which is when "Animation effects" is turned off on Windows or "Reduce motion" is turned on in macOS. The setting is read when a spinner appears. On Linux there is nothing to read, so offer your own setting there. `ReduceMotion` in the app's resources wins over the system on every platform:

```xml
<Application.Resources>
    <x:Boolean x:Key="ReduceMotion">True</x:Boolean>
</Application.Resources>
```

## Statuses

`status` makes a `ContentControl` a mark and a word. The content is the word, because the colour alone isn't enough:

| Class | Mark |
|---|---|
| `running` | the hexagon spinner |
| `ok` | filled, green |
| `fail` | filled, red |
| `wait` | filled, amber |
| `interrupted` | hollow, amber |
| `cancelled`, `pending` | hollow, grey |
| `unknown` | filled, grey |

`chip` adds a fill, for a status that stands on its own:

```xml
<StackPanel Orientation="Horizontal" Spacing="{DynamicResource Space4}">
    <ContentControl Classes="status ok">succeeded</ContentControl>
    <ContentControl Classes="status chip running">running</ContentControl>
</StackPanel>
```

To bind the state, bind one class for each state you use:

```xml
<ContentControl Classes="status" Classes.running="{Binding IsRunning}" Classes.ok="{Binding IsOk}"
                Content="{Binding StatusText}" />
```

`mark` makes a `Border` the mark alone, with the same classes except `running`. A screen reader doesn't see it, so put the word beside it or in the accessible name of its parent:

```xml
<Border Classes="mark fail" />
```

## Tags

`tag` makes a `ContentControl` a small label that names a kind. Without another class it is grey. `indigo` is for structure, `ok`, `fail` and `wait` are for an outcome, and `mono` is for ids and names from code:

```xml
<StackPanel Orientation="Horizontal" Spacing="{DynamicResource Space2}">
    <ContentControl Classes="tag">agent</ContentControl>
    <ContentControl Classes="tag indigo">loop</ContentControl>
    <ContentControl Classes="tag mono">feature/tags</ContentControl>
</StackPanel>
```

`swatch` makes a `Border` a small square in a colour from `Cat1Brush` to `Cat8Brush`, beside the name of a workspace or a series:

```xml
<StackPanel Orientation="Horizontal" Spacing="{DynamicResource Space2}">
    <Border Classes="swatch" Background="{DynamicResource Cat2Brush}" />
    <TextBlock>api</TextBlock>
</StackPanel>
```

## Versions

`version` makes a `ContentControl` a chip for a version, written as it was tagged. `latest` adds the word "Latest", for the newest entry only:

```xml
<ContentControl Classes="version latest">1.2.0</ContentControl>
```

To translate the word, add it to the app's resources as `VersionChipLatest`:

```xml
<x:String x:Key="VersionChipLatest">Neueste</x:String>
```

## Message bars

`message` makes a `HeaderedContentControl` a band that says something about the whole view. The header is a bold word and the content one sentence. Without another class it informs. `ok` is for a result, `wait` for something the user must do, and `fail` for something that broke:

```xml
<HeaderedContentControl Classes="message ok" Header="Saved">The workflow is checked and saved.</HeaderedContentControl>
```

For actions, put a `WrapPanel` in it with the sentence first, then a `StackPanel` with the `actions` class and at most two buttons:

```xml
<HeaderedContentControl Classes="message fail" Header="Agent stopped" IsVisible="{Binding IsStopped}">
    <WrapPanel>
        <TextBlock>Runs are paused until it restarts.</TextBlock>
        <StackPanel Classes="actions">
            <Button Command="{Binding Restart}">Restart agent</Button>
        </StackPanel>
    </WrapPanel>
</HeaderedContentControl>
```

When the bar is narrow, the buttons drop below the sentence, and the sentence below the word.

The bar has no close button. Add a "Dismiss" action that hides it when the user may close it.

On Windows and macOS, a screen reader says the word and the sentence when the bar appears and when they change. `fail` interrupts it, and the others wait their turn. Avalonia can't announce on Linux, so there the bar is read only when the user reaches it. To have something else said, set `AutomationProperties.Name`.

## Empty states

`empty` lays out a `StackPanel` for a view without content: an icon, a title, one sentence and at most one button.

```xml
<StackPanel Classes="empty">
    <PathIcon Data="M0 0M24 24M4 11H20V13H4Z" />
    <TextBlock Classes="title" AutomationProperties.HeadingLevel="2">No runs in this workspace</TextBlock>
    <TextBlock>Pick a workflow and give it a goal.</TextBlock>
    <Button Classes="primary">New run</Button>
</StackPanel>
```

`HeadingLevel` makes the title a heading for screen readers, which skip the icon. Use the level that fits the page. The space around the panel is its `Margin`.

## Progress bars

A `ProgressBar` is 8px thick and as wide as its container, but at least 200px. Set a smaller `MinWidth` where that is too wide. `ShowProgressText` puts the value beside it. Give it a name:

```xml
<ProgressBar Value="62" ShowProgressText="True" AutomationProperties.Name="Indexing files" />
```

With `IsIndeterminate` it is an empty track that doesn't move, and a screen reader still reads the `Value`. Use a spinner when the amount of work isn't known. Set a `Height` on a vertical bar unless its container gives it one.

## Tokens in your own XAML

Use `DynamicResource`, so colours change with the theme variant:

```xml
<Border Padding="{DynamicResource Space4Inset}"
        Background="{DynamicResource SurfaceRaisedBrush}"
        BorderBrush="{DynamicResource LineBrush}"
        BorderThickness="{DynamicResource HairlineThickness}"
        CornerRadius="{DynamicResource RadiusM}">
    <TextBlock Foreground="{DynamicResource InkMutedBrush}"
               FontFamily="{DynamicResource TypeAppBodyFamily}"
               FontSize="{DynamicResource TypeAppBodySize}"
               FontWeight="{DynamicResource TypeAppBodyWeight}"
               Text="Updated 26 Nov 2026" />
</Border>
```

A key is the token's name in Pascal case: `surface-raised` is the colour `SurfaceRaised` and the brush `SurfaceRaisedBrush`. A space is a number, such as `Space4` for `Spacing`, and `Space4Inset` is the same space as left and right padding. The [token list](https://plainbytes.github.io/PlainBytes.Ui/tokens/) says what each one is for.

## Links

- Catalogue: https://plainbytes.github.io/PlainBytes.Ui/components/
- Source and changelog: https://github.com/PlainBytes/PlainBytes.Ui

## Licence

Apache-2.0. The fonts are under the SIL Open Font License 1.1, in `licenses/`.
