using Discord;
using Discord.Interactions;
using XeniaBot.Core.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using XeniaBot.Shared.Services;

namespace XeniaBot.Core.Services.Wrappers;

public class GoogleTranslateAutocompleteHandler : AutocompleteHandler
{
    private readonly GoogleTranslateService _translateService;
    private readonly ErrorReportService _err;
    public GoogleTranslateAutocompleteHandler(IServiceProvider services)
    {
        _translateService = services.GetRequiredService<GoogleTranslateService>();
        _err = services.GetRequiredService<ErrorReportService>();
    }

    public override async Task<AutocompletionResult> GenerateSuggestionsAsync(IInteractionContext context, IAutocompleteInteraction autocompleteInteraction, IParameterInfo parameter, IServiceProvider services)
    {
        var results = new List<AutocompleteResult>();
        var currentSearch = autocompleteInteraction.Data.Current.Value?.ToString()?.Trim().ToLowerInvariant() ?? "";
        if (string.IsNullOrWhiteSpace(currentSearch)) currentSearch = string.Empty;
        results.Add(new AutocompleteResult("Auto", ""));
        try
        {
            var response = _translateService.GetLanguages();
            foreach (var item in response)
            {
                if (item.Code == null)
                    continue;
                var codeTrim = item.Code.Trim().ToLowerInvariant();
                var nameTrim = item.Name?.Trim()?.ToLowerInvariant() ?? codeTrim;
                if (string.IsNullOrWhiteSpace(codeTrim) || string.IsNullOrWhiteSpace(nameTrim))
                    continue;
                var codeContains = codeTrim.Contains(currentSearch);
                var nameContains = nameTrim.Contains(currentSearch);
                if (codeContains || nameContains)
                {
                    results.Add(new AutocompleteResult(item.Name, item.Code));
                }
            }
        }
        catch (Exception ex)
        {
            await _err.Submit(
                new ErrorReportBuilder()
                    .WithException(ex));
            return AutocompletionResult.FromError(InteractionCommandError.Unsuccessful, ex.Message);
        }

        return AutocompletionResult.FromSuccess(results.Take(25));
    }
}
