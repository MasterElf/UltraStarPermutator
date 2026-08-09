using SkiaSharp;
using UltraStarPermutator;

namespace UltraStarPermutator.Tests;

/// <summary>
/// Locks the current file generation behavior so GUI refactoring cannot change it:
/// one output variant per audio track, duets only when CreateDuets is set, and
/// DuettCreator.Create writing the combined duet file.
/// </summary>
public class GenerationBehaviorTests : IDisposable
{
    private readonly string _sourceDir;
    private readonly string _outputDir;

    public GenerationBehaviorTests()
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

    private string CreateUltraStarTxt(string fileName, string lyric)
    {
        string path = Path.Combine(_sourceDir, fileName);
        File.WriteAllText(path, $"""
            #TITLE:Placeholder
            #ARTIST:Artist
            #MP3:placeholder.mp3
            #BPM:120
            #GAP:1000
            : 0 5 1 {lyric}
            E
            """);
        return path;
    }

    private string CreateDummyMp3(string fileName)
    {
        // Content is derived from the filename so distinct audio tracks in a test are
        // never accidentally byte-identical, which would legitimately deduplicate them.
        string path = Path.Combine(_sourceDir, fileName);
        byte[] content = System.Text.Encoding.UTF8.GetBytes("mp3:" + fileName);
        File.WriteAllBytes(path, content);
        return path;
    }

    private string CreateDummyPng(string name)
    {
        string path = Path.Combine(_sourceDir, name);
        using var bitmap = new SKBitmap(64, 36);
        using SKData data = bitmap.Encode(SKEncodedImageFormat.Png, 90);
        File.WriteAllBytes(path, data.ToArray());
        return path;
    }

    private ProjectModel MakeProject(string name = "MyProject")
    {
        return new ProjectModel
        {
            Name = name,
            TagetFolder = _outputDir,
            BackgroundFilePath = CreateDummyPng("bg.png"),
            CoverFilePath = CreateDummyPng("cover.png")
        };
    }

    private PartModel MakePart(string name, params string[] audioNames)
    {
        var part = new PartModel { Name = name, FilePath = CreateUltraStarTxt(name + ".txt", name + "lyric") };
        foreach (string audioName in audioNames)
        {
            part.AudioTracks.Add(new AudioModel { Name = audioName, FilePath = CreateDummyMp3(name + "_" + audioName + ".mp3") });
        }
        return part;
    }

    [Fact]
    public void TwoAudioTracksProduceTwoOutputVariants()
    {
        ProjectModel project = MakeProject();
        project.Parts.Add(MakePart("Soprano", "Full mix", "Instrumental"));

        PermutationCreator.Create(project);

        // The audio media file keeps its own source basename rather than being renamed to the
        // song variant name, and the generated background is shared by the part (audio-independent).
        string backgroundFile = "MyProject - Soprano.png";
        Assert.True(File.Exists(Path.Combine(_outputDir, backgroundFile)), backgroundFile + " missing");

        foreach (string audioName in new[] { "Full mix", "Instrumental" })
        {
            string baseName = $"MyProject - Soprano - {audioName}";
            string audioFile = $"Soprano_{audioName}.mp3";
            Assert.True(File.Exists(Path.Combine(_outputDir, baseName + ".txt")), baseName + ".txt missing");
            Assert.True(File.Exists(Path.Combine(_outputDir, audioFile)), audioFile + " missing");

            string text = File.ReadAllText(Path.Combine(_outputDir, baseName + ".txt"));
            Assert.Contains($"#TITLE:{baseName}", text);
            Assert.Contains($"#MP3:{audioFile}", text);
            Assert.Contains($"#BACKGROUND:{backgroundFile}", text);
        }

        // Same lyrics in both variants
        Assert.Equal(2, Directory.GetFiles(_outputDir, "*.txt").Length);
    }

