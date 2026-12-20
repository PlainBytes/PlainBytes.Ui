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
- The look of buttons, icon buttons, fields, text inputs, selects, checkboxes, switches, radio buttons, number inputs, sliders, tabs, tooltips, menus, flyouts, dialogs, progress bars, scroll bars, expanders, trees and lists, the parts of an app's layout, and classes for spinners, statuses, tags, versions, message bars, empty states, the steps of a run, install lines and terminal output, all below. Other controls keep their Fluent look, with the accent, radii and font above.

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

## Tooltips

Set `ToolTip.Tip` on any control that can take the focus or the pointer:

```xml
<Button Classes="icon" AutomationProperties.Name="Run again">
    <ToolTip.Tip>
        <StackPanel Orientation="Horizontal">
            <TextBlock>Run again</TextBlock>
            <TextBlock Classes="key">Ctrl R</TextBlock>
        </StackPanel>
    </ToolTip.Tip>
    <PathIcon Data="M0 0M24 24M11 4H13V11H20V13H13V20H11V13H4V11H11Z" />
</Button>
<Button ToolTip.Tip="Merges the worktree" ToolTip.Placement="Top">Sign off</Button>
```

- It opens below the control, centred and 8px away, 400ms after the pointer arrives and at once on keyboard focus. Escape closes it, and does nothing else then, so a second Escape closes the dialog or drawer it's in.
- `ToolTip.Placement` puts it elsewhere, such as `Top`, or `BottomEdgeAlignedRight` for the last button of a toolbar. It keeps the 8px, also when there is no room and it opens on the other side. `Pointer` opens it at the pointer.
- `key` is for a shortcut after the words.
- Use a few words. A text longer than 320px, such as a path, wraps.
- With `ToolTip.ServiceEnabled="False"`, your app opens and closes it, and the keyboard does neither.
- A screen reader gets a tooltip that is only text as the help text of the control.

## Menus

`MenuFlyout`, `ContextMenu` and `Menu` need no class:

```xml
<Button Classes="icon" AutomationProperties.Name="More">
    <Button.Flyout>
        <MenuFlyout Placement="BottomEdgeAlignedRight">
            <MenuItem Header="Run again" InputGesture="Ctrl+R">
                <MenuItem.Icon>
                    <PathIcon Data="{StaticResource RunIcon}" />
                </MenuItem.Icon>
            </MenuItem>
            <MenuItem Header="Show timestamps" ToggleType="CheckBox" IsChecked="{Binding ShowTimestamps}" />
            <MenuItem Header="Sort steps by">
                <MenuItem Header="Start time" ToggleType="Radio" GroupName="sort" IsChecked="True" />
                <MenuItem Header="Duration" ToggleType="Radio" GroupName="sort" />
            </MenuItem>
            <Separator />
            <MenuItem Classes="danger" Header="Delete run" />
        </MenuFlyout>
    </Button.Flyout>
    <PathIcon Data="{StaticResource MoreIcon}" />
</Button>
```

- `danger` is for a destructive row. Put it last, after a `Separator`.
- `InputGesture` only shows the shortcut. Add a `KeyBinding` to your window to make it work.
- `ToggleType` and `IsChecked` make a choice: a tick for `CheckBox`, a square for `Radio`. Don't use both in one menu.
- A row with rows inside opens a submenu. Keep to one level.
- The arrow keys skip disabled rows. Escape closes a submenu first and then the menu, and the focus goes back to where it was.
- A menu with many rows scrolls.
- A `Menu` is the menu bar of a window, 32px high.

## Flyouts

A plain `Flyout` is a panel with the same edge, corners and shadow, and 12px round its content. Escape closes it.

```xml
<Button Content="Filter">
    <Button.Flyout>
        <Flyout Placement="BottomEdgeAlignedLeft">
            <CheckBox>Only failed runs</CheckBox>
        </Flyout>
    </Button.Flyout>
</Button>
```

## Dialogs

The class `dialog` makes a `Window` a dialog. Its `Title` is the heading, and the `actions` class puts the buttons at the bottom right:

