using System.Text.RegularExpressions;

namespace Project_IT.Helpers
{
    public static class HtmlSanitizerHelper
    {
        private static readonly Regex DangerousTagBlockRegex = new Regex(
            @"<\s*(script|iframe|object|embed|form|style|applet|meta|link|base|svg)[^>]*>[\s\S]*?<\s*/\s*\1\s*>",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex DangerousSelfClosingTagRegex = new Regex(
            @"<\s*/?\s*(script|iframe|object|embed|form|style|applet|meta|link|base|svg)\b[^>]*>",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex EventHandlerAttributeRegex = new Regex(
            @"\s+on[a-z]+\s*=\s*(?:""[^""]*""|'[^']*'|[^\s>]+)",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex DangerousUriAttributeRegex = new Regex(
            @"(href|src|action|formaction|xlink:href)\s*=\s*(?:""\s*(?:javascript|vbscript|data):[^""]*""|'\s*(?:javascript|vbscript|data):[^']*'|(?:javascript|vbscript|data):[^\s>]+)",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        public static string Sanitize(string html)
        {
            if (string.IsNullOrWhiteSpace(html))
            {
                return string.Empty;
            }

            string sanitized = DangerousTagBlockRegex.Replace(html, string.Empty);
            sanitized = DangerousSelfClosingTagRegex.Replace(sanitized, string.Empty);
            sanitized = EventHandlerAttributeRegex.Replace(sanitized, string.Empty);
            sanitized = DangerousUriAttributeRegex.Replace(sanitized, "$1=\"#\"");

            return sanitized;
        }
    }
}
