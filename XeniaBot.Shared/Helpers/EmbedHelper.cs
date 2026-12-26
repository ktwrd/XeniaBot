using CSharpFunctionalExtensions;
using System.Text;

namespace XeniaBot.Shared.Helpers;

public static class EmbedHelper
{
    public static bool FieldRequiresAttachment(string content)
        => FieldRequiresAttachment(content, Maybe<string>.None);
    public static bool FieldRequiresAttachment(
        string content,
        Maybe<string> codeBlock)
    {
        if (codeBlock.HasNoValue) return content.Length >= 1024;
        const string additionalContent = "```\n\n```";
        return additionalContent.Length
            + content.Length
            + (codeBlock.HasValue ? codeBlock.Value.Length : 0)
            >= 1024;
    }
}
