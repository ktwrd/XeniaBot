using Discord;
using Discord.Interactions;
using XeniaBot.Core.Helpers;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using JetBrains.Annotations;
using Microsoft.Extensions.DependencyInjection;
using XeniaBot.Core.LevelSystem.Services;
using XeniaBot.MongoData.Helpers;
using XeniaBot.MongoData.Models;
using XeniaBot.MongoData.Repositories;
using XeniaBot.Shared;
using XeniaBot.Shared.Services;

namespace XeniaBot.Core.LevelSystem.Modules;

[Group("xp", "Experience")]
public class XpModule : InteractionModuleBase
{
    private readonly ErrorReportService _err;
    private readonly LevelSystemService _levelService;
    private readonly LevelMemberRepository _memberRepo;
    private readonly LevelSystemConfigRepository _levelConfigRepo;
    public XpModule(IServiceProvider services)
    {
        _err = services.GetRequiredService<ErrorReportService>();
        _levelService = services.GetRequiredService<LevelSystemService>();
        _memberRepo = services.GetRequiredService<LevelMemberRepository>();
        _levelConfigRepo = services.GetRequiredService<LevelSystemConfigRepository>();
    }
    
    [UsedImplicitly]
    [RegisterDBLCommand]
    [CommandContextType(InteractionContextType.Guild)]
    [SlashCommand("profile", "See the amount of XP you have and what level you are")]
    public async Task Profile()
    {
        var data = await _memberRepo.Get(Context.User.Id, Context.Guild.Id) ?? new LevelMemberModel();
        var metadata = LevelSystemHelper.Generate(data);

        var xp = (data?.Xp ?? 0).ToString("n0");
        var userLevel = metadata.UserLevel.ToString("n0");
        var embed = new EmbedBuilder()
        {
            Footer = new EmbedFooterBuilder()
            {
                Text = "XP: Profile"
            },
            Description = string.Join("\n",
                $"**XP**: {xp}",
                $"**Progress**: {Math.Round(metadata.NextLevelProgress * 100, 3)}% ({metadata.UserXp - metadata.CurrentLevelStart}/{metadata.CurrentLevelEnd})",
                $"**Level**: {userLevel}"
            )
        };

        await Context.Interaction.RespondAsync(embed: embed.Build());
    }

    /// <summary>
    /// Generate leaderboard modal.
    /// </summary>
    /// <param name="guildId">GuildId to use</param>
    /// <param name="size"></param>
    /// <returns></returns>
    public async Task<EmbedBuilder> GenerateServerLeaderboard(ulong guildId, int size = 5)
    {
        size = Math.Min(size, 10);
        var embed = new EmbedBuilder()
            .WithTitle("Xp System - Guild Leaderboard");

        var data = await _memberRepo.GetGuild(guildId);
        GenerateLeaderboard(embed, data, size);
        return embed;
    }

    public static EmbedBuilder GenerateLeaderboard(EmbedBuilder embed, ICollection<LevelMemberModel> data, int size = 5)
    {
        size = Math.Clamp(size, 1, 10);

        var resultLines = new List<string>()
        {
            $"Top {size} of {data.Count} records."
        };

        var sorted = data.OrderByDescending(v => v.Xp).ToArray();
        var length = Math.Min(size, sorted.Length);
        for (int i = 0; i < length; i++)
        {
            var item = sorted[i];
            var details = LevelSystemHelper.Generate(item.Xp);
            resultLines.Add(string.Join(' ',
                RankText[i],
                $"`{item.Xp}xp, level {details.UserLevel}`",
                $"<@{item.UserId}>"
            ));
        }

        embed.WithDescription(string.Join("\n", resultLines));
        return embed;
    }

    [UsedImplicitly]
    [RegisterDBLCommand]
    [CommandContextType(InteractionContextType.Guild)]
    [SlashCommand("leaderboard", "View this guild's XP Leaderboard")]
    public async Task Leaderboard()
    {
        try
        {
            var embed = await GenerateServerLeaderboard(Context.Guild.Id);
            await Context.Interaction.RespondAsync(embed: embed.Build(), ephemeral:true);
        }
        catch (Exception ex)
        {
            var embed = new EmbedBuilder()
                .WithTitle("Xp System - Error")
                .WithDescription($"Failed to generate server leaderboard\n```\n{ex.Message}\n```")
                .WithColor(Color.Red);
            await Context.Interaction.RespondAsync(embed: embed.Build());
            await _err.Submit(
                new ErrorReportBuilder()
                    .WithException(ex)
                    .WithNotes("Failed to generate server leaderboard")
                    .WithContext(Context));
        }
    }

