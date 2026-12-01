using System;
using System.Threading.Tasks;

namespace Tournament_manager.Services
{
    public static class FileDialogService
    {
        public static Task<string?> ShowSaveFileDialogAsync(string defaultFileName = "tournament_save.json")
        {
#if WINDOWS
            return FileDialogServiceImplementation.ShowSaveFileDialogAsync(defaultFileName);
#else
            return Task.FromResult<string?>(null);
#endif
        }

        public static Task<string?> ShowOpenFileDialogAsync()
        {
#if WINDOWS
            return FileDialogServiceImplementation.ShowOpenFileDialogAsync();
#else
            return Task.FromResult<string?>(null);
#endif
        }
    }
}
