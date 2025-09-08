namespace IsoZsoConverter.Model
{
    public class GameInfo
    {
        /// <summary>
        /// 
        /// </summary>
        /// <param name="name">название без расширения</param>
        public GameInfo(string name)
        {
            Name = name;
        }

        public GameInfo(string name, string process, string proportion)
        {
            Name = name;
            Process = process;
            Proportion = proportion;
        }

        public string Name { get; set; }
        public string Process { get; set; }
        public string Proportion { get; set; }
    }
}
