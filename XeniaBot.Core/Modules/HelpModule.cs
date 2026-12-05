using Discord.Interactions;
using System.Threading.Tasks;
using XeniaBot.Core.Helpers;
using XeniaBot.Shared;
using XeniaBot.Shared.Services;

namespace XeniaBot.Core.Modules;

[Group("help", "Usage help for commands and modules")]
public class HelpModule(XeniaEmbedFactory embedFactory) : InteractionModuleBase
{
    [SlashCommand("remind", "Usage for the reminder command")]
    [RegisterDBLCommand]
    public async Task Remind()
    {
        var embed = embedFactory.CreateEmbed()
            .WithTitle("Help - Reminders")
            .WithDescription(string.Join("\n\n",
                "To use the reminder system, you can call it with the `/remind` command.",
                "For the `when` parameter it supports unordered day/hour/minute/second definition. So if you want to set a reminder for 3 days and 40min you can use the following command",
                "`/remind 3d 40m`"
            ));
        await Context.Interaction.RespondAsync(embed: embed.Build());
    }

    [SlashCommand("bansync", "Usage for the BanSync module")]
    [RegisterDBLCommand]
    public async Task BanSync()
    {
        var embed = embedFactory.CreateEmbed()
            .WithTitle("Help - BanSync")
            .WithDescription(string.Join("\n\n",
                "> **Developer Note:**\n> Yes, we're aware that the name \"BanSync\" is a bit confusing when you find out that Xenia *doesn't* automatically ban people. " +
                "All you get is a notification that someone in your server, was banned in another server that Xenia is in. [There's currently an issue on our Github to resolve this](https://github.com/ktwrd/XeniaBot/issues/54), and it is open for suggestions.",
                "The Ban Sync module is used to notify other server operators when a member was banned in your server (only if that member is also in the other peoples servers).",
                "For more information, check out the [Ban Sync Guide](https://xenia.kate.pet/guide/about_bansync)."));
        await Context.Interaction.RespondAsync(embed: embed.Build());
    }
}