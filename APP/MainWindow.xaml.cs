using Microsoft.UI;
using Microsoft.UI.Text;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Navigation;
using Microsoft.Windows.AppLifecycle;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Text;
using System.Threading.Tasks;
using Windows.ApplicationModel.Core;
using Windows.Foundation;
using Windows.Foundation.Collections;
using Windows.Storage;
using Windows.Storage.Streams;

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace APP
{
    /// <summary>
    /// An empty window that can be used on its own or navigated to within a Frame.
    /// </summary>
    public sealed partial class MainWindow : Window
    {
        private ContentWindow? newWindow = null;
        private StorageFile? shaderFile = null;

        public MainWindow()
        {
            InitializeComponent();

            this.Closed += Window_Closed;
        }


        [LibraryImport("WindowPlacement.dll", SetLastError = true)]
        static private partial byte reset_window(IntPtr window, IntPtr parent);

        [LibraryImport("WindowPlacement.dll", SetLastError = true)]
        static private partial byte place_window(IntPtr window);

        private void LaunchWindowButton_Click(object sender, RoutedEventArgs e)
        {
            if (newWindow is null)
            {
                newWindow = new ContentWindow();
            }
            else
            {
                newWindow.Close();
                newWindow = new ContentWindow();
            }
            App.renderWindow = newWindow;

            const int minWidth = 1920;
            const int minHeight = 1080;

            if (newWindow.AppWindow.Presenter is Microsoft.UI.Windowing.OverlappedPresenter presenter)
            {
                presenter.SetBorderAndTitleBar(hasBorder: false, hasTitleBar: false);
                newWindow.AppWindow.Resize(new Windows.Graphics.SizeInt32(minWidth + 16, minHeight + 17));
                //window.AppWindow.ResizeClient(new Windows.Graphics.SizeInt32(minWidth, minHeight));
                //presenter.PreferredMinimumWidth = minWidth;
                //presenter.PreferredMinimumHeight = minHeight;
                //presenter.IsResizable = false;
                //presenter.Maximize();
            }

            IntPtr HWND = WinRT.Interop.WindowNative.GetWindowHandle(App.renderWindow);
            place_window(HWND);
            newWindow.Activate();
        }

        // Todo: Fix taskbar remaining thing and research winUI3 Window memory leak resolution. 
        private void CloseWindowButton_Click(object sender, RoutedEventArgs e)
        {
            if (newWindow == null) { return; }

            IntPtr HWND = WinRT.Interop.WindowNative.GetWindowHandle(App.renderWindow);
            IntPtr AppHWND = WinRT.Interop.WindowNative.GetWindowHandle(App._window);
            reset_window(HWND, AppHWND);
            newWindow.Close();
            newWindow = null;
            App.renderWindow = null;
            GC.Collect();
        }
        private void Window_Closed(object sender, WindowEventArgs e)
        {
            if (newWindow == null) { return; }

            IntPtr HWND = WinRT.Interop.WindowNative.GetWindowHandle(App.renderWindow);
            IntPtr AppHWND = WinRT.Interop.WindowNative.GetWindowHandle(App._window);
            reset_window(HWND, AppHWND);
            newWindow.Close();
            newWindow = null;
            App.renderWindow = null;
            GC.Collect();
        }

        private async void UpdateShaderButton_Click(object sender, RoutedEventArgs e)
        {
            if (shaderFile is not null)
            {
                Encoding UTF8NoSignature = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
                textEditor.Document.GetText(TextGetOptions.UseCrlf, out string editorOutputString);
                File.WriteAllText(shaderFile.Path, editorOutputString, UTF8NoSignature);
            }
            string pixelShaderFile = Path.Combine(AppContext.BaseDirectory, "PixelShader.hlsl");
            newWindow?.SignalPixelShaderUpdate(shaderFile.Path);
        }

        private async void textEditor_Loaded(object sender, RoutedEventArgs e)
        {
            //TODO: Fix file not found on first launch
            shaderFile = (StorageFile)await StorageFile.GetFileFromPathAsync(Path.Combine(AppContext.BaseDirectory, "PixelShader.hlsl"));
            if (shaderFile is not null)
            {
                textEditor.Document.SetText(Microsoft.UI.Text.TextSetOptions.None, await FileIO.ReadTextAsync(shaderFile));
            }
        }
    }
}
