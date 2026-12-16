namespace SampleWebApp.Infrastructure
{
    public enum HostTypes { NotSet, LocalHost, WebWiz, Azure };

    /// <summary>
    /// The "SampleWebApp" section of appsettings.json (this replaces the old Settings.settings)
    /// </summary>
    public class SampleWebAppOptions
    {
        public const string SectionName = "SampleWebApp";

        public HostTypes HostType { get; set; }

        public string DatabaseLoginPrefix { get; set; }

        /// <summary>
        /// WebWiz does not allow drop/create database
        /// </summary>
        public bool CanCreateDatabase => HostType != HostTypes.WebWiz;
    }
}
