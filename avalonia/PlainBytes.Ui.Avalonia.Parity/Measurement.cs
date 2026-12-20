using System.Text.Json.Serialization;

namespace PlainBytes.Ui.ParityCheck;

// The same shape as scripts/parity/measurement.ts, which explains the fields.

/// <summary>What to measure in a window of this size: a gallery sample, or one of the fixtures of the self-check.</summary>
internal sealed record Page(string Name, double Width, double Height, string? Fixture);

internal sealed record Frame(double X, double Y, double W, double H);

internal sealed record Edge(double Width, double[] Colour);

internal sealed record Shadow(bool Inset, double X, double Y, double Blur, double Spread, double[] Colour);

[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(Box), "box")]
[JsonDerivedType(typeof(Text), "text")]
[JsonDerivedType(typeof(Icon), "icon")]
internal abstract record Thing(int? Item, string Source, bool Cut, Frame? Clip, double X, double Y, double W, double H);

internal sealed record Box(
    int? Item, string Source, bool Cut, Frame? Clip, double X, double Y, double W, double H,
    double[]? Fill, Edge[] Edges, double[] Radius, Shadow[] Shadows) : Thing(Item, Source, Cut, Clip, X, Y, W, H);

internal sealed record Text(
    int? Item, string Source, bool Cut, Frame? Clip, double X, double Y, double W, double H,
    [property: JsonPropertyName("text")] string Words, double Baseline, double[] Colour, double Size, int Weight, string Family,
    bool Italic, bool Underline, int Block) : Thing(Item, Source, Cut, Clip, X, Y, W, H);

internal sealed record Icon(
    int? Item, string Source, bool Cut, Frame? Clip, double X, double Y, double W, double H, double[][] Colours, bool Drawing, Frame? Ink) : Thing(Item, Source, Cut, Clip, X, Y, W, H);

internal sealed record Item(string Name, int? Parent, bool Enabled, int Stops, int Rows, IReadOnlyList<string> Labels);

internal sealed record Shot(int? Item, string State, IReadOnlyList<Frame> Frames, IReadOnlyList<Thing> Things);

internal sealed record Measurement(IReadOnlyList<Item> Items, IReadOnlyList<Shot> Shots, IReadOnlyList<string> Labels, IReadOnlyCollection<string> Problems);
