using System.Text;

namespace NutrinSports.Admin;

// WinForms multiline edit controls display CRLF. Keep each original line ending
// separately so showing a file never changes its bytes merely by opening it.
internal sealed class WebsiteTextDocument
{
    private string displayText;
    private List<string> endings;
    private readonly string defaultEnding;
    public string DisplayText => displayText;

    public WebsiteTextDocument(string text)
    {
        (displayText, endings) = Read(text);
        defaultEnding = endings.Count == 0 ? "\n" : endings.GroupBy(value => value).OrderByDescending(group => group.Count()).First().Key;
    }

    private static (string Text, List<string> Endings) Read(string text)
    {
        var display = new StringBuilder(text.Length);
        var endings = new List<string>();
        for (int i = 0; i < text.Length; i++)
        {
            if (text[i] == '\r')
            {
                bool pair = i + 1 < text.Length && text[i + 1] == '\n';
                endings.Add(pair ? "\r\n" : "\r");
                if (pair) i++;
                display.Append("\r\n");
            }
            else if (text[i] == '\n') { endings.Add("\n"); display.Append("\r\n"); }
            else display.Append(text[i]);
        }
        return (display.ToString(), endings);
    }

    private static bool SplitsNewline(string value, int position) =>
        position > 0 && position < value.Length && value[position - 1] == '\r' && value[position] == '\n';
    private static int CountNewlines(string value, int start, int end)
    {
        int count = 0;
        for (int i = start; i < end; i++) if (value[i] == '\n') count++;
        return count;
    }

    public void Update(string editorText)
    {
        string next = Read(editorText).Text;
        if (next == displayText) return;
        int prefix = 0, suffix = 0;
        if (next.Length > displayText.Length)
        {
            // Insertion: preserve the existing ending after the inserted text.
            while (suffix < displayText.Length && suffix < next.Length && displayText[^(suffix + 1)] == next[^(suffix + 1)]) suffix++;
            while (suffix > 0 && (SplitsNewline(displayText, displayText.Length - suffix) || SplitsNewline(next, next.Length - suffix))) suffix--;
        }
        while (prefix < displayText.Length - suffix && prefix < next.Length - suffix && displayText[prefix] == next[prefix]) prefix++;
        while (prefix > 0 && (SplitsNewline(displayText, prefix) || SplitsNewline(next, prefix))) prefix--;
        if (suffix == 0)
        {
            // Deletion: preserve the existing ending before the removed text.
            while (suffix < displayText.Length - prefix && suffix < next.Length - prefix && displayText[^(suffix + 1)] == next[^(suffix + 1)]) suffix++;
            while (suffix > 0 && (SplitsNewline(displayText, displayText.Length - suffix) || SplitsNewline(next, next.Length - suffix))) suffix--;
        }
        int keptStart = CountNewlines(displayText, 0, prefix);
        int keptEnd = CountNewlines(displayText, displayText.Length - suffix, displayText.Length);
        int inserted = CountNewlines(next, prefix, next.Length - suffix);
        var updated = endings.Take(keptStart).ToList();
        updated.AddRange(Enumerable.Repeat(defaultEnding, inserted));
        updated.AddRange(endings.Skip(endings.Count - keptEnd));
        displayText = next; endings = updated;
    }

    public string GetText(string editorText)
    {
        Update(editorText);
        var result = new StringBuilder(displayText.Length);
        int index = 0;
        for (int i = 0; i < displayText.Length; i++)
        {
            if (displayText[i] == '\r' && i + 1 < displayText.Length && displayText[i + 1] == '\n') { result.Append(endings[index++]); i++; }
            else result.Append(displayText[i]);
        }
        return result.ToString();
    }
}
