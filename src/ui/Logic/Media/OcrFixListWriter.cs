using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;
using Nikse.SubtitleEdit.Logic.Config;

namespace Nikse.SubtitleEdit.Logic.Media;

/// <summary>
/// Adds one Find/Replace pair to the user's Serbian OCR fix list, the same additive edit the manual
/// workflow uses: whole words, both cases, a dated backup (never overwritten) and the mirrors kept
/// in step. Written only when the user presses Add/OK in the Word list dialog.
/// </summary>
public static class OcrFixListWriter
{
    private const string FileName = "srp_OCRFixReplaceList_User.xml";

    // The copies this machine keeps in step with the live file.
    private static readonly string[] Mirrors =
    {
        @"D:\srp_OCRFixReplaceList_User.xml",
        @"C:\Users\zokki\Documents\GitHub\subtitleedit-playgaps\Dictionaries\srp_OCRFixReplaceList_User.xml",
    };

    public static string Add(string find, string replace)
    {
        var findText = (find ?? string.Empty).Trim();
        var replaceText = (replace ?? string.Empty).Trim();
        if (findText.Length == 0 || replaceText.Length == 0)
        {
            return "Fill in both fields.";
        }

        if (string.Equals(findText, replaceText, StringComparison.Ordinal))
        {
            return "Find and Replace are the same.";
        }

        var live = Path.Combine(Se.DictionariesFolder, FileName);
        if (!File.Exists(live))
        {
            return "List not found: " + live;
        }

        var text = new UTF8Encoding(false).GetString(File.ReadAllBytes(live));
        var nl = text.Contains("\r\n") ? "\r\n" : "\n";
        var added = 0;

        // A phrase ("primetit ćete") is not a word: whole-word rules never match it, so it belongs to
        // PartialLines. Retyping the same pair in the app's own word list worked because that keeps
        // it in the partial section.
        var isPhrase = findText.Any(char.IsWhiteSpace);
        var closingTag = isPhrase ? "</PartialLines>" : "</WholeWords>";
        var element = isPhrase ? "LinePart" : "Word";

        foreach (var (wordFind, wordReplace) in Pairs(findText, replaceText))
        {
            if (text.Contains($"from=\"{wordFind}\"", StringComparison.Ordinal))
            {
                continue;
            }

            var at = text.IndexOf(closingTag, StringComparison.Ordinal);
            if (at < 0)
            {
                return $"The list has no {closingTag} section.";
            }

            text = text.Insert(at, $"    <{element} to=\"{wordReplace}\" from=\"{wordFind}\" />{nl}");
            added++;
        }

        if (added == 0)
        {
            return "Already in the list.";
        }

        var backup = live + ".bak-" + DateTime.Now.ToString("yyyyMMdd");
        if (!File.Exists(backup))
        {
            File.Copy(live, backup);
        }

        File.WriteAllText(live, text, new UTF8Encoding(false));

        // Verify with the parser Subtitle Edit itself uses; a file it cannot load would be wiped on
        // the next save, so a broken write is rolled back from the backup.
        try
        {
            var doc = new XmlDocument();
            doc.Load(live);
        }
        catch (Exception ex)
        {
            File.Copy(backup, live, true);
            return "Write failed, backup restored: " + ex.Message;
        }

        foreach (var mirror in Mirrors)
        {
            try
            {
                if (File.Exists(mirror))
                {
                    File.Copy(live, mirror, true);
                }
            }
            catch
            {
                // A locked mirror must not undo the live write.
            }
        }

        return added == 1 ? "Added." : $"Added {added} (both cases).";
    }

    // The word as typed plus its Capitalized twin - the list is case sensitive, and a transcript
    // starts sentences with the capital.
    private static IEnumerable<(string Find, string Replace)> Pairs(string find, string replace)
    {
        yield return (find, replace);

        var capitalFind = char.ToUpperInvariant(find[0]) + find.Substring(1);
        var capitalReplace = char.ToUpperInvariant(replace[0]) + replace.Substring(1);
        if (capitalFind != find)
        {
            yield return (capitalFind, capitalReplace);
        }
    }
}
