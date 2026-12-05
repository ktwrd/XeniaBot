using Discord;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;
using NLog;
using Sentry;
using System;
using System.Collections.Generic;
using System.Data;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using XeniaBot.Core.Helpers;
using XeniaBot.Data.Models.Archival;
using XeniaBot.DiscordCache.Controllers;
using XeniaBot.DiscordCache.Helpers;
using XeniaBot.DiscordCache.Models;
using XeniaBot.MongoData.Repositories;
using XeniaBot.Shared;
using XeniaBot.Shared.Helpers;
using XeniaBot.Shared.Services;

namespace XeniaBot.Core.Services.Wrappers;

[XeniaController]
public class DiscordCacheService : BaseService
{
    private readonly Logger _log = LogManager.GetLogger("Xenia." + nameof(DiscordCacheService));

    public DiscordCacheGenericRepository<CacheMessageModel> CacheMessageConfig { get; }
    public DiscordCacheGenericRepository<CacheUserModel> CacheUserConfig { get; }
    public DiscordCacheGenericRepository<CacheGuildMemberModel> CacheGuildMemberConfig { get; }
    public DiscordCacheGenericRepository<CacheGuildModel> CacheGuildConfig { get; }

    public DiscordCacheGenericRepository<CacheForumChannelModel> CacheForumChannelConfig { get; }
    public DiscordCacheGenericRepository<CacheVoiceChannelModel> CacheVoiceChannelConfig { get; }
    public DiscordCacheGenericRepository<CacheStageChannelModel> CacheStageChannelConfig { get; }
    public DiscordCacheGenericRepository<CacheTextChannelModel> CacheTextChannelConfig { get; }
    private readonly UserConfigRepository _userConfig;
    private readonly DiscordShardedClient _client;
    private readonly ErrorReportService _err;
    public DiscordCacheService(IServiceProvider services)
        : base(services)
    {
        _userConfig = services.GetRequiredService<UserConfigRepository>();
        _client = services.GetRequiredService<DiscordShardedClient>();
        _err = services.GetRequiredService<ErrorReportService>();
        
        CacheMessageConfig = new DiscordCacheGenericRepository<CacheMessageModel>(CacheMessageModel.CollectionName, services);
        CacheUserConfig = new DiscordCacheGenericRepository<CacheUserModel>(CacheUserModel.CollectionName, services);
        CacheGuildMemberConfig =
            new DiscordCacheGenericRepository<CacheGuildMemberModel>(CacheGuildMemberModel.CollectionName, services);
        CacheGuildConfig = new DiscordCacheGenericRepository<CacheGuildModel>(CacheGuildModel.CollectionName, services);


        CacheForumChannelConfig =
            new DiscordCacheGenericRepository<CacheForumChannelModel>(CacheForumChannelModel.CollectionName, services);
        CacheVoiceChannelConfig =
            new DiscordCacheGenericRepository<CacheVoiceChannelModel>(CacheVoiceChannelModel.CollectionName, services);
        CacheStageChannelConfig =
            new DiscordCacheGenericRepository<CacheStageChannelModel>(CacheStageChannelModel.CollectionName, services);
        CacheTextChannelConfig =
            new DiscordCacheGenericRepository<CacheTextChannelModel>(CacheTextChannelModel.CollectionName, services);
    }

    public override Task InitializeAsync()
    {
        _client.MessageReceived += _client_MessageReceived;
        _client.MessageUpdated += _client_MessageUpdated;
        _client.MessageDeleted += _client_MessageDeleted;
        _client.MessagesBulkDeleted += _client_MessagesBulkDeleted;

        _client.UserUpdated += _client_UserUpdated;

        _client.GuildUpdated += _client_GuildUpdated;
        _client.JoinedGuild += _client_GuildJoined;
        _client.GuildMemberUpdated += _client_GuildMemberUpdated;

        _client.ChannelUpdated += _client_ChannelUpdated;
        _client.ChannelCreated += _client_ChannelCreated;
        return Task.CompletedTask;
    }

