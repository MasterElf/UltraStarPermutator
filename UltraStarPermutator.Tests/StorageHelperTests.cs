using UltraStarPermutator;

namespace UltraStarPermutator.Tests;

public class StorageHelperTests
{
    [Fact]
    public void RoundtripSavesAndLoadsProjectModel()
    {
        var project = new ProjectModel
        {
            Name = "Test Project",
            TagetFolder = @"C:\output",
            BackgroundFilePath = @"C:\bg.png",
            CoverFilePath = @"C:\cover.jpg"
        };
        var part = new PartModel { Name = "Soprano", FilePath = @"C:\soprano.txt" };
        part.AudioTracks.Add(new AudioModel { Name = "Track1", FilePath = @"C:\track1.mp3" });
        project.Parts.Add(part);

        string tempFile = Path.GetTempFileName() + ".usp";
        try
        {
            StorageHelper.SaveToFile(project, tempFile);
            ProjectModel? loaded = StorageHelper.LoadFromFile(tempFile);

            Assert.NotNull(loaded);
            Assert.Equal("Test Project", loaded.Name);
            Assert.Equal(@"C:\output", loaded.TagetFolder);
            Assert.Single(loaded.Parts);
            Assert.Equal("Soprano", loaded.Parts[0].Name);
            Assert.Single(loaded.Parts[0].AudioTracks);
            Assert.Equal("Track1", loaded.Parts[0].AudioTracks[0].Name);
        }
        finally
        {
            File.Delete(tempFile);
        }
    }
}
