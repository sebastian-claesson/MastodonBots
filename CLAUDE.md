# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## What this is

A .NET 9 Azure Function (v4, isolated worker) that posts the current ISO week number to a Mastodon account every Monday. The account is https://hachyderm.io/@vecka.

## Commands

```
dotnet build                                      # from the repo root
cd MastodonBots && func start --port 7092         # run locally; needs Azure Functions Core Tools
```

There is no test project and no lint configuration.

**Running the function can post publicly.** The timer trigger has `RunOnStartup = true`, so every host start runs the bot immediately. With a real `ApiKey` it posts to that account if the current week isn't there yet.

## Configuration

Settings bind from the `ApplicationSettings` section (`Config/ApplicationSettings.cs`): `BaseAddress`, `GetStatusesPath`, `AddStatusPath`, `ApiKey`. Locally they go in `MastodonBots/local.settings.json`, which is gitignored and must be created, under `Values` with `ApplicationSettings:` prefixed keys (`ApplicationSettings__` for environment variables). The timer trigger also needs `AzureWebJobsStorage`.

The status paths are resolved relative to `BaseAddress`. The Mastodon account id and any page size are therefore part of the configured `GetStatusesPath`, not the code.

## How posting works

- `VeckaFunction` runs daily at 00:00 (`0 0 0 * * *`), not only on Mondays. The weekly cadence comes from the duplicate check: it fetches the account's recent statuses and posts only if none contains this week's text. No state is stored.
- `DateTimeService` therefore builds two strings: one for the check, and one for the post, which adds the hashtag. Mastodon returns `content` as HTML, so the check string must stay plain text that survives that rendering. Changing the wording makes the bot post again for the current week.
- The check must match the whole week number (`DateTimeService.IsCurrentWeekStatus`). A plain substring match made "week 3" match "week 36", which skipped weeks 3, 4 and 5 in 2024, 2025 and 2026.
- `GetStatuses` is unauthenticated; only `AddStatus` sends the bearer token.

## Deployment

Every push to `master` builds and deploys straight to the Production slot of the `MyMastodonBots` function app (`.github/workflows/master_mymastodonbots.yml`). There is no staging slot or test step. Because of `RunOnStartup`, a deployment also runs the bot.

The app is on a Linux Consumption plan, so `Azure/functions-action` uploads the package to the `github-actions-deploy` container in the `mastodonbots` storage account and points `WEBSITE_RUN_FROM_PACKAGE` at it. If the app has an `AzureWebJobsStorage` connection string, that URL is a SAS link that expires after one year, and the host then fails with 503 until the next deployment. With `AzureWebJobsStorage__accountName` instead, the app reads the package through its managed identity and nothing expires.