```xml
<Window xmlns="https://github.com/avaloniaui"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        x:Class="MyApp.DeleteRunDialog"
        Classes="dialog" Title="Delete this run?">
    <StackPanel>
        <TextBlock>Its log, artifacts and worktree branch will be removed. This can't be undone.</TextBlock>
        <StackPanel Classes="actions">
            <Button IsCancel="True" Click="Keep">Keep run</Button>
            <Button Classes="danger-fill" Click="Delete">Delete run</Button>
        </StackPanel>
    </StackPanel>
</Window>
```

```csharp
var isDeleted = await new DeleteRunDialog().ShowDialog<bool>(this);
```

Each button closes it with a result, such as `Close(true)`. Closed in another way, the result is `false`.

- Put the safe action first and the committing one last, and use three at most.
- `IsCancel` makes a button the one for Escape, and `IsDefault` the one for Enter. Give every dialog a button with `IsCancel`, and never make a `danger-fill` button the default.
- The focus starts on the `IsCancel` button when there is a `danger-fill` button. Otherwise it starts on the first field, or on the `IsDefault` button. To start elsewhere, call `Focus()` in `Opened`. When the dialog closes, the focus goes back to the control that opened it.
- A scrim lies over the owner while the dialog is open. Drag the dialog by its title.
- It is 480px wide and as high as its content. `Width` would include the room for the shadow, so set the `DialogWidth` resource in the window for another width: `<x:Double x:Key="DialogWidth">640</x:Double>`.
- For a long body, use a `Grid` with `RowDefinitions="*,Auto"`, the body in a `ScrollViewer` in the first row and the actions in the second. It grows to the height of the screen and then scrolls, with the actions in view.
- A screen reader says the title and then the body. Set `AutomationProperties.HelpText` to say something else.
- A window doesn't take the theme of its owner. When you set `RequestedThemeVariant` on a window instead of the app, set it on its dialogs too.
- On a system that can't show transparent windows, the dialog has square corners and no shadow.
- A window that people resize, such as an editor, stays a plain `Window`.

For a dialog inside the page, put a `HeaderedContentControl` with the class `dialog` and a `Header` in a `Border` with the class `scrim`. The keys and the focus are then up to your app.

## Fields

`field` on a `StackPanel` puts a label, a control and a hint together:

```xml
<StackPanel Classes="field">
    <Label>_Run name</Label>
    <TextBox Text="{Binding Name}" />
    <TextBlock Classes="hint">Shown in the runs list. Optional.</TextBlock>
</StackPanel>
```

A click on the label or its access key focuses the control. The label is also the control's accessible name, and the hint its help text. The control may sit in a panel of its own, such as beside a Browse button. A `Target`, a name or a help text that you set yourself wins. A `DatePicker`, `TimePicker` or `ListBox` isn't connected, so set its name with `AutomationProperties.Name`.

An error turns the edge red, takes the place of the hint and becomes the help text. There are two ways to give one:

- Avalonia's data validation, such as `INotifyDataErrorInfo`, shows its message below the control. This also works without a field.
- A `TextBlock` with the class `error`, for an app that keeps the message in a property. It takes no room while it is empty:

```xml
<StackPanel Classes="field">
    <Label>Workflow name</Label>
    <TextBox Classes="mono" Text="{Binding WorkflowName}" />
    <TextBlock Classes="error" Text="{Binding WorkflowNameError}" />
</StackPanel>
```

The text classes `hint`, `error` and `mono` work on any `TextBlock`. `mono` is for paths, ids and values.

## Text input

| On a `TextBox` | Effect |
|---|---|
| `Classes="mono"` | the code font, for paths, commands and ids |
| `AcceptsReturn="True"` | a text area, which wraps and grows with its text; set `MaxHeight` to make it scroll |
| `Classes="clearButton"` | a button that empties it, while it has the focus |
| `Classes="revealPasswordButton"` | a button that shows the password; set `PasswordChar` too |