    public event MessageDiffDelegate MessageChange;
    public event UserDiffDelegate UserChange;
    public event GuildMemberDiffDelegate GuildMemberChange;
    public event GuildDiffDelegate GuildChange;
    public event ChannelDiffDelegate ChannelChange;
    private void OnMessageChange(MessageChangeType type, CacheMessageModel current, CacheMessageModel? previous)
    {
        if (MessageChange != null)
        {
            MessageChange?.Invoke(type, current, previous);
        }
    }

    private void OnUserChange(CacheChangeType type, CacheUserModel current, CacheUserModel? previous)
    {
        if (UserChange != null)
        {
            UserChange?.Invoke(type, current, previous);
        }
    }

    private void OnGuildMemberChange(CacheChangeType type,
        CacheGuildMemberModel current,
        CacheGuildMemberModel? previous)
    {
        if (GuildMemberChange != null)
        {
            GuildMemberChange?.Invoke(type, current, previous);
        }
    }

    private void OnGuildChange(CacheChangeType type,
        CacheGuildModel current,
        CacheGuildModel? previous)
    {
        if (GuildChange != null)
        {
            GuildChange?.Invoke(type, current, previous);
        }
    }

    private void OnChannelChange(CacheChangeType type,
        CacheGuildChannelModel current,
        CacheGuildChannelModel? previous)
    {
        if (ChannelChange != null)
            ChannelChange?.Invoke(type, current, previous);
    }

    private async Task _client_UserUpdated(SocketUser previous, SocketUser current)
    {
        try
        {
            var userConfig = await _userConfig.GetOrDefault(previous.Id);
            if (!userConfig.EnableProfileTracking)
                return;
            var data = await CacheUserConfig.GetLatest(previous.Id);
            var currentData = CacheUserModel.FromExisting(current);
            if (currentData == null)
                throw new NoNullAllowedException("currentData is null");
            await CacheUserConfig.Add(currentData);
            OnUserChange(
                CacheChangeType.Update,
                currentData,
                data);
        }
        catch (Exception ex)
        {
            _log.Error(ex, $"Failed to run DiscordCacheService._client_UserUpdated for User \"{current}\" ({current.Id})");
            try
            {
                var oldJson = JsonSerializer.Serialize(previous, SerializerOptions);
                var newJson = JsonSerializer.Serialize(current, SerializerOptions);
                await _err.Submit(
                    new ErrorReportBuilder()
                        .WithException(ex)
                        .WithNotes(
                            string.Join(
                                "\n",
                                "Failed to run DiscordCacheService._client_UserUpdated",
                                "```",
                                $"Id: {current?.Id}",
                                $"Display Name: {current?.GlobalName}",
                                $"Username: {current?.Username}",
                                $"Created At: {current?.CreatedAt}",
                                "```"))
                        .AddSerializedAttachment("old.json", oldJson ?? "{}")
                        .AddSerializedAttachment("new.json", newJson ?? "{}"));
            }
            catch (Exception iex)
            {
                _log.Error(iex, "Failed to report error");
            }
        }
    }

    private async Task _client_GuildUpdated(SocketGuild previous, SocketGuild current)
    {
        try
        {
            var data = await CacheGuildConfig.GetLatest(previous.Id);
            var currentData = CacheGuildModel.FromGuild(current);
            await CacheGuildConfig.Add(currentData);
            OnGuildChange(
                CacheChangeType.Update,
                currentData,
                data);
        }
        catch (Exception ex)
        {
            _log.Error(ex, $"Failed to run DiscordCacheService._client_GuildUpdated ({current}, {current.Id})");
            try
            {
                var oldJson = JsonSerializer.Serialize(previous, SerializerOptions);
                var newJson = JsonSerializer.Serialize(current, SerializerOptions);
                await _err.Submit(
                    new ErrorReportBuilder()
                        .WithException(ex)
                        .WithNotes(
                            string.Join(
                                "\n",
                                "Failed to run DiscordCacheService._client_GuildUpdated",
                                "```",
                                $"Id: {current?.Id}",
                                $"Name: {current?.Name}",
                                $"Created At: {current?.CreatedAt}",
                                $"Owner: {current?.Owner?.DisplayName} ({current?.Owner?.Username}, {current?.Owner?.Id})",
                                "```"))
                        .AddSerializedAttachment("old.json", oldJson ?? "{}")
                        .AddSerializedAttachment("new.json", newJson ?? "{}"));
            }
            catch (Exception iex)
            {
                _log.Error(iex, "Failed to report error");
            }
        }
    }

