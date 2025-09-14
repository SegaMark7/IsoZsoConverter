using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IsoZsoConverter.Model;
using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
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
        private string? _outputPath;
        private int _curGameIndex = 0;
        private IsoToZso _convIsoToZso = new();
        private ZsoToIso _convZsoToIso = new();
        private bool _isFormUnlock = true;
        private bool _isConverting = false;

        public MainWindowVM()
        {

            _convIsoToZso.ProgressChanged += IsoToZsoProgressChanged;
            _convIsoToZso.ProgressCompleted += IsoToZsoProgressCompleted;
            //this.convIsoToZso.ProgressCanceled += delegate (object a0, EventArgs a1)
            //{
            //    this.IsoToZsoProgressCanceled((IsoToZso)a0, a1);
            //};
            _convIsoToZso.ProgressException += IsoToZsoProgressException;
            //this.convZsoToIso.ProgressChanged += this.ZsoToIsoProgressChanged;
            //this.convZsoToIso.ProgressCompleted += this.ZsoToIsoProgressCompleted;
            //this.convZsoToIso.ProgressCanceled += this.ZsoToIsoProgressCanceled;
            //this.convZsoToIso.ProgressException += this.ZsoToIsoProgressException;

            BrowseFilesCommand = new RelayCommand(BrowseFiles, () => IsFormUnlock);
            ClearFilesCommand = new RelayCommand(() => GameInfos.Clear());
            OutputPathCommand = new RelayCommand(BrowseOutDir, () => IsFormUnlock);
            ConvertCommand = new RelayCommand(Convert, () => IsFormUnlock && GameInfos.Count > 0);
        }


        private void IsoToZsoProgressChanged(object? sender, ZsoCompressionProgressEventArgs e)
        {
            GameInfos[_curGameIndex].Progress = $"{e.Percent}%";
        }

        private void IsoToZsoProgressCompleted(object? sender, EventArgs e)
        {
            GameInfos[_curGameIndex].Progress = "100%";

            ++_curGameIndex;
            if (_curGameIndex < GameInfos.Count)
            {
                string outputPath;
                switch (SelectedMode)
                {
                    case ConvertMode.IsoToZso:
                        outputPath = Path.Combine(OutputDir, GameInfos[_curGameIndex].Name + ".zso");
                        this._convIsoToZso.Run(GameInfos[_curGameIndex].Path, outputPath);
                        break;
                    case ConvertMode.ZsoToIso:
                        outputPath = Path.Combine(OutputDir, GameInfos[_curGameIndex].Name + ".iso");
                        this._convZsoToIso.Run(GameInfos[_curGameIndex].Path, outputPath);
                        break;
                }
            }
            else
            {
                _curGameIndex = 0;
                MessageBox.Show("Все файлы успешно конвертированы", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                IsFormUnlock = true;
                IsConverting = false;
            }
        }

        private void IsoToZsoProgressException(object? sender, IsoToZsoExceptionEventArgs e)
        {
            MessageBox.Show(e.Msg, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            IsConverting = false;
        }

        public ConvertMode SelectedMode
        {
            get => _selectedMode;
            set => SetProperty(ref _selectedMode, value);
        }
        public string? OutputDir
        {
            get => _outputPath;
            set => SetProperty(ref _outputPath, value);
        }
        public bool IsFormUnlock
        {
            get => _isFormUnlock;
            set => SetProperty(ref _isFormUnlock, value);
        }
        public bool IsConverting
        {
            get => _isConverting;
            set => SetProperty(ref _isConverting, value);
        }

        public ObservableCollection<GameInfo> GameInfos { get; } = [];

        public RelayCommand BrowseFilesCommand { get; }
        public RelayCommand ClearFilesCommand { get; }
        public RelayCommand OutputPathCommand { get; }
        public RelayCommand ConvertCommand { get; }

        public void AddFiles(IEnumerable<string> filePaths)
        {
            foreach (var file in filePaths)
            {
                if (!File.Exists(file))
                    continue;

                GameInfos.Add(new GameInfo(Path.GetFileNameWithoutExtension(file))
                {
                    Progress = "0%",
                    Proportion = "-",
                    Path = file
                });
            }
            if (string.IsNullOrEmpty(OutputDir))
            {
                OutputDir = Path.GetDirectoryName(filePaths.First());
            }
            ConvertCommand?.NotifyCanExecuteChanged();
        }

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
                AddFiles(dialog.FileNames);
            }
        }

        private void BrowseOutDir()
        {
            var dialog = new OpenFolderDialog();

            if (dialog.ShowDialog() == true)
            {
                OutputDir = dialog.FolderName;
            }
        }

        private void Convert()
        {
            IsConverting = true;
            try
            {
                string outputPath;
                switch (SelectedMode)
                {
                    case ConvertMode.IsoToZso:
                        outputPath = Path.Combine(OutputDir, GameInfos[_curGameIndex].Name + ".zso");
                        this._convIsoToZso.Run(GameInfos[_curGameIndex].Path, outputPath);
                        IsFormUnlock = false;
                        break;
                    case ConvertMode.ZsoToIso:
                        outputPath = Path.Combine(OutputDir, GameInfos[_curGameIndex].Name + ".iso");
                        this._convZsoToIso.Run(GameInfos[_curGameIndex].Path, outputPath);
                        IsFormUnlock = false;
                        break;
                    default:
                        throw new NotImplementedException("Unknown convert mode");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                IsConverting = false;
            }
        }

        public void LoadFromArgs(string[] args)
        {
            if (args == null || args.Length == 0)
                return;

            GameInfos.Clear();
            AddFiles(args);
        }
    }
}