The buttons are called "Clear" and "Show password". To translate them, set the string resources `FieldClearText` and `FieldShowPasswordText` in the app's resources.

`UseFloatingPlaceholder` has no effect, because a label always stands above its control. An `AutoCompleteBox` and the date and time pickers keep their Fluent shape, with the fill and edge of a text input.

## Select

A `ComboBox` is as wide as its container and works as you know it from Avalonia: the arrow keys change the choice, Enter opens the list and typing finds an item.

```xml
<StackPanel Classes="field">
    <Label>Workflow</Label>
    <ComboBox ItemsSource="{Binding Workflows}" SelectedItem="{Binding Workflow}" />
</StackPanel>
```

A long list scrolls and builds only the rows in view. `IsEditable="True"` lets the user type a value too.

## Checkboxes and switches

The label stands to the right of the box or the track:

```xml
<CheckBox IsChecked="{Binding KeepBranch}">Keep the branch</CheckBox>
<CheckBox IsThreeState="True" IsChecked="{Binding AllChecks}">All checks</CheckBox>
<ToggleSwitch IsChecked="{Binding RemoteAccess}">Remote access</ToggleSwitch>
```

With `IsThreeState`, a checkbox without a value shows a bar, for some of several items. A checkbox or switch has no room for a validation message, so show its error in a `TextBlock` with the class `error`. A switch shows no "On" and "Off" unless you set `OnContent` and `OffContent`.

## Radio buttons

`radios` on a `StackPanel` makes a group. The label names it:

```xml
<StackPanel Classes="radios">
    <Label>After the run</Label>
    <RadioButton IsChecked="{Binding KeepWorktree}">Keep the worktree</RadioButton>
    <RadioButton IsChecked="{Binding MergeIntoMain}">Merge into main</RadioButton>
    <TextBlock Classes="error" Text="{Binding AfterRunError}" />
</StackPanel>
```

Tab stops once, at the chosen option or else the first. The arrow keys click the next or previous option, so its `Command` runs, and pass one that is disabled or hidden. Another control between the options, such as a `TextBox`, keeps its own stop. Set `GroupName` when the options of one group are in more than one panel or come from a template. Options with another `GroupName`, or in a `radios` panel of their own, are a group with its own stop. Avalonia applies a `GroupName` to the whole window, so give separate groups different names.

An error text turns the edge of every option red. Avalonia has no data validation for `IsChecked`, so use the `TextBlock` with the class `error`. A `hint` works here too.

## Number input

A `NumericUpDown` looks like a text input with two small chevrons. Type a number, use the arrow keys, or click the upper or lower half of the right side:

```xml
<StackPanel Classes="field">
    <Label>Parallel runs</Label>
    <NumericUpDown Minimum="1" Maximum="8" Value="{Binding Runs}" />
    <TextBlock Classes="hint">1 to 8</TextBlock>
</StackPanel>
```

`ShowButtonSpinner="False"` leaves out the chevrons. Letters typed into it show no error, which is how Avalonia's control works, so give the limits in the hint.

## Slider

```xml
<StackPanel Classes="field">
    <Label>Context to keep</Label>
    <DockPanel HorizontalSpacing="{DynamicResource Space3}">
        <TextBlock DockPanel.Dock="Right" Classes="mono" VerticalAlignment="Center" Text="{Binding Keep}" />
        <Slider Maximum="100" Value="{Binding Keep}" />
    </DockPanel>
</StackPanel>
```

Show the value beside it, because the track alone doesn't say it. A vertical or reversed slider and tick marks have the same colours, but prefer the plain horizontal one.

## App shell

The frame of an app: a sidebar beside the page. `app-shell` goes on Avalonia's own `SplitView`, which is another control than the [split view](#split-views) of this package. Use that one for a sidebar that people resize or that holds a tree.