    private async Task _client_GuildJoined(SocketGuild current)
    {
        try
        {
            var data = await CacheGuildConfig.GetLatest(current.Id);
            var currentData = CacheGuildModel.FromGuild(current);
            await CacheGuildConfig.Add(currentData);
            OnGuildChange(
                CacheChangeType.Create,
                currentData,
                data);
        }
        catch (Exception ex)
        {
            _log.Error(ex, $"Failed to run DiscordCacheService._client_GuildJoined ({current.Id})");
            try
            {
                var newJson = SerializeJsonSafe(current);
                await _err.Submit(
                    new ErrorReportBuilder()
                        .WithException(ex)
                        .WithNotes(
                            string.Join(
                                "\n",
                                "Failed to run DiscordCacheService._client_GuildJoined",
                                "```",
                                $"Id: {current?.Id}",
                                $"Name: {current?.Name}",
                                $"Created At: {current?.CreatedAt}",
                                $"Owner: {current?.Owner?.DisplayName} ({current?.Owner?.Username}, {current?.Owner?.Id})",
                                "```"))
                        .AddSerializedAttachment("new.json", newJson ?? "{}"));
            }
            catch (Exception iex)
            {
                _log.Error(iex, "Failed to report error");
            }
        }
    }

    private string? SerializeJsonSafe<T>(T data)
    {
        string? result = null;
        try
        {
            result = JsonSerializer.Serialize(data, SerializerOptions);
        }
        catch (Exception ex)
        {
            _log.Warn(ex, $"Failed to serialize {typeof(T)}");
        }
        return result;
    }

    private static JsonSerializerOptions SerializerOptions
        => new()
        {
            IgnoreReadOnlyFields = false,
            IgnoreReadOnlyProperties = false,
            IncludeFields = true,
            WriteIndented = true,
            ReferenceHandler = ReferenceHandler.Preserve,
            MaxDepth = 12,
        };

    /// <summary>
    /// Invoked when <see cref="DiscordShardedClient.GuildMemberUpdated"/> is fired.
    /// </summary>
    /// <param name="oldMember">Previous member state</param>
    /// <param name="newMember">Current member state</param>
    private async Task _client_GuildMemberUpdated(Cacheable<SocketGuildUser, ulong> oldMember,
        SocketGuildUser newMember)
    {
        try
        {
            // blacklist guild that is known for spamming
            if (newMember.Guild.Id == 1095798719363956786)
                return;
            _log.Debug($"Checking {newMember.DisplayName} ({newMember.Id}) in {newMember.Guild.Name} ({newMember.Guild.Id})");
            var data = await CacheGuildMemberConfig.GetLatest(oldMember.Id);
            var currentData = CacheGuildMemberModel.FromExisting(newMember);
            if (currentData == null)
                throw new NoNullAllowedException("currentData is null for member ");
            await CacheGuildMemberConfig.Add(currentData);
            OnGuildMemberChange(CacheChangeType.Update,
                currentData,
                data);
        }
        catch (Exception ex)
        {
            _log.Error(ex, $"Failed to run DiscordCacheService._client_GuildMemberUpdated ({oldMember.Id} in {newMember?.Guild.Id})");
            try
            {
                var oldJson = JsonSerializer.Serialize(oldMember.Value, SerializerOptions);
                var newJson = JsonSerializer.Serialize(newMember, SerializerOptions);
                await _err.Submit(
                    new ErrorReportBuilder()
                        .WithException(ex)
                        .WithNotes(
                            string.Join(
                                "\n",
                                $"Failed to run DiscordCacheService._client_GuildMemberUpdated ({oldMember.Id} in {newMember?.Guild.Id})\n",
                                "```",
                                $"Guild: {newMember?.Guild.Name} ({newMember?.Guild.Id})",
                                $"User: {newMember?.DisplayName} ({newMember?.Username}, {newMember?.Id})",
                                "```"))
                        .AddSerializedAttachment("old.json", oldJson ?? "{}")
                        .AddSerializedAttachment("new.json", newJson ?? "{}"));
            }
            catch (Exception iex)
            {
                _log.Error(iex, $"Failed to report error");
            }
        }
    }

