using Microsoft.UI.Xaml;
using System;

namespace MacMenuBar
{
    public partial class App : Application
    {
        private DockWindow _dockWindow;

        public App()
        {
            this.InitializeComponent();
            this.UnhandledException += App_UnhandledException;
        }

        protected override void OnLaunched(LaunchActivatedEventArgs args)
        {
            _dockWindow = new DockWindow();
            _dockWindow.Activate();
        }

        private void App_UnhandledException(object sender, Microsoft.UI.Xaml.UnhandledExceptionEventArgs e)
        {
            _dockWindow?.CleanupAndExit();
        }
    }
}