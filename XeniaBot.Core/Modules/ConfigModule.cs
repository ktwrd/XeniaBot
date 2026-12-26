using Discord;
using Discord.Interactions;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using JetBrains.Annotations;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using XeniaBot.Core.Helpers;
using XeniaBot.Core.Services.BotAdditions;
using XeniaBot.MongoData.Models;
using XeniaBot.MongoData.Repositories;
using XeniaBot.MongoData.Services;
using XeniaBot.Shared;
using XeniaBot.Shared.Services;

namespace XeniaBot.Core.Modules;

[Group("config", "Configure Xenia")]
public class ConfigModule : InteractionModuleBase
{
    private readonly ErrorReportService _err;
    private readonly TicketService _ticketService;
    private readonly WarnStrikeService _warnStrikeService;
    private readonly GuildConfigWarnStrikeRepository _warnStrikeGuildRepository;
    private readonly XeniaEmbedFactory _embedFactory;
    private readonly ILogger<ConfigModule> _logger;
    public ConfigModule(IServiceProvider services, ILogger<ConfigModule> logger)
    {
        _logger = logger;
        _err = services.GetRequiredService<ErrorReportService>();
        _ticketService = services.GetRequiredService<TicketService>();
        _warnStrikeService = services.GetRequiredService<WarnStrikeService>();
        _warnStrikeGuildRepository = services.GetRequiredService<GuildConfigWarnStrikeRepository>();
        _embedFactory = services.GetRequiredService<XeniaEmbedFactory>();
    }
    
