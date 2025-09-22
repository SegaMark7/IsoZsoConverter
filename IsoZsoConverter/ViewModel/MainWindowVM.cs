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
        private int _curGameIndex;
        private readonly IsoToZso _convIsoToZso = new();
        private readonly ZsoToIso _convZsoToIso = new();
        private bool _isConverting = false;

        public MainWindowVM()
        {

            _convIsoToZso.ProgressChanged += IsoToZsoProgressChanged;
            _convIsoToZso.ProgressCompleted += IsoToZsoProgressCompleted;
            //convIsoToZso.ProgressCanceled += delegate (object a0, EventArgs a1)
            //{
            //    this.IsoToZsoProgressCanceled((IsoToZso)a0, a1);
            //};
            _convIsoToZso.ProgressException += IsoToZsoProgressException;
            _convZsoToIso.ProgressChanged += ZsoToIsoProgressChanged;
            _convZsoToIso.ProgressCompleted += ZsoToIsoProgressCompleted;
            _convZsoToIso.ProgressException += ZsoToIsoProgressException;
            //convZsoToIso.ProgressCanceled += this.ZsoToIsoProgressCanceled;

            GameInfos.CollectionChanged += (_, __) => ConvertCommand?.NotifyCanExecuteChanged();

            BrowseFilesCommand = new RelayCommand(BrowseFiles, () => !IsConverting);
            ClearFilesCommand = new RelayCommand(() => GameInfos.Clear(), () => !IsConverting);
            OutputPathCommand = new RelayCommand(BrowseOutDir, () => !IsConverting);
            ConvertCommand = new RelayCommand(Convert, () => !IsConverting && GameInfos.Count > 0);

            ChangeModeCommand = new RelayCommand<string>(ChangeMode);
        }

        //
        private void ZsoToIsoProgressException(object? sender, ZsoToIsoExceptionEventArgs e)
        {
            MessageBox.Show(e.Msg, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            IsConverting = false;
        }

        private void ZsoToIsoProgressCompleted(object? sender, EventArgs e)
        {
            GameInfos[_curGameIndex].Progress = "100%";

            if (++_curGameIndex < GameInfos.Count)
            {
                var outputExt = SelectedMode == ConvertMode.IsoToZso ? ".zso" : ".iso";
                var outputPath = Path.Combine(OutputDir!, GameInfos[_curGameIndex].Name + outputExt);

                if (SelectedMode == ConvertMode.IsoToZso)
                    _convIsoToZso.Run(GameInfos[_curGameIndex].Path, outputPath);
                else
                    _convZsoToIso.Run(GameInfos[_curGameIndex].Path, outputPath);
            }
            else
            {
                _curGameIndex = 0;
                MessageBox.Show("Все файлы успешно конвертированы", "Информация",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                IsConverting = false;
            }
        }

        private void ZsoToIsoProgressChanged(object? sender, ZsoDecompressionProgressEventArgs e)
        {
            GameInfos[_curGameIndex].Progress = $"{e.Percent}%";
        }

        //
        private void IsoToZsoProgressChanged(object? sender, ZsoCompressionProgressEventArgs e)
        {
            GameInfos[_curGameIndex].Progress = $"{e.Percent}%";
            GameInfos[_curGameIndex].Proportion = $"{e.Ratio}%";
        }

        private void IsoToZsoProgressCompleted(object? sender, EventArgs e)
        {
            GameInfos[_curGameIndex].Progress = "100%";

            if (++_curGameIndex < GameInfos.Count)
            {
                var outputExt = SelectedMode == ConvertMode.IsoToZso ? ".zso" : ".iso";
                var outputPath = Path.Combine(OutputDir!, GameInfos[_curGameIndex].Name + outputExt);

                if (SelectedMode == ConvertMode.IsoToZso)
                    _convIsoToZso.Run(GameInfos[_curGameIndex].Path, outputPath);
                else
                    _convZsoToIso.Run(GameInfos[_curGameIndex].Path, outputPath);
            }
            else
            {
                _curGameIndex = 0;
                MessageBox.Show("Все файлы успешно конвертированы", "Информация",
                    MessageBoxButton.OK, MessageBoxImage.Information);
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
            set
            {
                if (!IsConverting)
                {
                    SetProperty(ref _outputPath, value);
                }
            }
        }

        public bool IsConverting
        {
            get => _isConverting;
            set
            {
                if (SetProperty(ref _isConverting, value))
                {
                    Application.Current.Dispatcher.Invoke(() =>
                    {
                        ClearFilesCommand.NotifyCanExecuteChanged();
                        ConvertCommand.NotifyCanExecuteChanged();
                        BrowseFilesCommand.NotifyCanExecuteChanged();
                        OutputPathCommand.NotifyCanExecuteChanged();
                    });

                }
            }
        }

        public ObservableCollection<GameInfo> GameInfos { get; } = [];

        public RelayCommand BrowseFilesCommand { get; }
        public RelayCommand ClearFilesCommand { get; }
        public RelayCommand OutputPathCommand { get; }
        public RelayCommand ConvertCommand { get; }
        public RelayCommand<string> ChangeModeCommand { get; }

        private void ChangeMode(string? mode)
        {
            if (Enum.TryParse<ConvertMode>(mode, out var newMode))
                SelectedMode = newMode;
        }
        public void AddFiles(IEnumerable<string> filePaths)
        {
            foreach (var file in filePaths.Where(File.Exists))
            {
                GameInfos.Add(new GameInfo(Path.GetFileNameWithoutExtension(file))
                {
                    Progress = "0%",
                    Proportion = "-",
                    Path = file
                });
            }

            if (string.IsNullOrEmpty(OutputDir))
                OutputDir = Path.GetDirectoryName(filePaths.First());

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
            try
            {
                if (string.IsNullOrEmpty(OutputDir))
                    throw new Exception("Output dir is empty");

                IsConverting = true;

                var outputExt = SelectedMode == ConvertMode.IsoToZso ? ".zso" : ".iso";
                var outputPath = Path.Combine(OutputDir, GameInfos[_curGameIndex].Name + outputExt);

                if (SelectedMode == ConvertMode.IsoToZso)
                {
                    if (Path.GetExtension(GameInfos[_curGameIndex].Path) == ".zso")
                    {
                        MessageBox.Show("Файл уже является zso", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                        IsConverting = false;
                        return;
                    }
                    _convIsoToZso.Run(GameInfos[_curGameIndex].Path, outputPath);
                }
                else
                {
                    if (Path.GetExtension(GameInfos[_curGameIndex].Path) == ".iso")
                    {
                        MessageBox.Show("Файл уже является iso", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                        IsConverting = false;
                        return;
                    }
                    _convZsoToIso.Run(GameInfos[_curGameIndex].Path, outputPath);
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
            if (args?.Length > 0)
            {
                GameInfos.Clear();
                AddFiles(args);
            }
        }
    }
}
