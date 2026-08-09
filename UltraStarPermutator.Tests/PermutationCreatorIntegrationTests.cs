using SkiaSharp;
using UltraStarPermutator;

namespace UltraStarPermutator.Tests;

public class PermutationCreatorIntegrationTests : IDisposable
{
    private readonly string _sourceDir;
    private readonly string _outputDir;

    public PermutationCreatorIntegrationTests()
    {
        string root = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        _sourceDir = Path.Combine(root, "source");
        _outputDir = Path.Combine(root, "output");
        Directory.CreateDirectory(_sourceDir);
        Directory.CreateDirectory(_outputDir);
    }

    public void Dispose()
    {
        Directory.Delete(Path.GetDirectoryName(_sourceDir)!, recursive: true);
    }

    private string CreateMinimalUltraStarTxt()
    {
        string path = Path.Combine(_sourceDir, "song.txt");
        File.WriteAllText(path, """
            #TITLE:Placeholder
            #ARTIST:Artist
            #MP3:placeholder.mp3
            #BPM:120
            #GAP:1000
            : 0 5 1 Hello
            E
            """);
        return path;
    }

    private string CreateDummyMp3()
    {
        string path = Path.Combine(_sourceDir, "audio.mp3");
        File.WriteAllBytes(path, new byte[128]);
        return path;
    }

    private string CreateDummyPng(string name)
    {
        string path = Path.Combine(_sourceDir, name);
        using var bitmap = new SKBitmap(1920, 1080);
        using SKData data = bitmap.Encode(SKEncodedImageFormat.Png, 90);
        File.WriteAllBytes(path, data.ToArray());
        return path;
    }

    [Fact]
    public void Create_ProducesExpectedOutputFiles()
    {
        string txtPath = CreateMinimalUltraStarTxt();
        string mp3Path = CreateDummyMp3();
        string bgPath = CreateDummyPng("bg.png");
        string coverPath = CreateDummyPng("cover.png");

        var project = new ProjectModel
        {
            Name = "MyProject",
            TagetFolder = _outputDir,
            BackgroundFilePath = bgPath,
            CoverFilePath = coverPath
        };

        var part = new PartModel { Name = "Soprano", FilePath = txtPath };
        part.AudioTracks.Add(new AudioModel { Name = "Track1", FilePath = mp3Path });
        project.Parts.Add(part);

        PermutationCreator.Create(project);

        string expectedBase = "MyProject - Soprano - Track1";
        Assert.True(File.Exists(Path.Combine(_outputDir, expectedBase + ".txt")), ".txt missing");
        // The audio file keeps its own source basename instead of being renamed.
        Assert.True(File.Exists(Path.Combine(_outputDir, "audio.mp3")), "audio.mp3 missing");
        // The background is named after the part, independent of the audio track.
        Assert.True(File.Exists(Path.Combine(_outputDir, "MyProject - Soprano.png")), ".png missing");
        Assert.True(File.Exists(Path.Combine(_outputDir, "cover.png")), "cover missing");

        string resultTxt = File.ReadAllText(Path.Combine(_outputDir, expectedBase + ".txt"));
        Assert.Contains("#TITLE:MyProject - Soprano - Track1", resultTxt);
        Assert.Contains("#MP3:audio.mp3", resultTxt);
        Assert.Contains("#BACKGROUND:MyProject - Soprano.png", resultTxt);
        Assert.Contains("#COVER:cover.png", resultTxt);
    }
}