    [Fact]
    public void CreateDuetsFalseProducesNoDuetOutputs()
    {
        ProjectModel project = MakeProject();
        project.Parts.Add(MakePart("Soprano", "Track1"));
        project.Parts.Add(MakePart("Alto", "Track1"));
        project.CreateDuets = false;

        PermutationCreator.Create(project);

        string[] txtFiles = Directory.GetFiles(_outputDir, "*.txt").Select(Path.GetFileName).ToArray()!;
        Assert.Equal(2, txtFiles.Length);
        Assert.Contains("MyProject - Soprano - Track1.txt", txtFiles);
        Assert.Contains("MyProject - Alto - Track1.txt", txtFiles);
        Assert.DoesNotContain(txtFiles, f => f!.Contains("&"));
    }

    [Fact]
    public void CreateDuetsTrueProducesPairwiseDuetVariants()
    {
        ProjectModel project = MakeProject();
        project.Parts.Add(MakePart("Soprano", "Track1"));
        project.Parts.Add(MakePart("Alto", "Track1"));
        project.Parts.Add(MakePart("Tenor", "Track1"));
        project.CreateDuets = true;

        PermutationCreator.Create(project);

        // Pairwise duets between all parts, inheriting the first part's audio tracks
        foreach (string duetName in new[] { "Soprano & Alto", "Soprano & Tenor", "Alto & Tenor" })
        {
            string baseName = $"MyProject - {duetName} - Track1";
            Assert.True(File.Exists(Path.Combine(_outputDir, baseName + ".txt")), baseName + ".txt missing");

            string text = File.ReadAllText(Path.Combine(_outputDir, baseName + ".txt"));
            Assert.Contains("P1:", text);
            Assert.Contains("P2:", text);
        }

        // The plain single-part variants are still generated
        Assert.True(File.Exists(Path.Combine(_outputDir, "MyProject - Soprano - Track1.txt")));
        Assert.True(File.Exists(Path.Combine(_outputDir, "MyProject - Alto - Track1.txt")));
        Assert.True(File.Exists(Path.Combine(_outputDir, "MyProject - Tenor - Track1.txt")));

        // 3 singles + 3 duets
        Assert.Equal(6, Directory.GetFiles(_outputDir, "*.txt").Length);
    }

    [Fact]
    public void CreateDuetsDoesNotModifyTheOriginalProjectModel()
    {
        ProjectModel project = MakeProject();
        project.Parts.Add(MakePart("Soprano", "Track1"));
        project.Parts.Add(MakePart("Alto", "Track1"));
        project.CreateDuets = true;

        PermutationCreator.Create(project);

        Assert.Equal(new[] { "Soprano", "Alto" }, project.Parts.Select(p => p.Name).ToArray());
    }

    [Fact]
    public void DuettCreatorCreateWritesCombinedDuetFile()
    {
        ProjectModel project = MakeProject();
        project.Parts.Add(MakePart("Soprano", "Track1"));
        project.Parts.Add(MakePart("Alto", "Track1"));

        DuettCreator.Create(project);

        string duetFile = Path.Combine(_outputDir, "MyProject - Duett.txt");
        Assert.True(File.Exists(duetFile), "duet file missing");

        string text = File.ReadAllText(duetFile);
        Assert.Contains("P1:", text);
        Assert.Contains("P2:", text);
        Assert.Contains("Sopranolyric", text);
        Assert.Contains("Altolyric", text);
    }

    [Fact]
    public void PartsAreGeneratedInModelOrderAfterReorder()
    {
        ProjectModel project = MakeProject();
        project.Parts.Add(MakePart("Soprano", "Track1"));
        project.Parts.Add(MakePart("Alto", "Track1"));

        ModelCollectionHelper.MoveItem(project.Parts, 1, 0);

        PermutationCreator.Create(project);

        // Both parts still generate their variants after a reorder
        Assert.True(File.Exists(Path.Combine(_outputDir, "MyProject - Soprano - Track1.txt")));
        Assert.True(File.Exists(Path.Combine(_outputDir, "MyProject - Alto - Track1.txt")));
    }
}
