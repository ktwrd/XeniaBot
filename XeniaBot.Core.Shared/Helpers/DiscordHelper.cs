using Discord.Commands;
using Discord.WebSocket;
using Discord;
using XeniaBot.Shared.Helpers;
using XeniaBot.Shared.Services;

namespace XeniaBot.Core.Helpers;

public static class DiscordHelper
{
    public static async Task DeleteMessage(DiscordSocketClient client, SocketMessage arg)
    {
        if (arg is not SocketUserMessage message)
            return;
        var context = new SocketCommandContext(client, message);
        var guild = ExceptionHelper.RetryOnTimedOut(() => context.Guild.GetTextChannel(arg.Channel.Id));
        var msg = await ExceptionHelper.RetryOnTimedOut(async () => await guild.GetMessageAsync(arg.Id));

        if (msg != null)
            await msg.DeleteAsync();
    }
    public static async Task DeleteMessage(DiscordShardedClient client, SocketMessage arg)
    {
        if (arg is not SocketUserMessage message)
            return;
        var context = new ShardedCommandContext(client, message);
        var guild = ExceptionHelper.RetryOnTimedOut(() => context.Guild.GetTextChannel(arg.Channel.Id));
        var msg = await ExceptionHelper.RetryOnTimedOut(async () => await guild.GetMessageAsync(arg.Id));

        if (msg != null)
            await msg.DeleteAsync();
    }
    
    [Obsolete("References CoreContext.Instance")]
    public static string GetUptimeString()
    {
        var current = DateTimeOffset.UtcNow;
        var start = DateTimeOffset.FromUnixTimeSeconds(CoreContext.Instance?.StartTimestamp ?? 0);
        var diff = current - start;
        var data = new List<string>();
        if (Math.Floor(diff.TotalHours) > 0)
            data.Add($"{Math.Floor(diff.TotalHours)}hr");
        if (diff.Minutes > 0)
            data.Add($"{diff.Minutes}m");
        if (diff.Seconds > 0)
            data.Add($"{diff.Seconds}s");
        return string.Join(" ", data);
    }

    #region HasGuildPermission
    public static async Task<bool> HasGuildPermission(IGuild guild, IUser user, GuildPermission[] permissions)
    {
        var guildUser = await ExceptionHelper.RetryOnTimedOut(async () =>
            await guild.GetUserAsync(user.Id));
        return permissions.Any(item => guildUser.GuildPermissions.Has(item));
    }
    public static async Task<bool> HasGuildPermission(IGuild guild, IUser user, GuildPermission permission)
    {
        return await HasGuildPermission(guild, user, [permission]);
    }
    public static async Task<bool> HasGuildPermission(IInteractionContext context, GuildPermission[] permissions, bool sendReply = false)
    {
        var guildUser = await ExceptionHelper.RetryOnTimedOut(async () =>
            await context.Guild.GetUserAsync(context.User.Id));
        var missingPermissions = permissions
            .Where(item => !guildUser.GuildPermissions.Has(item))
            .ToArray();

        if (missingPermissions.Length > 0)
        {
            if (sendReply)
            {
                var missingPermissionsContent = string.Join("\n", missingPermissions.Select(v => v.ToString()));
                await context.Interaction.RespondAsync($"You do not have permission to execute this command. You require the following permissions\n```\n{missingPermissionsContent}\n```", ephemeral: true);
            }
            return false;
        }
        else
        {
            return true;
        }
    }
    public static async Task<bool> HasGuildPermission(IInteractionContext context, GuildPermission permission, bool sendReply = false)
    {
        return await HasGuildPermission(context, [permission], sendReply);
    }
    #endregion
}
