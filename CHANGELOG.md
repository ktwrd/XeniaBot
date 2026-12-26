## v1.20 (9th Dec, 2026)

- Add links to `/info` command
- Add support for storing if a channel is NSFW or if it's a Spoiler channel in `GuildChannelCacheModel`
- Fix counting module not working as intended
- Fix no log channels being returned in Web Panel when `IgnoreDisabledGuilds` is enabled in `ServerLogRepository`
- Fix redirect for Role Preserve Audit in Web Panel
- Fix some foreign key constraints
- Created `global.json` file
- Start initial work to migrate away from `CoreContext`, and towards proper dependency injection (migration work is being done in branch `feature/migrate-to-hosting-extensions` and pull request [#109](https://github.com/ktwrd/XeniaBot/pull/109))

### Updated Dependencies

| Package | Previous Version | Current |
| ------------- | ---------------- | -------|
| `AspNet.Security.OAuth.Discord` | `10.0.0` | `10.1.0` |
| `coverlet.collector` | `6.0.4` | `10.1.1` |
| `Discord.NET` | `3.19.1` | `3.20.2`|
| `JetBrains.Annotations` | `2025.2.4` | `2026.2.0` |
| `kate.shared` | `1.7.0` | `1.7.2` |
| `Magick.NET-Q16-HDRI-x64` | `14.13.1` | `15.1.2` |
| `Markdig` | `1.2.0` | `1.6.0` |
| `Microsoft.AspNetCore.App.Internal.Assets` |  | `10.0.16` |
| `Microsoft.AspNetCore.Components` | `10.0.8` | `10.0.16` |
| `Microsoft.AspNetCore.Diagnostics.EntityFrameworkCore` | `10.0.8` | `10.0.16` |
| `Microsoft.AspNetCore.Mvc.Razor.RuntimeCompilation` | `10.0.8` | `10.0.16` |
| `Microsoft.EntityFrameworkCore.Design` | `10.0.8` | `10.0.16` |
| `Microsoft.EntityFrameworkCore.Tools` | `10.0.8` | `10.0.16` |
| `Microsoft.Extensions.DependencyInjection` | `10.0.8` | `10.0.16` |
| `Microsoft.IdentityModel.Logging` | `8.18.0` | `8.25.0` |
| `Microsoft.NET.Test.Sdk` | `17.14.0` | `18.13.0` |
| `NLog` | `6.1.3` | `6.2.2` |
| `NLog.Web.AspNetCore` | `6.1.3` | `6.3.0` |
| `NUnit` | `4.3.2` | `6.2.2`|
| `NUnit.Analyzers` | `4.7.0` | `4.15.0`|
| `NUnit3TestAdapter` | `5.0.0` | `6.4.0`|
| `Npgsql.EntityFrameworkCore.PostgreSQL` | `10.0.1` | `10.0.4`|
| `Sentry` | `6.5.0` | `6.13.0` |
| `Sentry.AspNetCore` | `6.5.0` | `6.13.0` |
| `Sentry.NLog` | `6.5.0` | `6.13.0` |
| `Snappier` | `1.3.1` | `1.3.3` |
| `System.Resources.Extensions` | `10.0.3` | `10.0.16` |

## v1.15 (2nd Nov, 2025)

>[!IMPORTANT]
> I am aware of some issues in Xenia, like Ban Sync records not being visible (ones that were created before 2025).
> This should be fixed in the next update, since it's more of a database issue.
>
> In the "reborn" branch, this is mostly mitigated by using an actual database like PostgreSQL instead of MongoDB.
> To help with this transition to a new DB engine, I will slowly move features across to the PostgreSQL instead of MongoDB.
>
> This may take a while to do since I have a full-time job and I spend a lot of my spare time working on [Open Fortress](https://openfortress.fun). When it comes to what projects are more important, Xenia has taken a bit of a backseat since it's fairly stable, and only requires some occasional maintenance.

- Replaced custom logging system with [NLog](https://nlog-project.org/) 6.x
- Use Gzip Compression with Web Panel (for images, styles, JavaScript, and fonts)
- Removed e621/e926 commands
- The package `fonts-recommended` is now installed in bot/web panel dockerfile.
  - This should fix non-ASCII characters like Emoji's and Kanji looking like boxes with hexadecimal characters in them.
