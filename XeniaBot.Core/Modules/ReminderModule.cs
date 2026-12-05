using Discord;
using Discord.Interactions;
using JetBrains.Annotations;
using System;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using XeniaBot.Core.Helpers;
using XeniaBot.Logic.Services;
using XeniaBot.MongoData.Models;
using XeniaBot.Shared;
using XeniaBot.Shared.Helpers;
using XeniaBot.Shared.Services;

namespace XeniaBot.Core.Modules;

public class ReminderModule : InteractionModuleBase
{
    private readonly ErrorReportService _err;
    private readonly ReminderService _reminderService;
    private readonly XeniaEmbedFactory _embedFactory;

    public ReminderModule(IServiceProvider services)
    {
        _err = services.GetRequiredService<ErrorReportService>();
        _reminderService = services.GetRequiredService<ReminderService>();
        _embedFactory = services.GetRequiredService<XeniaEmbedFactory>();
    }
    
    [SlashCommand("remind", "Create a reminder")]
    [RegisterDBLCommand]
    [UsedImplicitly]
    public async Task CreateReminder(
        [Summary(description: "When you will be reminded. Example 2d 1hrs 5seconds")]
        string when, string? note = null)
    {
        TimeSpan timeSpan;
        try
        {
            timeSpan = TimeHelper.ParseFromString(when);
        }
        catch (Exception e)
        {
            var msg = e.Message.Length > 3000 ? e.Message[..3000] + "..." : e.Message;
            msg = msg.Replace("`", "");
            var embedErr = new EmbedBuilder()
                .WithTitle("Failed to create Reminder")
                .WithDescription($"Failed to parse `when` parameter.\n```\n{msg}\n```")
                .WithColor(Color.Red);
            await ExceptionHelper.RetryOnTimedOut(async () => await RespondAsync(embed: embedErr.Build()));
            await _err.Submit(
                new ErrorReportBuilder()
                    .WithException(e)
                    .WithContext(Context));
            return;
        }
        var timestamp = DateTimeOffset.UtcNow.Add(timeSpan).ToUnixTimeSeconds();
        try
        {
            var currentTimestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            var diff = timestamp - currentTimestamp;
            if (diff < 1)
            {
                var embedErr = new EmbedBuilder()
                    .WithTitle("Failed to create Reminder")
                    .WithDescription("You can't set a reminder for the past!")
                    .WithColor(Color.Red);
                await ExceptionHelper.RetryOnTimedOut(async () => await RespondAsync(embed: embedErr.Build()));
                return;
            }
            else if (diff < 3)
            {
                var embedErr = new EmbedBuilder()
                    .WithTitle($"Failed to create Reminder")
                    .WithDescription($"Reminder timestamp is too soon! Must be more than 3s into the future.")
                    .WithColor(Color.Red);
                await ExceptionHelper.RetryOnTimedOut(async () => await RespondAsync(embed: embedErr.Build()));
                return;
            }

            await _reminderService.CreateReminderTask(
                timestamp,
                Context.User.Id,
                Context.Channel.Id,
                Context.Guild?.Id ?? 0,
                note,
                RemindSource.Bot);
        }
        catch (Exception e)
        {
            var msg = e.Message.Length > 3000 ? e.Message[..3000] + "..." : e.Message;
            msg = msg.Replace("`", "");
            var embedErr = new EmbedBuilder()
                .WithTitle("Failed to create Reminder")
                .WithDescription($"Failed to create reminder.\n`{msg}`")
                .WithColor(Color.Red);
            await ExceptionHelper.RetryOnTimedOut(async () => await RespondAsync(embed: embedErr.Build()));
            await _err.Submit(
                new ErrorReportBuilder()
                    .WithException(e)
                    .WithContext(Context));
            return;
        }

        var embed = _embedFactory.CreateEmbed()
            .WithTitle("Reminder Created")
            .WithDescription($"Reminder will be sent <t:{timestamp}:R>")
            .AddField("Notes", $"```\n{note}\n```")
            .WithColor(Color.Green);
        await ExceptionHelper.RetryOnTimedOut(async () => await RespondAsync(embed: embed.Build()));
    }
}