```xml
<SplitView Classes="app-shell">
    <SplitView.Pane>
        <Grid RowDefinitions="*,Auto">
            <StackPanel Spacing="{DynamicResource AppShellItemGap}">
                <RadioButton Classes="nav" GroupName="pages" IsChecked="True"
                             AutomationProperties.Name="Runs" ToolTip.Tip="Runs">
                    <DockPanel>
                        <PathIcon Data="{StaticResource RunsIcon}" />
                        <TextBlock Classes="count" DockPanel.Dock="Right">12</TextBlock>
                        <TextBlock>Runs</TextBlock>
                    </DockPanel>
                </RadioButton>
            </StackPanel>
            <StackPanel Grid.Row="1" Spacing="{DynamicResource AppShellItemGap}">
                <Button Classes="nav" Click="CollapseSidebar"
                        AutomationProperties.Name="Collapse sidebar" ToolTip.Tip="Collapse sidebar">
                    <DockPanel>
                        <PathIcon Data="{StaticResource CollapseIcon}" />
                        <TextBlock>Collapse sidebar</TextBlock>
                    </DockPanel>
                </Button>
            </StackPanel>
        </Grid>
    </SplitView.Pane>
    <DockPanel>
        <HeaderedContentControl DockPanel.Dock="Top" Classes="page-header">
            <HeaderedContentControl.Header>
                <DockPanel>
                    <ToggleButton Classes="icon sidebar-toggle" IsChecked="{Binding $parent[SplitView].IsPaneOpen}"
                                  AutomationProperties.Name="Show sidebar" ToolTip.Tip="Show sidebar">
                        <PathIcon Data="{StaticResource MenuIcon}" />
                    </ToggleButton>
                    <TextBlock AutomationProperties.HeadingLevel="1">Runs</TextBlock>
                    <TextBlock Classes="facts">12 runs</TextBlock>
                </DockPanel>
            </HeaderedContentControl.Header>
            <Button Classes="primary">New run</Button>
        </HeaderedContentControl>
        <Border Classes="page-body" />
    </DockPanel>
</SplitView>
```

- The sidebar follows the width of the window. From 900px it's open, from 600px it's a rail of icons, and below that it's a drawer over the page. The shell sets `DisplayMode` and `IsPaneOpen` for this, so don't set `DisplayMode` yourself.
- Set `IsPaneOpen` to `False` to show the rail in a wide window too, as "Collapse sidebar" does. The shell remembers it when the window gets narrow and wide again.
- The sidebar is always on the left. `PanePlacement="Right"` isn't supported.
- The button with `sidebar-toggle` shows only when there's a drawer. Opening the drawer moves the focus into it. Escape, a click outside it and any `nav` item close it, and the focus goes back.
- Give each `nav` item `AutomationProperties.Name` and `ToolTip.Tip`. The rail hides the label, and then nothing else says what the icon is.
- Use a `RadioButton` for a page and a `Button` for an action. Give the radio buttons one `GroupName`, also when they're in different panels.
- For a context switcher, put a `Button` with `workspace` at the top, round a `Grid`, and give it a `MenuFlyout` as its `Flyout`, with `AutomationProperties.Name` and `ToolTip.Tip`. The rail shows only the first child of the grid, such as a `swatch`. The `TextBlock` with `name` is the name, and any other is a path in mono.
- For a status line, put a `StackPanel` with `note` above the actions. The rail hides it.

## Tabs

A `TabStrip` is a row of 32px tabs on a hairline, with an `indigo` line under the selected one. A `TabControl` with its tabs at the top looks the same, and shows the content of the selected tab below. Its `Padding` is the space around that content, and is 0 unless you set it.

```xml
<TabStrip AutomationProperties.Name="Run views">
    <TabStripItem>Terminal</TabStripItem>
    <TabStripItem>
        <StackPanel Orientation="Horizontal">
            <TextBlock>Artifacts</TextBlock>
            <ContentControl Classes="count">4</ContentControl>
        </StackPanel>
    </TabStripItem>
</TabStrip>
```