    private async Task _client_ChannelUpdated(SocketChannel oldChannel, SocketChannel newChannel)
    {
        if (!(newChannel is SocketGuildChannel guildChannel))
            return;
        _log.Debug($"Checking Channel {guildChannel.Name} ({guildChannel.Id}) in {guildChannel.Guild.Name} ({guildChannel.Guild.Id})");

        var channelType = DiscordCacheHelper.GetChannelType(guildChannel);
        switch (channelType)
        {
            case CacheChannelType.Forum:
                if (newChannel is SocketForumChannel forumChannel)
                {
                    try
                    {
                        var forumData = await CacheForumChannelConfig.GetLatest(forumChannel.Id);
                        var forumCurrentData = new CacheForumChannelModel().Update(forumChannel);
                        await CacheForumChannelConfig.Add(forumCurrentData);
                        OnChannelChange(CacheChangeType.Update, forumCurrentData, forumData);
                    }
                    catch (Exception ex)
                    {
                        _log.Error(ex, $"Failed to process forum channel in DiscordCacheService._client_ChannelUpdated ({guildChannel.Id})");
                        try
                        {
                            string? channelJson = null;
                            try
                            {
                                channelJson = JsonSerializer.Serialize(forumChannel, SerializerOptions);
                            }
                            catch (Exception xxe)
                            {
                                _log.Error(xxe, $"Failed to serialize {nameof(channelJson)} ({forumChannel.GetType()})");
                                try
                                { channelJson = JsonSerializer.Serialize(forumChannel.DictionarySerialize(), SerializerOptions); }
                                catch (Exception xie)
                                {
                                    _log.Warn(xie, $"can't even do DictionarySerialize");
                                }
                            }
                            await _err.Submit(
                                new ErrorReportBuilder()
                                    .WithException(ex)
                                    .WithNotes(
                                        string.Join(
                                            "\n",
                                            "Failed to process forum channel in DiscordCacheService._client_ChannelUpdated",
                                            "```",
                                            $"Channel: {guildChannel.Name} ({guildChannel.Id})",
                                            $"Guild: {guildChannel.Guild.Name} ({guildChannel.Guild.Id})",
                                            "```"))
                                    .AddSerializedAttachment("channel.json", channelJson ?? "{}"));
                        }
                        catch (Exception iex)
                        {
                            _log.Error(iex, "Failed to report error");
                        }
                    }
                }
                break;
            case CacheChannelType.Voice:
                if (newChannel is SocketVoiceChannel voiceChannel)
                {
                    try
                    {
                        var voiceData = await CacheVoiceChannelConfig.GetLatest(voiceChannel.Id);
                        var voiceCurrentData = new CacheVoiceChannelModel().Update(voiceChannel);
                        await CacheVoiceChannelConfig.Add(voiceCurrentData);
                        OnChannelChange(CacheChangeType.Update, voiceCurrentData, voiceData);
                    }
                    catch (Exception ex)
                    {
                        _log.Error(ex, $"Failed to process voice channel in DiscordCacheService._client_ChannelUpdated ({guildChannel.Id})");
                        try
                        {
                            string? channelJson = null;
                            try
                            {
                                channelJson = JsonSerializer.Serialize(voiceChannel, SerializerOptions);
                            }
                            catch (Exception xxe)
                            {
                                _log.Error(xxe, $"Failed to serialize {nameof(channelJson)} ({voiceChannel.GetType()})");
                                try
                                { channelJson = JsonSerializer.Serialize(voiceChannel.DictionarySerialize(), SerializerOptions); }
                                catch (Exception xie)
                                {
                                    _log.Warn(xie, $"can't even do DictionarySerialize");
                                }
                            }
                            await _err.Submit(
                                new ErrorReportBuilder()
                                    .WithException(ex)
                                    .WithNotes(
                                        string.Join(
                                            "\n",
                                            $"Failed to process voice channel in DiscordCacheService._client_ChannelUpdated",
                                            "```",
                                            $"Channel: {guildChannel.Name} ({guildChannel.Id})",
                                            $"Guild: {guildChannel.Guild.Name} ({guildChannel.Guild.Id})",
                                            "```"))
                                    .AddSerializedAttachment("channel.json", channelJson ?? "{}"));
                        }
                        catch (Exception iex)
                        {
                            _log.Error(iex, $"Failed to report error");
                        }
                    }
                }
                break;
            case CacheChannelType.Text:
                if (newChannel is SocketTextChannel textChannel)
                {
                    try
                    {
                        var textData = await CacheTextChannelConfig.GetLatest(textChannel.Id);
                        var textCurrentData = new CacheTextChannelModel().Update(textChannel);
                        await CacheTextChannelConfig.Add(textCurrentData);
                        OnChannelChange(CacheChangeType.Update, textCurrentData, textData);
                    }
                    catch (Exception ex)
                    {
                        _log.Error(ex, $"Failed to process text channel in DiscordCacheService._client_ChannelUpdated ({guildChannel.Id})");
                        try
                        {
                            string? channelJson = null;
                            try
                            {
                                channelJson = JsonSerializer.Serialize(textChannel, SerializerOptions);
                            }
                            catch (Exception xxe)
                            {
                                _log.Error(xxe, $"Failed to serialize {nameof(channelJson)} ({textChannel.GetType()})");
                                try
                                { channelJson = JsonSerializer.Serialize(textChannel.DictionarySerialize(), SerializerOptions); }
                                catch (Exception xie)
                                {
                                    _log.Warn(xie, $"can't even do DictionarySerialize");
                                }
                            }
                            await _err.Submit(
                                new ErrorReportBuilder()
                                    .WithException(ex)
                                    .WithNotes(
                                        string.Join(
                                            "\n",
                                            $"Failed to process text channel in DiscordCacheService._client_ChannelUpdated",
                                            "```",
                                            $"Channel: {guildChannel.Name} ({guildChannel.Id})",
                                            $"Guild: {guildChannel.Guild.Name} ({guildChannel.Guild.Id})",
                                            "```"))
                                    .AddSerializedAttachment("channel.json", channelJson ?? "{}"));
                        }
                        catch (Exception iex)
                        {
                            _log.Error(iex, $"Failed to report error");
                        }
                    }
                }
                break;
        }
    }

