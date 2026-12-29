using System.Globalization;
using System.Text.RegularExpressions;

namespace MastodonBots.Services
{
    internal class DateTimeService(TimeProvider timeProvider)
    {
        private readonly string _Text = "It is now week";

        public string GetCurrentWeekStatusForCheck() => $"{_Text} {GetCurrentWeek()}";

        public string GetCurrentWeekStatusForPost() => $"{_Text} {GetCurrentWeek()}\n\n#hachybots";

        // The week number must not be followed by another digit, or week 3 would match "week 36".
        public bool IsCurrentWeekStatus(string content) =>
            Regex.IsMatch(content, $@"{Regex.Escape(GetCurrentWeekStatusForCheck())}(?!\d)");

        private int GetCurrentWeek() => ISOWeek.GetWeekOfYear(timeProvider.GetUtcNow().UtcDateTime);
    }
}
