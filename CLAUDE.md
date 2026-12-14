# remote-job-bot — Claude reference

Personal portfolio project, **public repo**. Hourly bot that finds remote jobs matching `profile.json` and sends them to Telegram. Two goals: real job alerts for the owner, and a portfolio piece for remote roles (keep code and history clean).

## Stack

- .NET 10 console app, `src/JobBot/`, no NuGet packages so far
- Runs hourly on GitHub Actions (`.github/workflows/check-jobs.yml`); no server
- Telegram Bot API for alerts
- State: seen-list JSON (`state/seen.json`) kept between runs in the Actions cache, not git

## Layout

- `Program.cs`: fetch from all sources → filter by age (7 days) + `Matcher` → dedupe by `Job.Key` → alert new ones
- `Sources/`: one `IJobSource` per board, each mapping to the shared `Job` record
- `Profile.cs`: `Profile` (from `profile.json`, snake_case) and `Matcher` (whole-word term matching that also handles `.net` / `c#`)
- `SeenStore.cs`: seen-list; first run (no file) records current matches and sends one "started" message instead of a flood
- `TelegramNotifier.cs`: HTML-formatted messages, ~1 msg/sec

## Commands

```sh
dotnet build src/JobBot -c Release
dotnet run -c Release --project src/JobBot -- --dry-run   # prints matches; no Telegram, no state
gh workflow run check-jobs.yml                            # trigger a real run
```

Run from the repo root: the app reads `profile.json` from the working directory.

## Roadmap

1. **MVP (done 2026-12-14):** Remote OK + We Work Remotely, filter, dedupe, Telegram, hourly Actions
2. **Next: scoring + more sources.** Add `nice_to_have`, `alert_score` (instant alert ≥ 70) and `digest_score` (daily digest 40–69) to the profile; points for skills, location fit (Bangladesh, UTC+6), salary, recency. Add Himalayas, Remotive (asks for only a few calls a day), and the Hacker News "Who is hiring?" thread via the Algolia API
3. **AI step:** send only filter-passing jobs to Claude Haiku (`claude-haiku-5-5`) for structured JSON: required years, timezone requirement, stack, red flags, one-line summary. Needed for HN posts and for unreliable location fields
4. **Feedback:** 👍/👎 inline buttons tune the weights; `/pause`, `/digest`, `/stats` commands. Needs a real store (SQLite/Turso) instead of the cache JSON
5. **Polish:** unit tests per source (saved sample responses) and for the scorer, CI on PRs, README architecture update, short write-up

## Known facts and gotchas

- **Remote OK terms:** credit "Remote OK" and link back to the job's Remote OK URL. The first array element is a legal notice, not a job. `salary_min/max` = 0 means no salary
- **We Work Remotely:** the `remote-programming-jobs` feed only carries the latest 25 jobs, so the full-stack and back-end feeds are read too. `remote-mobile-jobs.rss` redirects (not used). Titles are `Company: Title`. `region` is unreliable: country-specific jobs are labelled "Anywhere in the World"
- On 2026-12-14 these two boards had ~0 Flutter/.NET jobs, so phase 2 sources are where the value is
- GitHub disables scheduled workflows after 60 days without commits
- Secret names in the workflow: `TELEGRAM_BOT_TOKEN`, `TELEGRAM_CHAT_ID`

## Rules

- **Public repo:** never commit tokens, chat IDs, or personal details. Secrets only via `gh secret set` (interactive, so the value never appears in chat or shell history)
- Respect every source's terms and rate limits; drop a source that forbids this use
- Never send a burst of old jobs: keep the first-run seeding and the age window
- `--dry-run` before every push that touches sources or matching
- Minimal code: no unrequested features, config, or abstractions; reuse .NET built-ins over new packages; comments only for non-obvious "why"
- Commit messages: conventional style (`feat:`, `fix:`)
