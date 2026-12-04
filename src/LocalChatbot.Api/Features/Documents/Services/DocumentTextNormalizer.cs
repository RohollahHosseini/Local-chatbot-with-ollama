using System.Text;
using System.Text.RegularExpressions;

namespace LocalChatbot.Api.Features.Documents.Services;

public sealed class DocumentTextNormalizer : ITextNormalizer
{
    public string Normalize(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return string.Empty;

        text = text.Normalize(NormalizationForm.FormKC);

        text = text
            .Replace('\0', ' ')
            .Replace('ي', 'ی')
            .Replace('ك', 'ک')
            .Replace("ـ", "");

        //if (string.IsNullOrWhiteSpace(text))
        //    return string.Empty;

        //// Normalize Unicode characters.
        //text = text.Normalize(NormalizationForm.FormKC);

        //// Normalize Arabic characters to Persian equivalents.
        //text = text
        //    .Replace('\u064A', '\u06CC') // ي -> ی
        //    .Replace('\u0643', '\u06A9'); // ك -> ک

        //// Remove Arabic Tatweel.
        //text = text.Replace("\u0640", string.Empty);

        //// Normalize line endings.
        //text = text
        //    .Replace("\r\n", "\n")
        //    .Replace('\r', '\n');

        //// Remove unnecessary spaces and tabs.
        //text = Regex.Replace(text, @"[ \t]+", " ");

        //// Remove spaces around line breaks.
        //text = Regex.Replace(text, @" *\n *", "\n");

        //// Keep at most two consecutive line breaks.
        //text = Regex.Replace(text, @"\n{3,}", "\n\n");

        //return text.Trim();
        return text;
    }
}
