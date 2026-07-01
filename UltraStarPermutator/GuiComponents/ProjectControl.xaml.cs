using Microsoft.Win32;
using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace UltraStarPermutator
{
    /// <summary>
    /// Interaction logic for ProjectControl.xaml
    /// </summary>
    public partial class ProjectControl : UserControl
    {
        public static readonly DependencyProperty SelectedPartProperty =
        DependencyProperty.Register(
            name: "SelectedPart",
            propertyType: typeof(PartModel),
            ownerType: typeof(ProjectControl),
            typeMetadata: new FrameworkPropertyMetadata(defaultValue: default));

        public PartModel SelectedPart
        {
            get => (PartModel)GetValue(SelectedPartProperty);
            set => SetValue(SelectedPartProperty, value);
        }

        public ProjectControl()
        {
            InitializeComponent();
        }

        private void AddPartButton_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            if (DataContext is ProjectModel projectModel)
            {
                projectModel.Parts.Add(new PartModel());
            }
        }

        private void DeletePartButton_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            if (DataContext is ProjectModel projectModel && SelectedPart != null)
            {
                projectModel.Parts.Remove(SelectedPart);
            }
        }

        private void SetTargetFolderButton_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            if (DataContext is ProjectModel projectModel)
            {
                OpenFolderDialog dialog = new OpenFolderDialog
                {
                    InitialDirectory = projectModel.TagetFolder ?? string.Empty
                };

                if (dialog.ShowDialog() == true)
                {
                    projectModel.TagetFolder = dialog.FolderName;
                }
            }
        }

        private void SetBackgroundFilePathButton_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            if (DataContext is ProjectModel projectModel)
            {
                // Open load dialogue
                OpenFileDialog openFileDialog = new OpenFileDialog();
                openFileDialog.Filter = "Jpeg|*.jpg|Png|*.png";
                openFileDialog.DefaultExt = "jpg";
                openFileDialog.CheckPathExists = true;
                openFileDialog.CheckFileExists = true;
                openFileDialog.InitialDirectory = Path.GetDirectoryName(projectModel.BackgroundFilePath);

                if (openFileDialog.ShowDialog() == true)
                {
                    // Load model from file
                    projectModel.BackgroundFilePath = openFileDialog.FileName;
                }
            }
        }

        private void SetCoverFilePathButton_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            if (DataContext is ProjectModel projectModel)
            {
                // Open load dialogue
                OpenFileDialog openFileDialog = new OpenFileDialog();
                openFileDialog.Filter = "Jpeg|*.jpg;*.jpeg|Png|*.png|Bitmap|*.bmp|Gif|*.gif|Tiff|*.tif;*.tiff";
                openFileDialog.DefaultExt = "jpg";
                openFileDialog.CheckPathExists = true;
                openFileDialog.CheckFileExists = true;
                openFileDialog.InitialDirectory = Path.GetDirectoryName(projectModel.CoverFilePath);

                if (openFileDialog.ShowDialog() == true)
                {
                    // Load model from file
                    projectModel.CoverFilePath = openFileDialog.FileName;
                }
            }
        }
    }
}