    [UsedImplicitly]
    [RegisterDBLCommand]
    [CommandContextType(InteractionContextType.Guild)]
    [RequireUserPermission(GuildPermission.ManageGuild)]
    [SlashCommand("reward-reload", "Re-grant level-up rewards to members.")]
    public async Task RewardReload()
    {
        var startTimestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        await DeferAsync();
        try
        {
            try
            { 
                await _levelService.ReGrantGuildMembers(Context.Guild.Id);
            }
            catch (Exception ex)
            {
                var embed = new EmbedBuilder()
                    .WithTitle("Xp System - Error")
                    .WithDescription($"Failed to re-grant guild members.\n```\n{ex.Message}\n```")
                    .WithColor(Color.Red);
                await Context.Interaction.FollowupAsync(embed: embed.Build());
                await _err.Submit(
                    new ErrorReportBuilder()
                        .WithException(ex)
                        .WithNotes("Failed to reload rewards in Guild " + Context.Guild.Id)
                        .WithContext(Context));
                return;
            }
            
            await Context.Interaction.FollowupAsync(embed: new EmbedBuilder()
                .WithTitle("Xp System - Re-grant Level-Up Reward")
                .WithDescription($"Done! Took {Math.Round((DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - startTimestamp) / 1000f, 3)}s")
                .WithColor(Color.Blue)
                .Build());
        }
        catch (Exception ex)
        {
            var embed = new EmbedBuilder()
                .WithTitle("Xp System - Error")
                .WithDescription($"Failed to run command.\n```\n{ex.Message}\n```")
                .WithColor(Color.Red);
            await Context.Interaction.FollowupAsync(embed: embed.Build());
            await _err.Submit(
                new ErrorReportBuilder()
                    .WithException(ex)
                    .WithNotes("Failed to reload rewards in Guild " + Context.Guild.Id)
                    .WithContext(Context));
        }
    }

    [UsedImplicitly]
    [RegisterDBLCommand]
    [CommandContextType(InteractionContextType.Guild)]
    [RequireUserPermission(GuildPermission.ManageGuild)]
    [SlashCommand("setchannel", "Set Log Channel")]
    public async Task SetLogChannel(
        [ChannelTypes(ChannelType.Text)] ITextChannel logChannel)
    {
        await DeferAsync();
        try
        {
            var model = await _levelConfigRepo.Get(Context.Guild.Id)
                ?? new LevelSystemConfigModel()
                {
                    GuildId = Context.Guild.Id
                };

            model.LevelUpChannel = logChannel.Id;
            await _levelConfigRepo.Set(model);
            await FollowupAsync(
                embed: new EmbedBuilder()
                    .WithTitle("Xp System - Set Log Channel")
                    .WithDescription($"Log Channel updated to <#{model.LevelUpChannel}>")
                    .WithColor(Color.Green)
                    .WithCurrentTimestamp()
                    .Build());
        }
        catch (Exception ex)
        {
            await FollowupAsync(
                embed: new EmbedBuilder()
                    .WithTitle("Xp System - Set Log Channel")
                    .WithDescription($"Failed to update channel. `{ex.Message}`")
                    .WithColor(Color.Red)
                    .WithCurrentTimestamp()
                    .Build());
            await _err.Submit(
                new ErrorReportBuilder()
                    .WithException(ex)
                    .WithNotes("Failed to update log channel in Guild " + Context.Guild.Id)
                    .WithContext(Context));
        }
    }

    [UsedImplicitly]
    [RegisterDBLCommand]
    [CommandContextType(InteractionContextType.Guild)]
    [RequireUserPermission(GuildPermission.ManageGuild)]
    [SlashCommand("enable", "Enable xp system")]
    public async Task Enable()
    {
        await DeferAsync();
        try
        {
            var model = await _levelConfigRepo.Get(Context.Guild.Id)
                ?? new LevelSystemConfigModel()
                {
                    GuildId = Context.Guild.Id
                };

            model.Enable = true;
            await _levelConfigRepo.Set(model);
            await FollowupAsync(
                embed: new EmbedBuilder()
                    .WithTitle("Xp System - Enable Module")
                    .WithDescription("Successfully enabled!\nAll messages from now on will count towards your total XP.")
                    .WithColor(Color.Green)
                    .WithCurrentTimestamp()
                    .Build());
        }
        catch (Exception ex)
        {
            await FollowupAsync(
                embed: new EmbedBuilder()
                    .WithTitle("Xp System - Enable Module")
                    .WithDescription("Failed to enable XP Module!\n\nThis error has been reported to the developers. If you keep on encountering this error, please create an issue (link can be found with the `/info` command)")
                    .WithColor(Color.Red)
                    .WithCurrentTimestamp()
                    .Build());
            await _err.Submit(
                new ErrorReportBuilder()
                    .WithException(ex)
                    .WithNotes("Failed to enable XP Module in Guild " + Context.Guild.Id)
                    .WithContext(Context));
        }
    }
    public static string[] RankText => new []
    {
        ":first_place:",
        ":second_place:",
        ":third_place:",
        ":four:",
        ":five:",
        ":six:",
        ":seven:",
        ":eight:",
        ":nine:",
        ":keycap_ten:"  
    };
    
