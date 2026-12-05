using Discord;
using Discord.Interactions;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using XeniaBot.Shared.Services;

namespace XeniaBot.Core.Services.Wrappers;

public class WeatherAPIAutocompleteHandler : AutocompleteHandler
{
    private readonly ErrorReportService _err;
    private readonly WeatherAPIService _weatherService;
    public WeatherAPIAutocompleteHandler(IServiceProvider services)
    {
        _err = services.GetRequiredService<ErrorReportService>();
        _weatherService = services.GetRequiredService<WeatherAPIService>();
    }

    public override async Task<AutocompletionResult> GenerateSuggestionsAsync(IInteractionContext context, IAutocompleteInteraction autocompleteInteraction, IParameterInfo parameter, IServiceProvider services)
    {
        var results = new List<AutocompleteResult>();
        var currentSearch = autocompleteInteraction.Data.Current.Value.ToString();
        if (string.IsNullOrWhiteSpace(currentSearch))
        {
            return AutocompletionResult.FromError(InteractionCommandError.UnmetPrecondition, "Value is required");
        }
        try
        {
            var response = await _weatherService.SearchAutocomplete(currentSearch);
            if (response.Error != null)
            {
                switch (response.Error.Code)
                {
                    case 1003:
                        return AutocompletionResult.FromError(InteractionCommandError.Unsuccessful, $"Not found ({response.Error.Code})");
                    default:
                        return AutocompletionResult.FromError(InteractionCommandError.Unsuccessful, $"{response.Error.Code}: {response.Error.Message}");
                }
            }
            if (response.Response != null)
            {
                foreach (var item in response.Response)
                {
                    results.Add(new AutocompleteResult($"{item.Name}, {item.Region}", item.Url));
                }
            }
        }
        catch(Exception ex)
        {
            await _err.Submit(
                new ErrorReportBuilder()
                    .WithException(ex));
            return AutocompletionResult.FromError(InteractionCommandError.Unsuccessful, ex.Message);
        }

        return AutocompletionResult.FromSuccess(results.Take(25));
    }
}