    private async Task _client_ChannelCreated(SocketChannel channel)
    {
        if (!(channel is SocketGuildChannel guildChannel))
            return;

        var channelType = DiscordCacheHelper.GetChannelType(guildChannel);
        _log.Debug($"Checking Channel {guildChannel.Name} ({guildChannel.Id}) in {guildChannel.Guild.Name} ({guildChannel.Guild.Id})");
        switch (channelType)
        {
            case CacheChannelType.Forum:
                if (guildChannel is SocketForumChannel forumChannel)
                {
                    try
                    {
                        var forumData = await CacheForumChannelConfig.GetLatest(forumChannel.Id);
                        var forumCurrentData = new CacheForumChannelModel().Update(forumChannel);
                        await CacheForumChannelConfig.Add(forumCurrentData);
                        OnChannelChange(CacheChangeType.Create, forumCurrentData, forumData);
                    }
                    catch (Exception ex)
                    {
                        _log.Error(ex, $"Failed to process forum channel in DiscordCacheService._client_ChannelCreated ({guildChannel.Id})");
                        try
                        {
                            string? channelJson = null;
                            try
                            {
                                channelJson = JsonSerializer.Serialize(forumChannel, SerializerOptions);
                            }
                            catch (Exception xxe)
                            {
                                _log.Error(xxe, $"Failed to serialize {nameof(channelJson)} ({forumChannel.GetType()})");
                                try
                                { channelJson = JsonSerializer.Serialize(forumChannel.DictionarySerialize(), SerializerOptions); }
                                catch (Exception xie)
                                {
                                    _log.Warn(xie, "can't even do DictionarySerialize");
                                }
                            }
                            await _err.Submit(
                                new ErrorReportBuilder()
                                    .WithException(ex)
                                    .WithNotes(
                                        string.Join(
                                            "\n",
                                            $"Failed to process forum channel in DiscordCacheService._client_ChannelCreated",
                                            "```",
                                            $"Channel: {guildChannel.Name} ({guildChannel.Id})",
                                            $"Guild: {guildChannel.Guild.Name} ({guildChannel.Guild.Id})",
                                            "```"))
                                    .AddSerializedAttachment("channel.json", channelJson ?? "{}"));
                        }
                        catch (Exception iex)
                        {
                            _log.Error(iex, $"Failed to report error");
                        }
                    }
                }
                break;
            case CacheChannelType.Voice:
                if (guildChannel is SocketVoiceChannel voiceChannel)
                {
                    try
                    {
                        var voiceData = await CacheVoiceChannelConfig.GetLatest(voiceChannel.Id);
                        var voiceCurrentData = new CacheVoiceChannelModel().Update(voiceChannel);
                        await CacheVoiceChannelConfig.Add(voiceCurrentData);
                        OnChannelChange(CacheChangeType.Create, voiceCurrentData, voiceData);
                    }
                    catch (Exception ex)
                    {
                        _log.Error(ex, $"Failed to process voice channel in DiscordCacheService._client_ChannelCreated ({guildChannel.Id})");
                        try
                        {
                            string? channelJson = null;
                            try
                            {
                                channelJson = JsonSerializer.Serialize(voiceChannel, SerializerOptions);
                            }
                            catch (Exception xxe)
                            {
                                _log.Error(xxe, $"Failed to serialize {nameof(channelJson)} ({voiceChannel.GetType()})");
                                try
                                { channelJson = JsonSerializer.Serialize(voiceChannel.DictionarySerialize(), SerializerOptions); }
                                catch (Exception xie)
                                {
                                    _log.Warn(xie, $"can't even do DictionarySerialize");
                                }
                            }
                            await _err.Submit(
                                new ErrorReportBuilder()
                                    .WithException(ex)
                                    .WithNotes(
                                        string.Join(
                                            "\n",
                                            $"Failed to process voice channel in DiscordCacheService._client_ChannelCreated ({guildChannel.Id})",
                                            "```",
                                            $"Channel: {guildChannel.Name} ({guildChannel.Id})",
                                            $"Guild: {guildChannel.Guild.Name} ({guildChannel.Guild.Id})",
                                            "```"))
                                    .AddSerializedAttachment("channel.json", channelJson ?? "{}"));
                        }
                        catch (Exception iex)
                        {
                            _log.Error(iex, $"Failed to report error");
                        }
                    }
                }
                break;
            case CacheChannelType.Text:
                if (guildChannel is SocketTextChannel textChannel)
                {
                    try
                    {
                        var textData = await CacheTextChannelConfig.GetLatest(textChannel.Id);
                        var textCurrentData = new CacheTextChannelModel().Update(textChannel);
                        await CacheTextChannelConfig.Add(textCurrentData);
                        OnChannelChange(CacheChangeType.Create, textCurrentData, textData);
                    }
                    catch (Exception ex)
                    {
                        _log.Error(ex, $"Failed to process text channel in DiscordCacheService._client_ChannelCreated ({guildChannel.Id})");
                        try
                        {
                            string? channelJson = null;
                            try
                            {
                                channelJson = JsonSerializer.Serialize(textChannel, SerializerOptions);
                            }
                            catch (Exception xxe)
                            {
                                _log.Error(xxe, $"Failed to serialize {nameof(channelJson)} ({textChannel.GetType()})");
                                try
                                { channelJson = JsonSerializer.Serialize(textChannel.DictionarySerialize(), SerializerOptions); }
                                catch (Exception xie)
                                {
                                    _log.Warn(xie, "can't even do DictionarySerialize");
                                }
                            }
                            await _err.Submit(
                                new ErrorReportBuilder()
                                    .WithException(ex)
                                    .WithNotes(
                                        string.Join(
                                            "\n",
                                            $"Failed to process text channel in DiscordCacheService._client_ChannelCreated ({guildChannel.Id})",
                                            "```",
                                            $"Channel: {guildChannel.Name} ({guildChannel.Id})",
                                            $"Guild: {guildChannel.Guild.Name} ({guildChannel.Guild.Id})",
                                            "```"))
                                    .AddSerializedAttachment("channel.json", channelJson ?? "{}"));
                        }
                        catch (Exception iex)
                        {
                            _log.Error(iex, "Failed to report error");
                        }
                    }
                }
                break;
        }
    }

