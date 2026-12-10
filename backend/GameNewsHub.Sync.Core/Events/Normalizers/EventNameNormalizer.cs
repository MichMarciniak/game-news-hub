using System.Text.RegularExpressions;

namespace GameNewsHub.Sync.Core.Events.Normalizers;

public static class EventNameNormalizer
{
    private static readonly TimeSpan RegexTimeout = TimeSpan.FromMilliseconds(100);

    public static string Normalize(string name)
    {
        var cleanName = name;
        ReplaceWithSpace(@"\d{1,4}[./-]\d{1,2}([./-]\d{1,4})?");
        ReplaceWithSpace(@"\d{1,2}th|1st|2nd|3rd");
        ReplaceWithSpace(
            @"\b(January|February|March|April|May|June|July|August|September|October|November|December)\b",
            RegexOptions.IgnoreCase);
        ReplaceWithSpace(@"\b(Winter|Spring|Summer|Fall|Autumn|Edition)\b", RegexOptions.IgnoreCase);
        ReplaceWithSpace(@"vol\.?\s*\d+", RegexOptions.IgnoreCase);
        ReplaceWithSpace(@"[-:_,|+./–—]");
        ReplaceWithSpace(@"(?:^|')\d*[0-9]$|#\d*[0-9]\s*$");
        ReplaceWithSpace(@"\b\d+\b");
        ReplaceWithSpace(@"\s{2,}");

        return Regex.Replace(cleanName, @"(^\s+)|(\s+$)", "", RegexOptions.None, RegexTimeout);

        void ReplaceWithSpace(string pattern, RegexOptions options = RegexOptions.None)
        {
            cleanName = Regex.Replace(cleanName, pattern, " ", options, RegexTimeout);
        }
    }
}
