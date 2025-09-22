using CommunityToolkit.Mvvm.ComponentModel;

namespace IsoZsoConverter.Model
{
    public class GameInfo : ObservableObject
    {
        private string _progress;
        private string _proportion;

        /// <summary>
        /// 
        /// </summary>
        /// <param name="name">название без расширения</param>
        public GameInfo(string name)
        {
            Name = name;
        }

        public GameInfo(string name, string process, string proportion, string path)
        {
            Name = name;
            Progress = process;
            Proportion = proportion;
            Path = path;
        }


        public string Name { get; set; }
        public string Progress
        {
            get => _progress;
            set => SetProperty(ref _progress, value);
        }
        public string Proportion
        {
            get => _progress;
            set => SetProperty(ref _progress, value);
        }
        public string Path { get; set; }
    }
}