    #region Message

    private Task _client_MessageReceived(SocketMessage message)
    {
        _log.Debug($"Handling message {message.Id} in {message.Channel.Name} ({message.Channel.Id})");
        new Thread((ThreadStart)async delegate
        {
            try
            {
                await HandleMessageReceived(message);
            }
            catch (Exception ex)
            {
                _log.Error(ex, $"Failed to run {nameof(HandleMessageReceived)}");
            }
        }).Start();
        return Task.CompletedTask;
    }
    private async Task HandleMessageReceived(SocketMessage message)
    {
        try
        {
            var data = CacheMessageModel.FromExisting(message);
            if (data == null)
            {
                _log.Warn($"{nameof(CacheMessageModel)}.{nameof(CacheMessageModel.FromExisting)} returned null, maybe {nameof(message)} is null? (is null: {message == null})");
                return;
            }
            await CacheMessageConfig.Add(data);
            OnMessageChange(
                MessageChangeType.Create,
                data,
                null);
        }
        catch (Exception ex)
        {
            _log.Error(ex, $"Failed to run {nameof(DiscordCacheService)}.{nameof(_client_MessageUpdated)} ({message.Id} in {message.Channel.Id})");
            try
            {
                string? msgJson = null;
                try
                {
                    msgJson = JsonSerializer.Serialize(message, SerializerOptions);
                }
                catch (Exception xxe)
                {
                    _log.Error(xxe, $"Failed to serialize JSON of {nameof(SocketMessage)}");
                    try
                    {
                        msgJson = JsonSerializer.Serialize(message.DictionarySerialize(), SerializerOptions);
                    }
                    catch (Exception xie)
                    {
                        _log.Warn(xie, $"can't even do DictionarySerialize");
                    }
                }
                IGuild? guild = null;
                if (message.Channel is IGuildChannel guildChannel)
                {
                    guild = guildChannel.Guild;
                }
                await _err.Submit(
                    new ErrorReportBuilder()
                        .WithException(ex)
                        .WithNotes(
                            string.Join(
                                "\n",
                                "Failed to run DiscordCacheService._client_MessageUpdated",
                                "```",
                                $"Message Id: {message.Id}",
                                $"Channel: {message.Channel.Name} ({message.Channel.Id})",
                                $"Guild: {guild?.Name} ({guild?.Id})",
                                $"Author: {message.Author.GlobalName} ({message.Author.Username}, {message.Author.Id})",
                                "```"))
                        .AddSerializedAttachment("message.json", msgJson ?? "{}"));
            }
            catch (Exception iex)
            {
                _log.Error(iex, $"Failed to report error");
            }
        }
    }