    [UsedImplicitly]
    [RequireDeveloper]
    [SlashCommand("leaderboard-global", "List the global leaderboard (top 10)")]
    public async Task GlobalLeaderboard()
    {
        if (CoreContext.Instance?.Config.Data.UserWhitelist.Contains(Context.User.Id) != true)
        {
            await RespondAsync("You do not have access to this command");
            return;
        }

        await DeferAsync();

        try
        {
            var embed = new EmbedBuilder()
                .WithTitle("Xp System - Global Leaderboard");


            var data = await _memberRepo.GetAllUsersCombined();
            GenerateLeaderboard(embed, data, 10);
            await FollowupAsync(embed: embed.Build());
        }
        catch (Exception ex)
        {
            await FollowupWithFileAsync(
                new MemoryStream(Encoding.UTF8.GetBytes(ex.ToString())), "exception.txt",
                $"Failed to fetch leaderboard\n```\n{ex.Message}\n```");
        }
    }

    [UsedImplicitly]
    [RegisterDBLCommand]
    [CommandContextType(InteractionContextType.Guild)]
    [RequireUserPermission(GuildPermission.ManageGuild)]
    [SlashCommand("disable", "Disable xp system")]
    public async Task Disable()
    {
        await DeferAsync();
        try
        {
            var model = await _levelConfigRepo.Get(Context.Guild.Id)
                ?? new LevelSystemConfigModel()
                {
                    GuildId = Context.Guild.Id
                };

            model.Enable = false;
            await _levelConfigRepo.Set(model);
            await FollowupAsync(
                embed: new EmbedBuilder()
                    .WithTitle("Xp System")
                    .WithDescription("Successfully disabled module.\n\nNo data has been deleted, but new messages from now on will no longer contribute to a users XP.")
                    .WithColor(Color.Green)
                    .WithCurrentTimestamp()
                    .Build());
        }
        catch (Exception ex)
        {
            await FollowupAsync(
                embed: new EmbedBuilder()
                    .WithTitle("Xp System")
                    .WithDescription($"Failed to disable module! `{ex.Message}`")
                    .WithColor(Color.Red)
                    .WithCurrentTimestamp()
                    .Build());
            await _err.Submit(
                new ErrorReportBuilder()
                    .WithException(ex)
                    .WithNotes("Failed to disable XP Module in Guild " + Context.Guild.Id)
                    .WithContext(Context));
        }
    }

    [UsedImplicitly]
    [RegisterDBLCommand]
    [CommandContextType(InteractionContextType.Guild)]
    [RequireUserPermission(GuildPermission.ManageGuild)]
    [SlashCommand("silence", "Disable or enable level-up notifications.")]
    public async Task Silence(bool value)
    {
        await DeferAsync();
        var embed = new EmbedBuilder()
            .WithTitle("Xp System - \"Level Up\" Message Visibility")
            .WithColor(Color.Blue)
            .WithCurrentTimestamp();
        try
        {
            var model = await _levelConfigRepo.Get(Context.Guild.Id)
                ?? new LevelSystemConfigModel()
                {
                    GuildId = Context.Guild.Id
                };

            model.ShowLeveUpMessage = value;
            await _levelConfigRepo.Set(model);
            await FollowupAsync(
                embed: embed.WithDescription(value ? "Level Up notifications *will now be shown*" : "Level Up Notifications *will be hidden*").Build());
        }
        catch (Exception ex)
        {
            await FollowupAsync(
                embed: embed
                    .WithDescription($"Failed to enable/disable level-up messages!\n\nThis error has been reported to the developers. If this continues happening, please raise an issue on the Xenia Bot Github repository. (linked in the `/info` command)")
                    .WithColor(Color.Red)
                    .Build());
            await _err.Submit(
                new ErrorReportBuilder()
                    .WithException(ex)
                    .WithNotes("Failed to silence level-up messages for XP Module in Guild " + Context.Guild.Id)
                    .WithContext(Context));
        }
    }
}
