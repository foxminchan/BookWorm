using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Options;

namespace BookWorm.Chat.Infrastructure;

[OptionsValidator]
internal sealed partial class ChatHarnessOptions : IValidateOptions<ChatHarnessOptions>
{
    internal const string ConfigurationSection = "Chat:Harness";

    [ValidateObjectMembers]
    public FileMemoryOptions FileMemory { get; set; } = new();

    [ValidateObjectMembers]
    public FoundryMemoryOptions FoundryMemory { get; set; } = new();

    [ValidateObjectMembers]
    public LoopOptions Loop { get; init; } = new();

    public sealed class FileMemoryOptions
    {
        [Required(ErrorMessage = "File memory root path is required.")]
        public string Root { get; set; } = Path.Combine(AppContext.BaseDirectory, "agent-files");
    }

    public sealed class FoundryMemoryOptions
    {
        [Required(ErrorMessage = "Foundry memory store name is required.")]
        public string StoreName { get; set; } = "bookworm-book-agent-session-memories";
    }

    public sealed class LoopOptions
    {
        [Range(1, int.MaxValue, ErrorMessage = "Loop max iterations must be greater than zero.")]
        public int MaxIterations { get; init; } = 5;
    }
}