    private async Task _client_MessageUpdated(
        Cacheable<IMessage, ulong> previousMessage,
        SocketMessage newMessage,
        ISocketMessageChannel channel)
    {
        if (newMessage == null) return;
        try
        {
            _log.Debug($"Handling message {newMessage.Id} in {newMessage.Channel.Name} ({newMessage.Channel.Id})");
            // convert data to type that mongo can support
            var data = CacheMessageModel.FromExisting(newMessage)!;

            // set guild if message was actually sent in a server (and not dms)
            if (channel is SocketGuildChannel { Guild: not null } socketChannel)
                data.GuildId = socketChannel.Guild.Id;
            // fetch previous message for event emit
            var previous = await CacheMessageConfig.GetLatest(data.Snowflake);

            // save in db
            await CacheMessageConfig.Add(data);

            // emit event for other controllers.
            OnMessageChange(
                MessageChangeType.Update,
                data,
                previous);
        }
        catch (Exception ex)
        {
            _log.Error(ex, $"Failed to run DiscordCacheService._client_MessageUpdated ({previousMessage.Id} in {channel.Id})");
            try
            {
                var msgJson = SerializeJsonSafe(newMessage);
                var channelJson = SerializeJsonSafe(channel);

                IGuild? guild = null;
                if (channel is IGuildChannel guildChannel)
                {
                    guild = guildChannel.Guild;
                }

                await _err.Submit(
                    new ErrorReportBuilder()
                        .WithException(ex)
                        .WithNotes(
                            string.Join(
                                "\n",
                                "Failed to run DiscordCacheService._client_MessageUpdated",
                                "```",
                                $"Message Id: {newMessage.Id}",
                                $"Channel: {newMessage.Channel.Name} ({newMessage.Channel.Id})",
                                $"Guild: {guild?.Name} ({guild?.Id})",
                                $"Author: {newMessage.Author.GlobalName} ({newMessage.Author.Username}, {newMessage.Author.Id})",
                                "```"))
                        .AddSerializedAttachment("channel.json", channelJson ?? "{}")
                        .AddSerializedAttachment("message.json", msgJson ?? "{}"));
            }
            catch (Exception iex)
            {
                _log.Error(iex, "Failed to report error");
            }
        }
    }

