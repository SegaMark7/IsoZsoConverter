using IsoZsoConverter.ViewModel;
using System.Windows;

namespace IsoZsoConverter
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            var vm = new MainWindowVM();
            vm.LoadFromArgs(e.Args);

            var window = new MainWindow
            {
                DataContext = vm
            };

            window.Show();
        }
    }

}
