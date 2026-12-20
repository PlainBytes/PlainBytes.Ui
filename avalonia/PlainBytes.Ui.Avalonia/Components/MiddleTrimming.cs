using System.Globalization;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;

namespace PlainBytes.Ui;

/// <summary>
/// Cuts a file name in its middle, so its last ten characters and with them the extension stay. A short name, where that
/// would leave nothing of its start, is cut at its end. As on the web.
/// </summary>
internal sealed class MiddleTrimming : TextTrimming
{
    private const string Ellipsis = "…";
    private const int Short = 16;
    private const int Tail = 10;

    public static readonly MiddleTrimming File = new();

    public override TextCollapsingProperties CreateCollapsingProperties(TextCollapsingCreateInfo createInfo) =>
        new Properties(createInfo.Width, createInfo.TextRunProperties, createInfo.FlowDirection);

    public override string ToString() => nameof(MiddleTrimming);

    private sealed class Properties(double width, TextRunProperties style, FlowDirection direction) : TextCollapsingProperties
    {
        public override double Width => width;

        public override TextRun Symbol { get; } = new TextCharacters(Ellipsis, style);

        public override FlowDirection FlowDirection => direction;

        public override TextRun[]? Collapse(TextLine textLine)
        {
            // Characters as a reader counts them, which can be more than one char each.
            var text = string.Concat(textLine.TextRuns.Select(run => run.Text.ToString()));
            var starts = StringInfo.ParseCombiningCharacters(text);
            if (starts.Length <= Short) return new TextTrailingCharacterEllipsis(Ellipsis, width, style, direction).Collapse(textLine);

            var first = textLine.FirstTextSourceIndex;
            double WidthOf(int start, int end) => end <= start ? 0 : textLine.GetTextBounds(first + start, end - start).Sum(part => part.Rectangle.Width);
            using var symbol = new TextLayout(Ellipsis, style.Typeface, style.FontRenderingEmSize, style.ForegroundBrush);
            var tail = starts[^Tail];
            var free = width - symbol.WidthIncludingTrailingWhitespace - WidthOf(tail, text.Length);
            var head = starts.TakeWhile(start => start <= tail && WidthOf(0, start) <= free).LastOrDefault();
            return new TextLeadingPrefixCharacterEllipsis(Ellipsis, head, width, style, direction).Collapse(textLine);
        }
    }
}