    private async Task _client_MessagesBulkDeleted(IReadOnlyCollection<Cacheable<IMessage, ulong>> messages,
        Cacheable<IMessageChannel, ulong> channel)
    {
        foreach (var msg in messages)
        {
            await _client_MessageDeleted(msg, channel);
        }
    }
    private async Task _client_MessageDeleted(
        Cacheable<IMessage, ulong> message,
        Cacheable<IMessageChannel, ulong> channel)
    {
        try
        {
            _log.Debug($"Handling message {message.Id} in {channel.Id}");
            var data = await CacheMessageConfig.GetLatest(message.Id);
            if (data != null)
            {
                var previous = FastCloner.FastCloner.DeepClone(data);
                data.IsDeleted = true;
                data.DeletedTimestamp = DateTimeOffset.UtcNow;
                await CacheMessageConfig.Add(data);
                OnMessageChange(
                    MessageChangeType.Delete,
                    data,
                    previous);
            }
            else
            {
                _log.Debug($"Could not find message in database for {message.Id} in {channel.Id} :/");
            }
        }
        catch (Exception ex)
        {
            _log.Error(ex, $"Failed to run DiscordCacheService._client_MessageDeleted ({message.Id} in {channel.Id})");
            SentrySdk.CaptureException(ex, (scope) =>
            {
                scope.SetExtra("message", message);
                scope.SetExtra("channel", channel);
            });
            try
            {
                var msgJson = SerializeJsonSafe(message);
                var channelJson = SerializeJsonSafe(channel);
                await _err.Submit(
                    new ErrorReportBuilder()
                        .WithException(ex)
                        .WithNotes($"Failed to run DiscordCacheService._client_MessageDeleted ({message.Id} in {channel.Id})")
                        .AddSerializedAttachment("channel.json", channelJson ?? "{}")
                        .AddSerializedAttachment("message.json", msgJson ?? "{}"));
            }
            catch (Exception iex)
            {
                _log.Error(iex, "Failed to report error");
            }
        }
    }
    #endregion
}
