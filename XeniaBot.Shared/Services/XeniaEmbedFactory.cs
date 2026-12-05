using System;
using Discord;
using Discord.WebSocket;
using XeniaBot.Shared.Helpers;

namespace XeniaBot.Shared.Services;

public class XeniaEmbedFactory(DiscordShardedClient client, ProgramDetails details)
{
    public EmbedBuilder CreateEmbed(EmbedBuilder? embed=null)
    {
        embed ??= new EmbedBuilder();
        
        var icon = ExceptionHelper.RetryOnTimedOut(() => client.CurrentUser.GetAvatarUrl());

        return embed
            .WithTimestamp(DateTimeOffset.UtcNow)
            .WithFooter(new EmbedFooterBuilder()
                .WithText($"Xenia v{details.Version}")
                .WithIconUrl(icon));
    }
}