- In a tab, a horizontal `StackPanel` gets the gap between its parts. `count` makes a `ContentControl` a small box with a number, and `close` makes a `Button` the 16px close button of a document tab.
- The strip is one Tab stop, at the selected tab. The arrow keys select the tab beside it. The close button doesn't take the focus, so give closing a shortcut, and give the button a name with `AutomationProperties.Name`.
- Tabs that don't fit scroll sideways. They never wrap.
- The look is made for tabs at the top. With another `TabStripPlacement` they work, but have no line of their own beside the content.

## Pane headers

`pane-header` makes a `HeaderedContentControl` the 40px header of a pane or a detail view. Its `Header` says what the pane shows, and its content holds the actions:

```xml
<HeaderedContentControl Classes="pane-header">
    <HeaderedContentControl.Header>
        <DockPanel>
            <DockPanel Classes="path" ToolTip.Tip="src/cart.ts">
                <PathIcon Data="M0 0M24 24M6 3H14L18 7V21H6Z" />
                <TextBlock Classes="name" DockPanel.Dock="Right">cart.ts</TextBlock>
                <TextBlock>src/</TextBlock>
            </DockPanel>
            <TextBlock Classes="facts">2.1 KB</TextBlock>
        </DockPanel>
    </HeaderedContentControl.Header>
    <StackPanel>
        <TabStrip Classes="segmented" AutomationProperties.Name="View">
            <TabStripItem>Rendered</TabStripItem>
            <TabStripItem>Source</TabStripItem>
        </TabStrip>
        <Button>Edit</Button>
    </StackPanel>
</HeaderedContentControl>
```

- A list pane needs only a title: `Header="Files"`. With a count, use a `DockPanel` with a `TextBlock` and a `TextBlock Classes="facts"`.
- When there is no room, the `facts` are cut first, and then the folder, from its left. The actions and the `name` stay. Moving actions into a More menu is up to the app.
- `segmented` makes a `TabStrip` the switch between two or three views of the same thing. Bind it with `SelectedItem` or `SelectedIndex`. It is one Tab stop, and the arrow keys change the view.

## Split views

Two panes side by side or stacked, with a divider that can be dragged. `split` makes a `Border` the frame, `pane` makes a panel one of the panes, and `side` makes it the sunken one:

```xml
<Border Classes="split">
    <Grid x:Name="Panes">
        <Grid.ColumnDefinitions>
            <ColumnDefinition Width="280" MinWidth="180" />
            <ColumnDefinition Width="Auto" />
            <ColumnDefinition Width="*" MinWidth="280" />
        </Grid.ColumnDefinitions>
        <DockPanel Classes="pane side">
            <HeaderedContentControl DockPanel.Dock="Top" Classes="pane-header" Header="Files" />
            <ScrollViewer />
        </DockPanel>
        <GridSplitter Grid.Column="1" AutomationProperties.Name="Resize files" />
        <DockPanel Grid.Column="2" Classes="pane">
            <HeaderedContentControl DockPanel.Dock="Top" Classes="pane-header" Header="Preview" />
            <ScrollViewer />
        </DockPanel>
    </Grid>
</Border>
```

- The divider is the look of every `GridSplitter`, also without the frame: a 1px line with a grip, in a 9px grab area that takes 1px of the layout. Its `Background` is the colour of the line.
- For stacked panes, use rows and set `ResizeDirection="Rows"` on the splitter. It needs that to be drawn across.
- The arrow keys move the divider 16px, and with Shift 64px. Home and End move it to the limits, which are the `MinWidth` and `MaxWidth` of the columns. Enter and a double click put it back where it started.
- To remember the width, store `Panes.ColumnDefinitions[0].Width` and set it in the `Loaded` event of the view. Enter goes back to the size that the divider had first, so a width from the XAML or the constructor would become that size:

```csharp
Loaded += (_, _) => Panes.ColumnDefinitions[0].Width = new GridLength(settings.SideWidth);
```

Showing one pane at a time in a narrow window is up to the app.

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

## Steppers

`steps` makes a `WrapPanel` the row of a run's steps. `step` makes a `Button` the tile of one step, `link` a `Border` the line between two, and `loop` a `HeaderedContentControl` the box round the steps that repeat:

```xml
<WrapPanel Classes="steps">
    <Button Classes="step ok" AutomationProperties.Name="1 plan, agent · 4m 12s, succeeded">
        <Grid ColumnDefinitions="Auto,Auto,*" RowDefinitions="Auto,Auto">
            <TextBlock Classes="number">1</TextBlock>
            <Border Classes="mark" />
            <TextBlock>plan</TextBlock>
            <TextBlock Classes="facts">agent · 4m 12s</TextBlock>
        </Grid>
    </Button>
    <Border Classes="link" />
    <HeaderedContentControl Classes="loop" Header="fix-cycle 2/3">
        <WrapPanel>
            <Button Classes="step running current" AutomationProperties.Name="2 tests, command · 41s, running">
                <Grid ColumnDefinitions="Auto,Auto,*" RowDefinitions="Auto,Auto">
                    <TextBlock Classes="number">2</TextBlock>
                    <PathIcon Classes="spinner" />
                    <TextBlock>tests</TextBlock>
                    <TextBlock Classes="facts">command · 41s</TextBlock>
                </Grid>
            </Button>
        </WrapPanel>
    </HeaderedContentControl>
</WrapPanel>
```

- The state is `ok`, `running`, `wait`, `fail` or `pending`, and colours the mark and the edge. `current` is the selected step and combines with each.
- For a step whose state changes, put both a `mark` and a `spinner` in the grid. The one for the state shows. Bind one class for each state, such as `Classes.running="{Binding IsRunning}"`.
- Give each step `AutomationProperties.Name` with its number, name, facts and state. A screen reader otherwise says only the number.
- Steps that don't fit go on the next line, also in a loop that has a `WrapPanel`. The label of a loop stands 9px above it, so leave room there.

## Install lines

`install-line` makes a `HeaderedContentControl` a shell command with a Copy button:

```xml
<HeaderedContentControl Classes="install-line">dotnet add package PlainBytes.System.Extensions</HeaderedContentControl>
```

- The content is the command, as text. The prompt is the header, `$` unless you set another, and isn't copied.
- The button says "Copied" for 1.4 seconds. Without a clipboard, or when it refuses, the button says "Select to copy". Screen readers say both.
- Change the words with the resources `InstallLineCopyText`, `InstallLineCopiedText` and `InstallLineFailedText`.
- A long command scrolls sideways: with the arrow keys, Home and End when it has the focus.

## Terminal output

`terminal` makes a `ScrollViewer` with a `SelectableTextBlock` the output of a command. Give the parts their colours as runs:

```xml
<ScrollViewer Classes="terminal" AutomationProperties.Name="Run log">
    <SelectableTextBlock>
        <Run Text="10:01:10 " Foreground="{DynamicResource AnsiBrightBlackBrush}" /><Run Text="✓" Foreground="{DynamicResource AnsiGreenBrush}" /><Run Text=" done, exit code 0" /><LineBreak />
        <Run Text="10:04:00 " Foreground="{DynamicResource AnsiBrightBlackBrush}" /><Run Text="waiting on you" Foreground="{DynamicResource AnsiYellowBrush}" FontWeight="Medium" />
    </SelectableTextBlock>
</ScrollViewer>
```

- The theme doesn't read escape codes. Your app maps them to the 16 `Ansi…Brush` resources.
- Two runs on separate lines of XAML get a space between them.
- Give it a `MaxHeight` to have it scroll. The arrow keys, Home and End scroll it when it has the focus.

For a log of more than a few hundred lines, use a `ListBox`. It builds only the lines in view:

```xml
<ListBox Classes="terminal" SelectionMode="Multiple" ItemsSource="{Binding Lines}" AutomationProperties.Name="Run log">
    <ListBox.ItemTemplate>
        <DataTemplate x:DataType="local:LogLine">
            <TextBlock Text="{Binding Text}" Foreground="{Binding Level, Converter={x:Static local:LogLine.Brush}}" />
        </DataTemplate>
    </ListBox.ItemTemplate>
</ListBox>
```

