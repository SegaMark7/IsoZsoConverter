using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IsoZsoConverter.Model;
using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Input;
using ZSO;

namespace IsoZsoConverter.ViewModel
{
    public enum ConvertMode
    {
        IsoToZso,
        ZsoToIso
    }

    public class MainWindowVM : ObservableObject
    {
        private ConvertMode _selectedMode = ConvertMode.IsoToZso;
        private string _outputPath;
        private IsoToZso _convIsoToZso = new();
        private ZsoToIso _convZsoToIso = new();

        public MainWindowVM()
        {

            _convIsoToZso.ProgressChanged += IsoToZsoProgressChanged;
            //this.convIsoToZso.ProgressCompleted += delegate (object a0, EventArgs a1)
            //{
            //    this.IsoToZsoProgressCompleted((IsoToZso)a0, a1);
            //};
            //this.convIsoToZso.ProgressCanceled += delegate (object a0, EventArgs a1)
            //{
            //    this.IsoToZsoProgressCanceled((IsoToZso)a0, a1);
            //};
            //this.convIsoToZso.ProgressException += this.IsoToZsoProgressException;
            //this.convZsoToIso.ProgressChanged += this.ZsoToIsoProgressChanged;
            //this.convZsoToIso.ProgressCompleted += this.ZsoToIsoProgressCompleted;
            //this.convZsoToIso.ProgressCanceled += this.ZsoToIsoProgressCanceled;
            //this.convZsoToIso.ProgressException += this.ZsoToIsoProgressException;

            BrowseFilesCommand = new RelayCommand(BrowseFiles);
            ClearFilesCommand = new RelayCommand(() => GameInfos.Clear());
            OutputPathCommand = new RelayCommand(BrowseOutDir);
            ConvertCommand = new RelayCommand(Convert);
        }

        private void IsoToZsoProgressChanged(object? sender, ZsoCompressionProgressEventArgs e)
        {
            GameInfos[0].Progress = $"{e.Percent}%";
        }

        public ConvertMode SelectedMode
        {
            get => _selectedMode;
            set => SetProperty(ref _selectedMode, value);
        }
        public string OutputPath
        {
            get => _outputPath;
            set => SetProperty(ref _outputPath, value);
        }

        public ObservableCollection<GameInfo> GameInfos { get; } = [];

        public ICommand BrowseFilesCommand { get; }
        public ICommand ClearFilesCommand { get; }
        public ICommand OutputPathCommand { get; }
        public ICommand ConvertCommand { get; }

        private void BrowseFiles()
        {
            var dialog = new OpenFileDialog
            {
                Multiselect = true,
                Filter = SelectedMode switch
                {
                    ConvertMode.IsoToZso => "ISO Files (*.iso)|*.iso",
                    ConvertMode.ZsoToIso => "ZSO Files (*.zso)|*.zso",
                    _ => "All Files (*.*)|*.*"
                }
            };

            if (dialog.ShowDialog() == true)
            {
                GameInfos.Clear();
                foreach (var filePath in dialog.FileNames)
                {
                    GameInfos.Add(new GameInfo(Path.GetFileNameWithoutExtension(filePath), "0%", "-", filePath));
                }
            }
        }

        private void BrowseOutDir()
        {
            var dialog = new OpenFolderDialog();

            if (dialog.ShowDialog() == true)
            {
                OutputPath = dialog.FolderName;
            }
        }

        private void Convert()
        {
            try
            {
                switch (SelectedMode)
                {
                    case ConvertMode.IsoToZso:
                        foreach (var game in GameInfos)
                        {
                            string outputPath = Path.Combine(OutputPath, game.Name + ".zso");
                            this._convIsoToZso.Run(game.Path, outputPath);
                        }
                        //MessageBox.Show("Все файлы успешно конвертированы", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                        break;
                    case ConvertMode.ZsoToIso:
                        foreach (var game in GameInfos)
                        {
                            string outputPath = Path.Combine(OutputPath, game.Name + ".iso");
                            this._convZsoToIso.Run(game.Path, outputPath);
                        }
                        MessageBox.Show("Все файлы успешно конвертированы", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                        break;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
