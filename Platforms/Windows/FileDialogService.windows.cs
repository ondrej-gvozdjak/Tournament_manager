#if WINDOWS
using System;
using System.Threading.Tasks;
using Tournament_manager.Services;
using Windows.Storage.Pickers;
using WinRT.Interop;
using Microsoft.Maui;
using Microsoft.UI.Xaml;
using System.Collections.Generic;

namespace Tournament_manager.Services
{
    internal static class FileDialogServiceImplementation
    {
        public static async Task<string?> ShowSaveFileDialogAsync(string defaultFileName = "tournament_save.json")
        {
            var picker = new FileSavePicker();
            picker.DefaultFileExtension = ".json";
            picker.FileTypeChoices.Add("JSON", new List<string> { ".json" });

            var mauiWindow = Microsoft.Maui.Controls.Application.Current?.Windows[0].Handler.PlatformView as Microsoft.UI.Xaml.Window;
            if (mauiWindow is not null)
            {
                InitializeWithWindow.Initialize(picker, WindowNative.GetWindowHandle(mauiWindow));
            }

            var file = await picker.PickSaveFileAsync();
            return file?.Path;
        }

        public static async Task<string?> ShowOpenFileDialogAsync()
        {
            var picker = new FileOpenPicker();
            picker.FileTypeFilter.Add(".json");

            var mauiWindow = Microsoft.Maui.Controls.Application.Current?.Windows[0].Handler.PlatformView as Microsoft.UI.Xaml.Window;
            if (mauiWindow is not null)
            {
                InitializeWithWindow.Initialize(picker, WindowNative.GetWindowHandle(mauiWindow));
            }

            var file = await picker.PickSingleFileAsync();
            return file?.Path;
        }
    }
}
#endif
