using Discord;
using Discord.Interactions;
using JetBrains.Annotations;
using NLog;
using System;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using XeniaBot.Core.Helpers;
using XeniaBot.MongoData.Models;
using XeniaBot.Shared;
using XeniaBot.Shared.Services;

namespace XeniaBot.Core.Modules;

[Group("randomanimal", "Random Animal Pic")]
public class RandomAnimalModule(ErrorReportService err) : InteractionModuleBase
{
    private static readonly Logger Log = LogManager.GetLogger("Xenia.Interaction." + nameof(RandomAnimalModule));
    [SlashCommand("fox", "Get a random image of a fox")]
    [RegisterDBLCommand]
    [UsedImplicitly]
    public async Task Fox()
    {
        await Boilerplate("fox");
    }
    [SlashCommand("yeen", "Get a random image of a yeen")]
    [RegisterDBLCommand]
    [UsedImplicitly]
    public async Task Yeen()
    {
        await Boilerplate("yeen");
    }
    [SlashCommand("dog", "Get a random image of a dog")]
    [RegisterDBLCommand]
    [UsedImplicitly]
    public async Task Dog()
    {
        await Boilerplate("dog");
    }

    public async Task Boilerplate(string animalType)
    {
        var url = $"https://api.tinyfox.dev/img?animal={animalType}";
        var jsonUrl = url + "&json";
        try
        {
            var response = new HttpClient().GetAsync(jsonUrl).Result;

            if (response.StatusCode != System.Net.HttpStatusCode.OK)
            {
                var content = response.Content.ReadAsStringAsync().Result;
                var substr = content.Substring(0, Math.Min(content.Length, 900));
                await Context.Interaction.RespondAsync(embed: new EmbedBuilder()
                {
                    Color = Color.Red,
                    Description = $"Failed to fetch image\n```\n{substr}\n```"
                }.Build());
                return;
            };
            var stringContent = response.Content.ReadAsStringAsync().Result;
            var deserialized = JsonSerializer.Deserialize<TinyFoxImageModel>(stringContent, Program.SerializerOptions);

            if (deserialized == null)
                throw new InvalidOperationException("Deserialized content to null: " + stringContent);
            
            await Context.Interaction.RespondAsync(embed: new EmbedBuilder()
            {
                Title = "Random Animal",
                Color = new Color(255, 255, 255),
                ImageUrl = deserialized.ImageLocation,
                Footer = new EmbedFooterBuilder()
                {
                    Text = url
                }
            }.Build());
        }
        catch (Exception exception)
        {
            Log.Error(exception, "Failed to fetch data from URL " + url);
            await Context.Interaction.RespondAsync($"A fatal error occoured. The developers have been notified\n```\n{exception.Message}\n```");
            await err.Submit(
                new ErrorReportBuilder()
                    .WithException(exception)
                    .WithContext(Context));
        }
    }
}
