# Remote Job Bot

A small .NET 10 bot that checks remote job boards every hour and sends a Telegram alert when a job matches my profile: Flutter or .NET, open to candidates in Asia, no US-only or on-site roles.

It runs entirely on GitHub Actions, so there is no server to manage.

> **Status:** phase 1 of 5 is live: two sources, rule-based filtering, Telegram alerts. See [Roadmap](#roadmap).

## What an alert looks like

```
Senior Flutter Developer
Acme · Worldwide · $40k–$60k
View on Remote OK
```

## How it works

```mermaid
flowchart LR
    A[GitHub Actions<br/>hourly cron] --> B[Fetch sources]
    B --> B1[Remote OK<br/>JSON API]
    B --> B2[We Work Remotely<br/>RSS feeds]
    B1 & B2 --> C[Common Job record]
    C --> D[Filter<br/>age · skills · location · salary]
    D --> E[Dedupe across boards]
    E --> F{Already alerted?}
    F -- no --> G[Telegram alert]
    F -- yes --> H[Skip]
    S[(Seen-list<br/>Actions cache)] <--> F
```

1. **Fetch:** each board has its own adapter (`IJobSource`) that maps its format (a JSON API, RSS) to one shared `Job` record.
2. **Filter:** `profile.json` lists required skills, excluded phrases (for example "US only"), acceptable locations and a salary floor. Matching uses whole words and also handles terms like `.net` and `c#`, where a regex `\b` doesn't work.
3. **Dedupe:** the same job is often posted on several boards with different URLs and IDs, so jobs are identified by normalized company + title.
4. **Alert once:** a seen-list is kept between runs in the GitHub Actions cache. On the first run, or if the cache is lost, the bot records the current matches without alerting, so you never get a flood of old jobs.

## Design decisions

| Decision | Why |
|---|---|
| GitHub Actions cron instead of a server | Job posts stay up for days, so hourly checks are enough. It's free for public repos and there's nothing to keep running. |
| Actions cache for state instead of a database | The seen-list is small and safe to lose (the first-run seeding covers that). A real database comes in phase 4, when user feedback needs to persist. |
| No NuGet packages | `HttpClient`, `System.Text.Json` and `System.Xml.Linq` cover JSON APIs and RSS. JSON config instead of YAML avoids the one package it would have needed. |
| A send failure doesn't lose progress | The seen-list is saved in a `finally` block, so jobs already sent before a failure aren't sent again. A job is only marked seen after its alert succeeds. |
| Respecting sources | Each alert credits and links back to the board, as Remote OK's API terms ask. Sources are polled at most hourly. |

## Run it yourself

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```sh
git clone https://github.com/JunaedAbed/remote-job-bot
cd remote-job-bot
dotnet run --project src/JobBot -- --dry-run   # prints matches, sends nothing
```

Edit `profile.json` to match your own skills.

To get alerts:
1. Create a Telegram bot with [@BotFather](https://t.me/BotFather), then send it a message and get your chat ID from `https://api.telegram.org/bot<token>/getUpdates`.
2. Fork this repo and add two Actions secrets: `TELEGRAM_BOT_TOKEN` and `TELEGRAM_CHAT_ID`.
3. Run the **Check jobs** workflow once from the Actions tab. You'll get a "Job bot started" message, then alerts every hour as new jobs appear.

## Roadmap

- [x] **Phase 1:** Remote OK + We Work Remotely, filtering, cross-board dedupe, Telegram alerts, hourly Actions
- [ ] **Phase 2:** scoring instead of pass/fail, daily digest for "maybe" matches, more sources (Himalayas, Remotive, Hacker News "Who is hiring?")
- [ ] **Phase 3:** an LLM step on filtered jobs only, to extract required experience, timezone rules and red flags as structured JSON
- [ ] **Phase 4:** 👍/👎 buttons on alerts that tune the scoring, plus bot commands
- [ ] **Phase 5:** tests for each source and the scorer, CI on pull requests

## Tech

.NET 10 · C# · GitHub Actions · Telegram Bot API

Job data comes from [Remote OK](https://remoteok.com) and [We Work Remotely](https://weworkremotely.com).
