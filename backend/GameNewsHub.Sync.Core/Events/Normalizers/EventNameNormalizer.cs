using System.Text.RegularExpressions;

namespace GameNewsHub.Sync.Core.Events.Normalizers;

public static class EventNameNormalizer
{
    private static readonly TimeSpan RegexTimeout = TimeSpan.FromMilliseconds(100);

    public static string Normalize(string name)
    {
        var cleanName = name;
        cleanName = Regex.Replace(cleanName,
            @"\d{1,4}[./-]\d{1,2}([./-]\d{1,4})?",
            " ", RegexOptions.None, RegexTimeout);
        cleanName = Regex.Replace(cleanName,
            @"\d{1,2}th|1st|2nd|3rd",
            " ", RegexOptions.None, RegexTimeout);
        cleanName = Regex.Replace(cleanName,
            @"\b(January|February|March|April|May|June|July|August|September|October|November|December)\b",
            " ", RegexOptions.IgnoreCase, RegexTimeout);
        cleanName = Regex.Replace(cleanName,
            @"\b(Winter|Spring|Summer|Fall|Autumn|Edition)\b",
            " ", RegexOptions.IgnoreCase, RegexTimeout);
        cleanName = Regex.Replace(cleanName,
            @"vol\.?\s*\d+",
            " ", RegexOptions.IgnoreCase, RegexTimeout);
        cleanName = Regex.Replace(cleanName,
            @"[-:_,|+./–—]",
            " ", RegexOptions.None, RegexTimeout);
        cleanName = Regex.Replace(cleanName,
            @"(^|'|#)\d*[0-9]($)",
            " ", RegexOptions.None, RegexTimeout);
        cleanName = Regex.Replace(cleanName,
            @"\b\d+\b",
            " ", RegexOptions.None, RegexTimeout);
        cleanName = Regex.Replace(cleanName,
            @"\s{2,}",
            " ", RegexOptions.None, RegexTimeout);
        cleanName = Regex.Replace(cleanName,
            @"(^\s+)|(\s+$)",
            "", RegexOptions.None, RegexTimeout);

        return cleanName;
    }
}