using MastodonBots.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace MastodonBots.Tests
{
    public class VeckaFunctionTests
    {
        // Mastodon returns the status content as HTML.
        private static string Html(int week) =>
            $"<p>It is now week {week}</p><p><a href=\"https://hachyderm.io/tags/hachybots\">#<span>hachybots</span></a></p>";

        [Theory]
        [InlineData("2026-12-28", 53)]
        [InlineData("2027-01-03", 53)] // Sunday still belongs to the old ISO year
        [InlineData("2027-01-04", 1)]
        [InlineData("2027-01-18", 3)]
        public async Task Posts_the_iso_week_when_it_is_missing(string date, int week)
        {
            var mastodon = await Run(date);

            Assert.Equal([$"It is now week {week}\n\n#hachybots"], mastodon.Posted);
        }

        [Fact]
        public async Task Does_not_post_the_same_week_twice()
        {
            var mastodon = await Run("2027-01-18", Html(3), Html(2));

            Assert.Empty(mastodon.Posted);
        }

        [Theory]
        [InlineData("2027-01-18", 3, 36)]
        [InlineData("2027-01-25", 4, 40)]
        [InlineData("2027-02-01", 5, 53)]
        public async Task Is_not_fooled_by_an_older_week_starting_with_the_same_digit(string date, int week, int olderWeek)
        {
            var mastodon = await Run(date, Html(olderWeek));

            Assert.Equal([$"It is now week {week}\n\n#hachybots"], mastodon.Posted);
        }

        private static async Task<FakeMastodonService> Run(string date, params string[] existing)
        {
            var mastodon = new FakeMastodonService(existing);
            var time = new FixedTimeProvider(DateTimeOffset.Parse($"{date}T00:00:00Z"));
            await new VeckaFunction(NullLogger<VeckaFunction>.Instance, mastodon, time).Run(null);
            return mastodon;
        }

        private class FixedTimeProvider(DateTimeOffset now) : TimeProvider
        {
            public override DateTimeOffset GetUtcNow() => now;
        }

        private class FakeMastodonService(string[] existing) : IMastodonService
        {
            public List<string> Posted { get; } = [];

            public Task<List<string>> GetStatuses() => Task.FromResult(existing.ToList());

            public Task AddStatus(string message)
            {
                Posted.Add(message);
                return Task.CompletedTask;
            }
        }
    }
}