- It selects whole lines. With `SelectionMode="Multiple"`, which a theme can't set, Ctrl and Shift select more than one. The copy keys copy them from top to bottom, as the `ToString()` of each item, so override that when your items aren't strings.
- While the reader is at the end, new lines keep it there, also when the oldest ones go or another `ItemsSource` comes. A new log starts at the top: call `ScrollIntoView` for the last line to start at the end.
- Setting `SelectedIndex` doesn't scroll to the line. Call `ScrollIntoView` too.

## Expanders

An `Expander` needs no class. It is as wide as its place, and a title that is a string is enough. For a short fact at the right of the title, use a grid:

```xml
<Expander IsExpanded="True" AutomationProperties.Name="Advanced settings, 2 changed">
    <Expander.Header>
        <Grid ColumnDefinitions="*,Auto">
            <TextBlock>Advanced settings</TextBlock>
            <TextBlock Grid.Column="1" Classes="facts">2 changed</TextBlock>
        </Grid>
    </Expander.Header>
    <TextBlock TextWrapping="Wrap">Runs stop after 30 minutes and keep their worktree.</TextBlock>
</Expander>
```

- A screen reader says the first text of the title. Give the expander `AutomationProperties.Name` to have it say the fact too.
- It opens at once. Set `ContentTransition` for a motion of your own.
- Put 4px between several.

## File trees

Every `TreeView` has the rows of a file tree, without a class. For an icon, a name and a fact at the right, the header is a grid with the class `row`:

```xml
<TreeView ItemsSource="{Binding Nodes}" AutomationProperties.Name="Files">
    <TreeView.ItemTemplate>
        <TreeDataTemplate ItemsSource="{Binding Children}">
            <Grid Classes="row" ColumnDefinitions="Auto,*,Auto" ToolTip.Tip="{Binding Name}">
                <PathIcon Data="{Binding Icon}" />
                <TextBlock Classes="file" Text="{Binding Name}" />
                <TextBlock Classes="facts" Text="{Binding Change}" />
            </Grid>
        </TreeDataTemplate>
    </TreeView.ItemTemplate>
</TreeView>
```

- The icons are yours: 24 by 24 drawings with a single stroke. They turn indigo in the selected row.
- A long name ends in an ellipsis. With `file`, a name of more than 16 characters is cut in its middle, so its last 10 characters and the extension stay. Put the full name in a tooltip.
- The tree doesn't scroll sideways. Set `ScrollViewer.HorizontalScrollBarVisibility="Auto"` on it if yours has to. Names are then never cut.
- Up, Down, Home and End go through the rows that are open. Shutting a folder round the selected row selects the folder, so Tab can still get past the tree.
- A shut folder builds no rows, and an open one builds all of its rows at once. With thousands of files in one folder, load them in parts or use a list. To load a folder when it opens, give it one placeholder row and replace that when `IsExpanded` turns true.

## Lists

Every `ListBox` is a plain list without a box, and needs no class. Its rows are at least 32px high. A string is enough for a row, and the `row` grid of a [file tree](#file-trees) works here too:

```xml
<ListBox ItemsSource="{Binding Artifacts}" AutomationProperties.Name="Artifacts">
    <ListBox.ItemTemplate>
        <DataTemplate>
            <Grid Classes="row" ColumnDefinitions="Auto,*,Auto">
                <PathIcon Data="{Binding Icon}" />
                <TextBlock Classes="file" Text="{Binding Name}" />
                <TextBlock Classes="facts" Text="{Binding Size}" />
            </Grid>
        </DataTemplate>
    </ListBox.ItemTemplate>
</ListBox>
```

- Selecting is Avalonia's own. `SelectionMode="Multiple"` selects more than one row with Shift, Ctrl and Ctrl+A.
- It builds only the rows in view, so a list can have many thousands.
- There are no lines between the rows. For those, give the rows a `BorderBrush`, a `BorderThickness` and a `CornerRadius` of 0 in a style.
- The suggestions of an `AutoCompleteBox` have these rows too. The date and time pickers keep theirs.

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
