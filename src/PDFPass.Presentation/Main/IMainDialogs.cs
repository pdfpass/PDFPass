using System.Threading.Tasks;

namespace PDFPass.Main;

public interface IMainDialogs
{
    Task ShowErrorAsync(string message, string? statusMessage = null);
    // Returns true when the user chooses Yes.
    Task<bool> ShowWarningAsync(string message);
    Task ShowInfoAsync(string message, string? statusMessage = null);
    Task ShowSettingsAsync();
    Task<bool> ConfirmOverwriteAsync();
    Task<string?> PromptForPasswordAsync(string title, string prompt, bool allowPasswordReveal = false);
}