    [UsedImplicitly]
    [RegisterDBLCommand]
    [CommandContextType(InteractionContextType.Guild)]
    [RequireUserPermission(GuildPermission.ManageGuild)]
    [SlashCommand("ticket", "Configure the Ticket Module. To view the current config, run with no options.")]
    public async Task TicketConfig(
        [Summary(description: "Parent Category for all channels that will be created when a ticket is made.")]
        [ChannelTypes(ChannelType.Category)] ICategoryChannel? ticketCategory = null,
        [Summary(description: "Role for who will be able to manage tickets.")]
        IRole? managerRole = null,
        [Summary(description: "Channel where ticket states will be logged and archived.")]
        [ChannelTypes(ChannelType.Text)]
        ITextChannel? logChannel = null)
    {
        await DeferAsync();
        try
        {
            var model = await _ticketService.GetGuildConfig(Context.Guild.Id);
            model ??= new ConfigGuildTicketModel()
            {
                GuildId = Context.Guild.Id
            };

            model.CategoryId = ticketCategory?.Id ?? model.CategoryId;
            model.RoleId = managerRole?.Id ?? model.RoleId;
            model.LogChannelId = logChannel?.Id ?? model.LogChannelId;

            var content = new List<string>();
            if (ticketCategory != null)
                content.Add($"Ticket Category to <#{ticketCategory.Id}>");
            if (managerRole != null)
                content.Add($"Manager Role to <@&{managerRole.Id}>");
            if (logChannel != null)
                content.Add($"Logging Channel to <#{logChannel.Id}>");

            var embed = new EmbedBuilder()
            {
                Title = "Ticket Config",
                Color = new Color(255, 255, 255)
            };

            embed.AddField("Current Config",
                string.Join("\n",
                    $"Channel Category: <#{model.CategoryId}> (`{model.CategoryId}`)",
                    $"Manager Role: <@&{model.RoleId}> (`{model.RoleId}`)",
                    $"Log: <#{model.LogChannelId}> (`{model.LogChannelId}`)"));
            if (content.Count > 0)
            {
                embed.Description = "Updated " + string.Join(" and ", content);
            }
            await _ticketService.SetGuildConfig(model);
            await FollowupAsync(embed: embed.Build(), ephemeral: true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update ticketing configuration for Guild {GuildId}", Context.Guild.Id);
            await FollowupAsync(
                embed: new EmbedBuilder()
                    .WithTitle("Ticket Config")
                    .WithDescription("Failed to update ticketing configuration!\n\nThis error has been reported to the developers. If this continues happening, please raise an issue on the Xenia Bot Github repository. (linked in the `/info` command)")
                    .WithColor(Color.Red)
                    .Build(),
                ephemeral: true);
            await _err.Submit(
                new ErrorReportBuilder()
                    .WithException(ex)
                    .WithNotes($"Failed to update ticketing configuration with:\nManagerRoleId: {managerRole?.Id}\nLogChannelId: {logChannel?.Id}\nGuildId: {Context.Guild.Id}"));
        }
    }

    #region Warn Strike
    [UsedImplicitly]
    [RegisterDBLCommand]
    [CommandContextType(InteractionContextType.Guild)]
    [RequireUserPermission(GuildPermission.ManageGuild)]
    [SlashCommand("strike-enable", "Enable Warn Strikes")]
    public async Task WarnStrikeConfigEnable()
    {
        await DeferAsync();
        var embed = _embedFactory.CreateEmbed().WithTitle("Warn Strikes - Config");
        try
        {
            var data = await _warnStrikeService.GetStrikeConfig(Context.Guild.Id);
            data.EnableStrikeSystem = true;
            await _warnStrikeGuildRepository.InsertOrUpdate(data);
            embed.WithDescription("Enabled Warn Strikes.").WithColor(Color.Blue);
            await FollowupAsync(embed: embed.Build());
        }
        catch (Exception ex)
        {
            embed.WithDescription(string.Join("\n",
                "Failed to enable the Warn Strike System",
                "```",
                ex.Message,
                "```"
            ));
            embed.WithColor(Color.Red);
            await FollowupAsync(
                embed: embed.Build());
            await _err.Submit(
                new ErrorReportBuilder()
                    .WithNotes($"Failed to enable Warn Strike System in Guild {Context.Guild.Id}")
                    .WithException(ex)
                    .WithContext(Context));
            return;
        }
    }

    [UsedImplicitly]
    [RegisterDBLCommand]
    [CommandContextType(InteractionContextType.Guild)]
    [RequireUserPermission(GuildPermission.ManageGuild)]
    [SlashCommand("strike-disable", "Enable Warn Strikes")]
    public async Task WarnStrikeConfigDisable()
    {
        await DeferAsync();
        var embed = _embedFactory.CreateEmbed().WithTitle("Warn Strikes - Config");
        try
        {
            var data = await _warnStrikeService.GetStrikeConfig(Context.Guild.Id);
            data.EnableStrikeSystem = false;
            await _warnStrikeGuildRepository.InsertOrUpdate(data);
            embed.WithDescription("Disabled Warn Strikes.").WithColor(Color.Blue);
            await FollowupAsync(embed: embed.Build());
        }
        catch (Exception ex)
        {
            embed.WithDescription(string.Join("\n",
                "Failed to disable the Warn Strike System",
                "```",
                ex.Message,
                "```"
            ));
            embed.WithColor(Color.Red);
            await FollowupAsync(
                embed: embed.Build());
            await _err.Submit(
                new ErrorReportBuilder()
                    .WithNotes($"Failed to disable Warn Strike System in Guild {Context.Guild.Id}")
                    .WithException(ex)
                    .WithContext(Context));
            return;
        }
    }

    [UsedImplicitly]
    [RegisterDBLCommand]
    [CommandContextType(InteractionContextType.Guild)]
    [RequireUserPermission(GuildPermission.ManageGuild)]
    [SlashCommand("strike-window", "Set maximum age for a Warn to be Active")]
    public async Task WarnStrikeConfigSetWindow(
        [Summary(description: "Maximum age for a Warn to count as an Active Strike")]
        double days)
    {
        await DeferAsync();
        var embed = _embedFactory.CreateEmbed().WithTitle("Warn Strikes - Config");
        try
        {
            if (days < 1)
            {
                embed.WithDescription($"Days must be a positive number!")
                    .WithColor(Color.Red);
                await FollowupAsync(embed: embed.Build());
                return;
            }
            var data = await _warnStrikeService.GetStrikeConfig(Context.Guild.Id);
            data.StrikeWindow = TimeSpan.FromDays(days).TotalSeconds;
            await _warnStrikeGuildRepository.InsertOrUpdate(data);
            var years = Math.Floor(days / 365f);
            var daysFormatted = days % 365;
            var description = "Set Strike Window to ";
            if (years > 0)
                description += $"{years} year";
            description += years > 1 ? "s " : "";

            if (daysFormatted > 0)
                description += $"{daysFormatted} day";
            if (daysFormatted > 1)
                description += "s";

            if (!data.EnableStrikeSystem)
            {
                description += "\n**NOTE:** Strike System is currently disabled";
            }
            
            embed.WithDescription(description).WithColor(Color.Blue);
            await FollowupAsync(embed: embed.Build());
        }
        catch (Exception ex)
        {
            embed.WithDescription(string.Join("\n",
                "Failed to set the Strike Window",
                "```",
                ex.Message,
                "```"
            )).WithColor(Color.Red);
            await FollowupAsync(embed: embed.Build());
            await _err.Submit(
                new ErrorReportBuilder()
                    .WithNotes($"Failed to set Warn Strike Window for Guild {Context.Guild.Id}")
                    .WithException(ex)
                    .WithContext(Context));
        }
    }

    [UsedImplicitly]
    [RegisterDBLCommand]
    [CommandContextType(InteractionContextType.Guild)]
    [RequireUserPermission(GuildPermission.ManageGuild)]
    [SlashCommand("strike-limit", "Set the amount Warns before action should be taken.")]
    public async Task WarnStrikeConfigSetLimit(
        [Summary(description: "Maximum amount of warns before action should be taken")]
        int limit)
    {
        await DeferAsync();
        var embed = _embedFactory.CreateEmbed().WithTitle("Warn Strikes - Config");
        try
        {
            if (limit < 1)
            {
                embed.WithDescription($"Limit must be a positive number!")
                    .WithColor(Color.Red);
                await FollowupAsync(embed: embed.Build());
                return;
            }
            var data = await _warnStrikeService.GetStrikeConfig(Context.Guild.Id);
            data.MaxStrike = limit;
            await _warnStrikeGuildRepository.InsertOrUpdate(data);

            embed.WithDescription($"Set Warn Limit to {limit}");

            if (!data.EnableStrikeSystem)
            {
                embed.Description += "\n**NOTE:** Strike System is currently disabled";
            }
            
            embed.WithColor(data.EnableStrikeSystem ? Color.Blue : Color.DarkOrange);
            await FollowupAsync(embed: embed.Build());
        }
        catch (Exception ex)
        {
            embed.WithDescription(string.Join("\n",
                "Failed to set Warn Limit",
                "```",
                ex.Message,
                "```"
            ));
            embed.WithColor(Color.Red);
            await FollowupAsync(
                embed: embed.Build());
            await _err.Submit(
                new ErrorReportBuilder()
                    .WithNotes($"Failed to update Warn Strike Limit for Guild {Context.Guild.Id}")
                    .WithException(ex)
                    .WithContext(Context));
        }
    }

    [UsedImplicitly]
    [RegisterDBLCommand]
    [CommandContextType(InteractionContextType.Guild)]
    [RequireUserPermission(GuildPermission.ManageGuild)]
    [SlashCommand("strike", "Get current config for Warn Strikes")]
    public async Task WarnStrikeConfigGet()
    {
        await DeferAsync();
        var embed = _embedFactory.CreateEmbed().WithTitle("Warn Strikes - Config");
        try
        {
            var data = await _warnStrikeService.GetStrikeConfig(Context.Guild.Id);
            embed.WithDescription(string.Join("\n", new string[]
            {
                $"{ToEmoji(data.EnableStrikeSystem)} Enabled",
                $":exclamation: Maximum Strikes: {data.MaxStrike}",
                #if DEBUG
                $"{ToEmoji(data.AutoKickWhenMaxStrikeReached)} Kick when Max Strikes reached",
                $"{ToEmoji(data.RequestForKickWhenMaxStrikeReached)} Prompt for Kick when Max Strikes reached",
                #endif
                $":alarm_clock: Strike Window: {data.FormatStrikeWindow()}",
                "",
                $"Last Updated: <t:{data.UpdatedAt}:F>"
            }));
            await FollowupAsync(embed: embed.Build());
        }
        catch (Exception ex)
        {
            embed.WithDescription(string.Join("\n",
                "Failed to get warn strike configuration!",
                string.Empty,
                "This error has been reported to the developers. If this continues occurring, please create an issue on the Xenia Bot Github Repository.",
                "-# The link to the Github Repository can be found in the `/info` command"
            ));
            embed.WithColor(Color.Red);
            await FollowupAsync(
                embed: embed.Build());
            await _err.Submit(
                new ErrorReportBuilder()
                    .WithNotes($"Failed to get Warn Strike Configuration for Guild {Context.Guild.Id}")
                    .WithException(ex)
                    .WithContext(Context));
            return;
        }
    }
    #endregion
    
    private static string ToEmoji(bool value)
    {
        return value ? "<:greencheck:1223209950617014325>" : "<:redcross:1223209928634925087>";
    }
}
