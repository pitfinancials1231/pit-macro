// FILE: App.xaml.cs
using System.Windows;
using pit_macro.Services;

namespace pit_macro
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // Kick off polite background warm-up (TE/FRED/WB)
            var fetcher = new DataFetcher();
            StartupLoader.StartWarmLoad(fetcher);   // <- this is what triggers progress + cache
        }
    }
}
