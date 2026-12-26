using Discord;
using Discord.Interactions;
using NLog;
using System;
using System.Threading.Tasks;
using JetBrains.Annotations;
using Microsoft.Extensions.DependencyInjection;
using XeniaBot.Core.Helpers;
using XeniaBot.MongoData.Models;
using XeniaBot.MongoData.Repositories;
using XeniaBot.Shared;
using XeniaBot.Shared.Helpers;
using XeniaBot.Shared.Services;

namespace XeniaBot.Core.Modules;

[Group("counter", "Configuration for the Counter module")]
[CommandContextType(InteractionContextType.Guild)]
public class CounterModule : InteractionModuleBase
{
    private readonly ErrorReportService _err;
    private readonly CounterConfigRepository _configRepo;
    public CounterModule(IServiceProvider services)
    {
        _err = services.GetRequiredService<ErrorReportService>();
        _configRepo = services.GetRequiredService<CounterConfigRepository>();
    }
    
    private static readonly Logger Log = LogManager.GetLogger("Xenia.Interaction." + nameof(CounterModule));
    
    [UsedImplicitly]
    [RegisterDBLCommand]
    [RequireUserPermission(ChannelPermission.ManageChannels)]
    [SlashCommand("setchannel", "Set the channel for counting")]
    public async Task SetChannel(
        [ChannelTypes(ChannelType.Text)] IChannel targetChannel)
    {
        try
        {
            var data = await _configRepo.Get(Context.Guild);
            if (data == null)
            {
                data = new CounterGuildModel(targetChannel, Context.Guild);
                await _configRepo.Set(data);
            }
            else if (targetChannel.Id == data.ChannelId)
            {
                await RespondAsync($"<#{data.ChannelId}> is already this server's counting channel.");
                return;
            }

            data.ChannelId = targetChannel.Id;
            await _configRepo.Set(data);

            var guild = await ExceptionHelper.RetryOnTimedOut(async () => await Context.Client.GetGuildAsync(Context.Guild.Id));
            var targetTextChannel = await ExceptionHelper.RetryOnTimedOut(async () => await guild.GetTextChannelAsync(targetChannel.Id));
            await targetTextChannel.SendMessageAsync("Counting has been enabled, start with `1`");

            await RespondAsync($"Counting channel changed to <#{data.ChannelId}>");
        }
        catch (Exception ex)
        {
            await _err.Submit(
                new ErrorReportBuilder()
                    .WithNotes($"Failed to update counter channel to {targetChannel.Id} in Guild {Context.Guild.Id}")
                    .WithException(ex));
        }
    }

    [UsedImplicitly]
    [RegisterDBLCommand]
    [RequireUserPermission(ChannelPermission.ManageChannels)]
    [SlashCommand("deletechannel", "Remove channel from storage")]
    public async Task DeleteChannel(
        [ChannelTypes(ChannelType.Text)] IChannel targetChannel)
    {
        await DeferAsync();

        try
        {
            var data = await _configRepo.Get(targetChannel);
            if (data == null)
            {
                await FollowupAsync("Channel not found in database.");
                return;
            }
            await _configRepo.Delete(targetChannel);
        }
        catch (Exception ex)
        {
            Log.Error(ex, $"Failed to remove channel from storage: {targetChannel}");
            await _err.Submit(
                new ErrorReportBuilder()
                    .WithException(ex)
                    .WithContext(Context));
            await FollowupAsync($"Failed to delete record.");
            return;
        }
        await FollowupAsync("Removed channel from database.");
    }
    
    [UsedImplicitly]
    [RegisterDBLCommand]
    [RequireUserPermission(ChannelPermission.ManageChannels)]
    [SlashCommand("delete", "Delete all Counting Channels in this server")]
    public async Task Delete()
    {
        await DeferAsync();
        try
        {
            var data = await _configRepo.Get(Context.Guild);
            if (data == null)
            {
                await FollowupAsync("Server not found in database");
                return;
            }
            await _configRepo.Delete(Context.Guild);
        }
        catch (Exception ex)
        {
            Log.Error(ex, $"Failed to delete all counter configs for Guild {Context.Guild}");
            await _err.Submit(
                new ErrorReportBuilder()
                    .WithException(ex)
                    .WithContext(Context));
            await FollowupAsync($"Failed to delete record.\n```\n{ex.Message}\n```");
            return;
        }
        await FollowupAsync($"Removed server from database.");
    }

    [UsedImplicitly]
    [RegisterDBLCommand]
    [SlashCommand("info", "Information about the counter module for this guild")]
    public async Task Info()
    {
        var data = await _configRepo.Get(Context.Guild);
        if (data == null)
        {
            await Context.Interaction.RespondAsync($"The Counter Module has not been setup. Use `/counter setchannel` to do that");
            return;
        }

        await Context.Interaction.RespondAsync($"<#{data.ChannelId}> is currently at `{data.Count}`");
    }
}
