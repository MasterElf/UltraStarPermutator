using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.ObjectModel;
using System.Xml.Serialization;

namespace UltraStarPermutator
{
    [Serializable]
    public class ProjectModel : ObservableObject
    {
        private string? name;

        public string? Name
        {
            get => name;
            set => SetProperty(ref name, value);
        }

        private string? tagetFolder;

        public string? TagetFolder
        {
            get => tagetFolder;
            set => SetProperty(ref tagetFolder, value);
        }

        private string? backgroundFilePath;

        public string? BackgroundFilePath
        {
            get => backgroundFilePath;
            set => SetProperty(ref backgroundFilePath, value);
        }

        private string? coverFilePath;

        public string? CoverFilePath
        {
            get => coverFilePath;
            set => SetProperty(ref coverFilePath, value);
        }

        public bool CreateDuets
        {
            get => createDuets;
            set => SetProperty(ref createDuets, value);
        }

        private bool createDuets;

        // Project-level UltraStar metadata overrides. Each is written to the corresponding
        // tag (#ARTIST, #LANGUAGE, #YEAR, #GENRE, #CREATOR, #EDITION) of every generated
        // song when non-empty; see ProjectMetadataApplier. #TITLE is not covered here.

        private string? artist;

        public string? Artist
        {
            get => artist;
            set => SetProperty(ref artist, value);
        }

        private string? language;

        public string? Language
        {
            get => language;
            set => SetProperty(ref language, value);
        }

        private string? year;

        public string? Year
        {
            get => year;
            set => SetProperty(ref year, value);
        }

        private string? genre;

        public string? Genre
        {
            get => genre;
            set => SetProperty(ref genre, value);
        }

        private string? creator;

        public string? Creator
        {
            get => creator;
            set => SetProperty(ref creator, value);
        }

        private string? edition;

        public string? Edition
        {
            get => edition;
            set => SetProperty(ref edition, value);
        }

        [XmlIgnore]
        public ObservableCollection<PartModel> Parts { get; private set; } = new ObservableCollection<PartModel>();

        #region Parts serialization
        public PartModel[] SerializedParts
        {
            get
            {
                var partsArray = new PartModel[Parts.Count];
                Parts.CopyTo(partsArray, 0);
                return partsArray;
            }
            set { Parts = new ObservableCollection<PartModel>(value); }
        }
        #endregion
    }
}