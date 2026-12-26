using Discord;
using Discord.Interactions;
using System;
using System.Threading.Tasks;
using JetBrains.Annotations;
using Microsoft.Extensions.DependencyInjection;
using XeniaBot.Core.Helpers;
using XeniaBot.Core.Services.BotAdditions;
using XeniaBot.MongoData.Repositories;
using XeniaBot.Shared;
using XeniaBot.Shared.Services;

namespace XeniaBot.Core.Modules;

[Group("confessadmin", "Administrative tools for the Confession Module")]
[CommandContextType(InteractionContextType.Guild)]
public class ConfessionAdminModule : InteractionModuleBase
{
    private readonly ErrorReportService _err;
    private readonly ConfessionService _service;
    private readonly ConfessionConfigRepository _repo;

    public ConfessionAdminModule(IServiceProvider services)
    {
        _err = services.GetRequiredService<ErrorReportService>();
        _service = services.GetRequiredService<ConfessionService>();
        _repo = services.GetRequiredService<ConfessionConfigRepository>();
    }

    [UsedImplicitly]
    [RegisterDBLCommand]
    [CommandContextType(InteractionContextType.Guild)]
    [RequireUserPermission(ChannelPermission.ManageChannels)]
    [RequireBotPermission(GuildPermission.ManageMessages)]
    [SlashCommand("purge", "Remove all traces of the Confession Module from this guild")]
    public async Task Purge()
    {
        var item = await _repo.GetGuild(Context.Guild.Id);
        if (item == null)
        {
            await Context.Interaction.RespondAsync("Guild not registered in database");
            return;
        }

        try
        {
            await _repo.Delete(item);
        }
        catch (Exception ex)
        {
            await Context.Interaction.RespondAsync($"Failed to delete from database\n```\n{ex.Message}\n```");
            await _err.Submit(
                new ErrorReportBuilder()
                    .WithException(ex)
                    .WithNotes("Failed to delete record for Guild " + Context.Guild.Id));
            return;
        }
        await Context.Interaction.RespondAsync("Successfully deleted Guild from Database");
    }

    [UsedImplicitly]
    [RegisterDBLCommand]
    [CommandContextType(InteractionContextType.Guild)]
    [RequireUserPermission(GuildPermission.ManageGuild)]
    [SlashCommand("set", "Setup the Confession Module")]
    public async Task Set(
        [Summary(name: "output-channel", description: "Channel where confessions will be sent to")]
        [ChannelTypes(ChannelType.Text)]
        IChannel confessionOutputChannel,
        [ChannelTypes(ChannelType.Text)]
        [Summary(name: "modal-channel", description: "Channel where users will interact with a modal to create a confession.")]
        IChannel confessionModalChannel)
    {
        if (!await DiscordHelper.HasGuildPermission(Context, GuildPermission.ManageChannels, true))
            return;

        if (confessionOutputChannel.Id == confessionModalChannel.Id)
        {
            await Context.Interaction.RespondAsync("Output Channel and Modal Channel cannot be the same", ephemeral: true);
            return;
        }

        var item = await _repo.GetGuild(Context.Guild.Id);
        if (item != null)
        {
            await _repo.Delete(item);
        }
        await _service.InitializeModal(
            Context.Guild.Id,
            confessionOutputChannel.Id,
            confessionModalChannel.Id);
        await Context.Interaction.RespondAsync($"Done! See <#{confessionOutputChannel.Id}> to see where the confessions get sent to, and use the button in <#{confessionModalChannel.Id}> to add a confession.");
    }
}
