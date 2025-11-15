using Microsoft.Maui;
using Microsoft.Maui.Controls;
using System;

namespace DimiVoestalpine
{
    public partial class App : Application
    {
        public App()
        {
            InitializeComponent();
            MainPage = new LoginPage();
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            var window = base.CreateWindow(activationState);

            ConfigureWindow(window);

            return window;
        }

        private void ConfigureWindow(Window window)
        {
#if WINDOWS
            // Espera a que el handler de la ventana esté listo
            window.HandlerChanged += (sender, e) =>
            {
                IntPtr windowHandle = GetWindowHandle(window);
                if (windowHandle != IntPtr.Zero)
                {
                    MaximizeWindow(windowHandle);
                }
            };
#endif
        }

#if WINDOWS
        private IntPtr GetWindowHandle(Window window)
        {
            var platformWindow = window.Handler?.PlatformView as MauiWinUIWindow;
            return platformWindow?.WindowHandle ?? IntPtr.Zero;
        }

        private void MaximizeWindow(IntPtr windowHandle)
        {
            var windowId = Microsoft.UI.Win32Interop.GetWindowIdFromWindow(windowHandle);
            var appWindow = Microsoft.UI.Windowing.AppWindow.GetFromWindowId(windowId);
            
            if (appWindow.Presenter is Microsoft.UI.Windowing.OverlappedPresenter presenter)
            {
                presenter.Maximize();
                
                // Opcional: Configuración adicional de la ventana
                presenter.SetBorderAndTitleBar(true, true); // Cambia a false,false para bordes sin título
            }
        }
#endif
    }
}