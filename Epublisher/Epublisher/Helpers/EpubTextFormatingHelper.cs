using Epublisher.DataEntities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace Epublisher.Helpers
{
    internal readonly record struct TextFormatResult(string UpdatedText, int NewSelectionStart, int NewSelectionEnd);
    public enum LinkWrapperStyle { Plain, Subscript, Superscript }
    internal static class EpubTextFormatingHelper
    {
        public static TextFormatResult ApplyBold(string text, int selStart, int selEnd) =>
            ToggleWrapSelection(text, selStart, selEnd, "<strong>", "</strong>");

        public static TextFormatResult ApplyItalic(string text, int selStart, int selEnd) =>
            ToggleWrapSelection(text, selStart, selEnd, "<em>", "</em>");

        public static TextFormatResult ApplyUnderline(string text, int selStart, int selEnd) =>
            ToggleWrapSelection(text, selStart, selEnd, "<u>", "</u>");

        public static TextFormatResult ApplyStrikethrough(string text, int selStart, int selEnd) =>
            ToggleWrapSelection(text, selStart, selEnd, "<del>", "</del>");

        public static TextFormatResult ApplyHeading(string text, int selStart, int selEnd, int level = 2)
        {
            int clampedLevel = Math.Clamp(level, 1, 3);
            return ToggleWrapSelection(text, selStart, selEnd, $"<h{clampedLevel}>", $"</h{clampedLevel}>");
        }

        public static TextFormatResult ApplyParagraph(string text, int selStart, int selEnd) =>
            ToggleWrapSelection(text, selStart, selEnd, "<p>", "</p>");

        public static TextFormatResult ApplyAlignment(string text, int selStart, int selEnd, string align)
        {
            string safeAlign = align.ToLowerInvariant() switch
            {
                "center" => "center",
                "right" => "right",
                "justify" => "justify",
                _ => "left"
            };

            string openTag = $"<p style=\"text-align: {safeAlign}; text-indent: 0;\">";
            const string closeTag = "</p>";

            return ToggleWrapSelection(text, selStart, selEnd, openTag, closeTag);
        }
        public static TextFormatResult ApplyBottomText(string text, int selStart, int selEnd)
        {
            text ??= string.Empty;
            int start = Math.Clamp(Math.Min(selStart, selEnd), 0, text.Length);
            int end = Math.Clamp(Math.Max(selStart, selEnd), 0, text.Length);

            string bottomContent;
            string workingText = text;

            if (start < end)
            {
                bottomContent = text.Substring(start, end - start).Trim();
                workingText = text.Remove(start, end - start);
                workingText = Regex.Replace(workingText, @"<p(?:\s[^>]*)?>\s*</p>", string.Empty, RegexOptions.IgnoreCase).Trim();
            }
            else
            {
                bottomContent = "Текст внизу страницы";
            }

            string bottomTag = $"<p class=\"bottom-text\">{bottomContent}</p>";

            int containerOpenIdx = workingText.IndexOf("<div class=\"page-container\"", StringComparison.OrdinalIgnoreCase);
            if (containerOpenIdx >= 0)
            {
                int lastCloseDiv = workingText.LastIndexOf("</div>", StringComparison.OrdinalIgnoreCase);
                if (lastCloseDiv > containerOpenIdx)
                {
                    string insertion = $"\n  {bottomTag}\n";
                    string updated = workingText.Insert(lastCloseDiv, insertion);
                    int newStart = lastCloseDiv + 3 + "<p class=\"bottom-text\">".Length;
                    int newEnd = newStart + bottomContent.Length;
                    return new TextFormatResult(updated, newStart, newEnd);
                }
            }

            string wrapped = string.IsNullOrWhiteSpace(workingText)
                ? $"<div class=\"page-container\">\n  {bottomTag}\n</div>"
                : $"<div class=\"page-container\">\n  {workingText}\n  {bottomTag}\n</div>";

            int selectStart = wrapped.LastIndexOf(bottomContent, StringComparison.Ordinal);
            int selectEnd = selectStart >= 0 ? selectStart + bottomContent.Length : wrapped.Length;

            return new TextFormatResult(wrapped, Math.Max(0, selectStart), selectEnd);
        }
        public static TextFormatResult ClearFormatting(string text, int selStart, int selEnd)
        {
            text ??= string.Empty;
            int start = Math.Clamp(Math.Min(selStart, selEnd), 0, text.Length);
            int end = Math.Clamp(Math.Max(selStart, selEnd), 0, text.Length);

            if (start == end)
                return new TextFormatResult(text, start, end);

            string selected = text.Substring(start, end - start);

            int outerStart = start;
            int outerEnd = end;

            var beforeSpan = text.AsSpan(0, start);
            var afterSpan = text.AsSpan(end);

            var openTagMatch = Regex.Match(beforeSpan.ToString(), @"<([a-zA-Z0-9]+)(?:\s[^>]*)?>$");
            var closeTagMatch = Regex.Match(afterSpan.ToString(), @"^</([a-zA-Z0-9]+)>");

            if (openTagMatch.Success && closeTagMatch.Success &&
                openTagMatch.Groups[1].Value.Equals(closeTagMatch.Groups[1].Value, StringComparison.OrdinalIgnoreCase))
            {
                outerStart -= openTagMatch.Length;
                outerEnd += closeTagMatch.Length;
            }

            string targetSlice = text.Substring(outerStart, outerEnd - outerStart);
            string plainText = Regex.Replace(targetSlice, "<[^>]+>", string.Empty);

            string updated = text.Remove(outerStart, outerEnd - outerStart).Insert(outerStart, plainText);
            return new TextFormatResult(updated, outerStart, outerStart + plainText.Length);
        }

        public static TextFormatResult InsertPageBreak(string text, int cursorPos)
        {
            const string pageBreakTag = "\n<div style=\"break-after: page; page-break-after: always;\"></div>\n";
            return InsertAtCursor(text, cursorPos, pageBreakTag);
        }

        public static TextFormatResult InsertImageTag(string text, int cursorPos, string relativeImagePath, bool fullPage = false)
        {
            string imgHtml = fullPage
                ? $"\n<div class=\"fullpage-image\"><img src=\"{relativeImagePath}\" alt=\"\"/></div>\n"
                : $"\n<div class=\"pdf-image\"><img src=\"{relativeImagePath}\" alt=\"\"/></div>\n";

            return InsertAtCursor(text, cursorPos, imgHtml);
        }
        private static TextFormatResult ToggleWrapSelection(
    string text, int selStart, int selEnd, string openTag, string closeTag)
        {
            text ??= string.Empty;
            int start = Math.Clamp(Math.Min(selStart, selEnd), 0, text.Length);
            int end = Math.Clamp(Math.Max(selStart, selEnd), 0, text.Length);

            if (start == end)
                return new TextFormatResult(text, start, end);

            // 1. Tags are right OUTSIDE the single-line selection -> remove them
            if (start >= openTag.Length &&
                end + closeTag.Length <= text.Length &&
                text.AsSpan(start - openTag.Length, openTag.Length).Equals(openTag, StringComparison.OrdinalIgnoreCase) &&
                text.AsSpan(end, closeTag.Length).Equals(closeTag, StringComparison.OrdinalIgnoreCase))
            {
                string unwrapped = text
                    .Remove(end, closeTag.Length)
                    .Remove(start - openTag.Length, openTag.Length);

                return new TextFormatResult(unwrapped, start - openTag.Length, end - openTag.Length);
            }

            string selected = text.Substring(start, end - start);

            // 2. Single-line selection already includes tags -> remove them
            if (!selected.Contains('\n') &&
                selected.StartsWith(openTag, StringComparison.OrdinalIgnoreCase) &&
                selected.EndsWith(closeTag, StringComparison.OrdinalIgnoreCase) &&
                selected.Length >= openTag.Length + closeTag.Length)
            {
                string innerText = selected.Substring(openTag.Length, selected.Length - openTag.Length - closeTag.Length);
                string updated = text.Remove(start, end - start).Insert(start, innerText);
                return new TextFormatResult(updated, start, start + innerText.Length);
            }

            // 3. Wrap (or unwrap if already wrapped) EACH non-empty line in the selection
            string newline = selected.Contains("\r\n") ? "\r\n" : "\n";
            string[] lines = selected.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None);

            bool allNonEmptyWrapped = lines
                .Where(l => !string.IsNullOrWhiteSpace(l))
                .All(l => l.Trim().StartsWith(openTag, StringComparison.OrdinalIgnoreCase) &&
                          l.Trim().EndsWith(closeTag, StringComparison.OrdinalIgnoreCase));

            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                if (string.IsNullOrWhiteSpace(line)) continue;

                string trimmed = line.Trim();
                int leadCount = line.Length - line.TrimStart().Length;
                int trailCount = line.Length - line.TrimEnd().Length;
                string lead = line.Substring(0, leadCount);
                string trail = trailCount > 0 ? line.Substring(line.Length - trailCount) : string.Empty;

                if (allNonEmptyWrapped)
                {
                    string inner = trimmed.Substring(openTag.Length, trimmed.Length - openTag.Length - closeTag.Length);
                    lines[i] = $"{lead}{inner}{trail}";
                }
                else if (!trimmed.StartsWith(openTag, StringComparison.OrdinalIgnoreCase) ||
                         !trimmed.EndsWith(closeTag, StringComparison.OrdinalIgnoreCase))
                {
                    lines[i] = $"{lead}{openTag}{trimmed}{closeTag}{trail}";
                }
            }

            string replacement = string.Join(newline, lines);
            string finalResult = text.Remove(start, end - start).Insert(start, replacement);

            return new TextFormatResult(finalResult, start, start + replacement.Length);
        }

        public static TextFormatResult ApplyCustomRule(string text, int selStart, int selEnd, CustomHtmlRule rule)
        {
            if (string.IsNullOrWhiteSpace(rule.CloseTag))
            {
                return InsertAtCursor(text, selStart, $"\n{rule.OpenTag}\n");
            }

            return ToggleWrapSelection(text, selStart, selEnd, rule.OpenTag, rule.CloseTag);
        }
        private static TextFormatResult InsertAtCursor(string text, int cursorPos, string insertion)
        {
            text ??= string.Empty;
            int pos = Math.Clamp(cursorPos, 0, text.Length);
            string updated = text.Insert(pos, insertion);
            int newCursor = pos + insertion.Length;

            return new TextFormatResult(updated, newCursor, newCursor);
        }
        public static TextFormatResult InsertFormattedLink(
            string text,
            int selStart,
            int selEnd,
            string targetHref,
            string? elementId,
            string? customLabel,
            string fallbackTitle,
            LinkWrapperStyle wrapperStyle)
        {
            int start = Math.Clamp(Math.Min(selStart, selEnd), 0, text.Length);
            int end = Math.Clamp(Math.Max(selStart, selEnd), 0, text.Length);

            string fullHref = !string.IsNullOrWhiteSpace(elementId)
                ? $"{targetHref}#{elementId}"
                : targetHref;

            string selectedText = start < end ? text.Substring(start, end - start) : string.Empty;
            string rawLabel = !string.IsNullOrWhiteSpace(customLabel)
                ? customLabel
                : (!string.IsNullOrWhiteSpace(selectedText) ? selectedText : fallbackTitle);

            string encodedLabel = WebUtility.HtmlEncode(rawLabel);
            string anchor = $"<a href=\"{fullHref}\">{encodedLabel}</a>";

            string finalTag = wrapperStyle switch
            {
                LinkWrapperStyle.Subscript => $"<sub>{anchor}</sub>",
                LinkWrapperStyle.Superscript => $"<sup>{anchor}</sup>",
                _ => anchor
            };

            string updated = text.Remove(start, end - start).Insert(start, finalTag);
            int newPos = start + finalTag.Length;

            return new TextFormatResult(updated, newPos, newPos);
        }

        public static TextFormatResult InsertAnchorMark(string text, int selStart, int selEnd, string rawId)
        {
            string cleanId = Regex.Replace(rawId.Trim(), @"[^A-Za-z0-9_\-:.]", "_");
            if (string.IsNullOrEmpty(cleanId))
                return new TextFormatResult(text, selStart, selEnd);

            int start = Math.Clamp(Math.Min(selStart, selEnd), 0, text.Length);
            int end = Math.Clamp(Math.Max(selStart, selEnd), 0, text.Length);

            // Find the line bounds around the caret/selection
            int lineStart = start > 0 ? text.LastIndexOf('\n', start - 1) + 1 : 0;
            int lineEnd = text.IndexOf('\n', end);
            if (lineEnd < 0) lineEnd = text.Length;

            string line = text.Substring(lineStart, lineEnd - lineStart);
            string trimmedLine = line.Trim();

            // Case 1: Line starts with an HTML element tag (e.g. <p>...</p>, <h2>...</h2>, <div>...)
            var tagMatch = Regex.Match(line, @"^(\s*<([a-zA-Z][a-zA-Z0-9]*)\b)([^>]*)(>)");
            if (tagMatch.Success)
            {
                string prefix = tagMatch.Groups[1].Value;
                string attrs = tagMatch.Groups[3].Value;
                string closeBracket = tagMatch.Groups[4].Value;

                string newAttrs = Regex.IsMatch(attrs, @"\bid\s*=\s*[""'][^""']*[""']", RegexOptions.IgnoreCase)
                    ? Regex.Replace(attrs, @"\bid\s*=\s*[""'][^""']*[""']", $"id=\"{cleanId}\"", RegexOptions.IgnoreCase)
                    : $"{attrs} id=\"{cleanId}\"";

                string updatedLine = $"{prefix}{newAttrs}{closeBracket}{line.Substring(tagMatch.Length)}";
                string updatedText = text.Remove(lineStart, line.Length).Insert(lineStart, updatedLine);
                int newPos = lineStart + updatedLine.Length;
                return new TextFormatResult(updatedText, newPos, newPos);
            }

            // Case 2: Plain unwrapped text on the line -> wrap line in <p id="...">...</p>
            string indent = line.Substring(0, line.Length - line.TrimStart().Length);
            string content = trimmedLine.Length > 0 ? trimmedLine : (start < end ? text.Substring(start, end - start) : string.Empty);
            string wrappedLine = $"{indent}<p id=\"{cleanId}\">{content}</p>";

            string finalResult = text.Remove(lineStart, line.Length).Insert(lineStart, wrappedLine);
            int afterPos = lineStart + wrappedLine.Length;
            return new TextFormatResult(finalResult, afterPos, afterPos);
        }

        public static string FormatHtml(string rawHtml)
        {
            if (string.IsNullOrWhiteSpace(rawHtml))
                return string.Empty;

            // 1. Убираем лишние пробелы и переносы между тегами
            string normalized = Regex.Replace(rawHtml.Trim(), @">\s+<", "><");

            // 2. Ставим переносы строк вокруг блочных и структурных тегов
            string blockTags = "div|p|h1|h2|h3|h4|h5|h6|ol|ul|li|section|article|header|footer|main|nav|blockquote|table|tr|td|th|hr";
            normalized = Regex.Replace(normalized, $@"(<(?:{blockTags})\b[^>]*>)", "\n$1\n", RegexOptions.IgnoreCase);
            normalized = Regex.Replace(normalized, $@"(</(?:{blockTags})>)", "\n$1\n", RegexOptions.IgnoreCase);
            normalized = Regex.Replace(normalized, @"(<br\s*/?>)", "$1\n", RegexOptions.IgnoreCase);

            string[] lines = normalized.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            var sb = new StringBuilder();
            int indentLevel = 0;

            foreach (string rawLine in lines)
            {
                string line = rawLine.Trim();
                if (string.IsNullOrEmpty(line)) continue;

                bool isClosingTag = Regex.IsMatch(line, $@"^</(?:{blockTags})>", RegexOptions.IgnoreCase);
                bool isOpeningTag = Regex.IsMatch(line, $@"^<(?:{blockTags})\b[^>]*>$", RegexOptions.IgnoreCase) && !line.EndsWith("/>");

                if (isClosingTag)
                {
                    indentLevel = Math.Max(0, indentLevel - 1);
                }

                sb.Append(new string(' ', indentLevel * 2));
                sb.AppendLine(line);

                if (isOpeningTag)
                {
                    indentLevel++;
                }
            }

            return sb.ToString().Trim();
        }
    }
}
