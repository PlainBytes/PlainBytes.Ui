using System.Text.Encodings.Web;
using System.Text.Json;
using Avalonia.Headless;
using PlainBytes.Ui.ParityCheck;

// Called by scripts/parity.ts: reads the pages to measure from one file, and writes the measurements to another and the images to a folder.
if (args is not [var input, var output, .. var rest] || rest.Length > 1)
{
    Console.Error.WriteLine("Usage: PlainBytes.Ui.Avalonia.Parity <pages.json> <measurements.json> [<folder for images>]");
    return 2;
}

var options = new JsonSerializerOptions(JsonSerializerDefaults.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
var pages = JsonSerializer.Deserialize<Page[]>(File.ReadAllText(input), options)!;

using var session = HeadlessUnitTestSession.StartNew(typeof(HeadlessApp));
// Blocks instead of awaiting: the code after an await would run on the session's own thread, and disposing it there never ends.
var measured = session.Dispatch(
    () => pages.ToDictionary(
        page => page.Name,
        page => new[] { "light", "dark" }.ToDictionary(theme => theme, theme => PageReader.Measure(page, theme, rest is [var images] ? Path.Combine(images, $"{page.Name}-{theme}.png") : null))),
    CancellationToken.None).GetAwaiter().GetResult();

File.WriteAllText(output, JsonSerializer.Serialize(measured, options));
return 0;
