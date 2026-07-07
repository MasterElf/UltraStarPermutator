using System.Runtime.ExceptionServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using UltraStarPermutator;

namespace UltraStarPermutator.Tests;

/// <summary>
/// Verifies that the style resource dictionary parses and that all GUI
/// components can be instantiated without XAML errors. Runs on dedicated
/// STA threads since WPF requires them.
/// </summary>
public class WpfResourceTests
{
    private static void RunSta(Action action)
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                failure = ex;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        if (failure != null)
        {
            ExceptionDispatchInfo.Capture(failure).Throw();
        }
    }

    private static string FindRepoFile(string relativePath)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "UltraStarPermutator.sln")))
        {
            dir = dir.Parent;
        }

        Assert.True(dir != null, "Could not locate repository root from " + AppContext.BaseDirectory);
        string path = Path.Combine(dir!.FullName, relativePath);
        Assert.True(File.Exists(path), "Missing file: " + path);
        return path;
    }

    private static ResourceDictionary LoadStylesDictionary()
    {
        string stylesPath = FindRepoFile(Path.Combine("UltraStarPermutator", "Resources", "Styles.xaml"));
        using FileStream stream = File.OpenRead(stylesPath);
        return (ResourceDictionary)XamlReader.Load(stream);
    }

    [Fact]
    public void StylesDictionaryLoadsAndContainsExpectedResources()
    {
        RunSta(() =>
        {
            ResourceDictionary styles = LoadStylesDictionary();

            foreach (string key in new[]
                     {
                         "PrimaryButton", "IconButton", "DangerIconButton",
                         "FieldLabel", "HelpText", "DragHandle",
                         "WindowBackgroundBrush", "CardBackgroundBrush", "BorderBrush"
                     })
            {
                Assert.True(styles.Contains(key), $"Resource '{key}' missing from Styles.xaml");
            }

            // Implicit styles for the common controls
            foreach (Type type in new[] { typeof(Button), typeof(TextBox), typeof(GroupBox), typeof(CheckBox), typeof(ToolTip) })
            {
                Assert.True(styles.Contains(type), $"Implicit style for {type.Name} missing from Styles.xaml");
            }
        });
    }

    [Fact]
    public void AllGuiComponentsCanBeInstantiated()
    {
        RunSta(() =>
        {
            ResourceDictionary styles = LoadStylesDictionary();

            var audioControl = new AudioControl { Resources = styles };
            audioControl.DataContext = new AudioModel { Name = "Audio" };

            var partControl = new PartControl { Resources = styles };
            partControl.DataContext = new PartModel { Name = "Part" };

            var projectControl = new ProjectControl { Resources = styles };
            projectControl.DataContext = new ProjectModel { Name = "Project" };

            Assert.NotNull(audioControl);
            Assert.NotNull(partControl);
            Assert.NotNull(projectControl);
        });
    }

    [Fact]
    public void MainWindowCanBeInstantiated()
    {
        RunSta(() =>
        {
            var window = new MainWindow();

            Assert.Equal("UltraStar Permutator", window.Title);
            Assert.IsType<ProjectModel>(window.DataContext);
        });
    }

    [Fact]
    public void ProjectControlRendersPartsAndAudioRows()
    {
        RunSta(() =>
        {
            var project = new ProjectModel { Name = "P" };
            var part = new PartModel { Name = "Part1" };
            part.AudioTracks.Add(new AudioModel { Name = "Audio1" });
            project.Parts.Add(part);

            var control = new ProjectControl
            {
                Resources = LoadStylesDictionary(),
                DataContext = project
            };

            // Force a full layout pass so the item templates (drag handle,
            // delete button, nested PartControl/AudioControl) are instantiated.
            control.Measure(new Size(1000, 800));
            control.Arrange(new Rect(0, 0, 1000, 800));
            control.UpdateLayout();

            Assert.True(control.ActualHeight > 0);
        });
    }
}
