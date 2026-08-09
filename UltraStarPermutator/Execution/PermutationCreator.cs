using SkiaSharp;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace UltraStarPermutator
{
    internal static class PermutationCreator
    {
        internal static void Create(ProjectModel? projectModel)
        {
            if (projectModel != null && Directory.Exists(projectModel.TagetFolder))
            {
                ProjectModel? modelToPermutate = projectModel;

                if (projectModel.CreateDuets)
                {
                    // Clone source to modelToPermutate
                    modelToPermutate = Serializer.DeepCopyWithXml(projectModel) ?? projectModel;

                    // Create duettes in modelToPermutate
                    CreateDuets(projectModel, modelToPermutate);
                }

                // One registry per generation run: identical media content produced for any
                // part/audio variant in this run is stored once and reused by every generated
                // UltraStar file that needs it.
                var mediaRegistry = new MediaOutputRegistry(projectModel.TagetFolder!);

                foreach (PartModel? part in modelToPermutate.Parts)
                {
                    if (part != null && part.HaveFileData()) // Använder HaveFileData
                    {
                        CreatePartPermutation(part, modelToPermutate, mediaRegistry);
                    }
                }
            }
        }

        private static void CreatePartPermutation(PartModel part, ProjectModel? projectModel, MediaOutputRegistry mediaRegistry)
        {
            if (part != null && part.HaveFileData() && projectModel != null &&
                Directory.Exists(projectModel.TagetFolder) &&
                !string.IsNullOrEmpty(projectModel.Name)) // Använder HaveFileData
            {
                string fileContent = part.ReadFileData(); // Använder ReadFileData
                KaraokeTextFileModel karaokeTextFileModel =
                    new KaraokeTextFileModel(fileContent, part.AssertTrailingSpace);

                // Apply project-level metadata overrides once; TITLE/MP3 are still set per
                // audio variant below and are not affected by this.
                ProjectMetadataApplier.Apply(projectModel, karaokeTextFileModel);

                // Background and cover do not depend on the audio track, so resolve them once
                // per part rather than once per audio variant.
                string topText = part.Name ?? "Unknown";
                string bottomText = "";
                if (part.TemporaryDuetNames?.Count >= 2)
                {
                    topText = part.TemporaryDuetNames[0];
                    bottomText = part.TemporaryDuetNames[1];
                }

                AddTextAndSaveImage(mediaRegistry, projectModel.Name + " - " + part.Name + ".png",
                    karaokeTextFileModel, projectModel.BackgroundFilePath, Tag.BACKGROUND, 1920.0 / 1080, topText, bottomText);

                CopyAndReferenceFile(mediaRegistry, Path.GetFileName(projectModel.CoverFilePath),
                    karaokeTextFileModel, projectModel.CoverFilePath, Tag.COVER);

                foreach (var audio in part.AudioTracks)
                {
                    if (!string.IsNullOrEmpty(audio.FilePath))
                    {
                        // Set correct title
                        karaokeTextFileModel.SetTag(Tag.TITLE,
                            projectModel.Name + " - " + part.Name + " - " + audio.Name);

                        // Set correct MP3 file name in text file. The physical audio file keeps
                        // its original source basename (via the media registry) instead of being
                        // renamed to the generated song variant name.
                        CopyAndReferenceFile(mediaRegistry, Path.GetFileName(audio.FilePath),
                            karaokeTextFileModel, audio.FilePath, Tag.MP3);

                        // Write text file
                        string textFileName = projectModel.Name + " - " + part.Name + " - " + audio.Name + ".txt";
                        string destinationTextFile = Path.Combine(projectModel.TagetFolder, textFileName);
                        File.WriteAllText(destinationTextFile, karaokeTextFileModel.GetText());
                    }
                }
            }
        }

        private static void CreateDuets(ProjectModel? source, ProjectModel? destination)
        {
            if (source == null || destination == null) return;
            var partModels = source.Parts.ToArray();

            for (int i = 0; i < partModels.Length; i++)
            {
                for (int j = i + 1; j < partModels.Length; j++)
                {
                    PartModel part1 = partModels[i];
                    PartModel part2 = partModels[j];

                    if (part1.HaveFileData() && part2.HaveFileData())
                    {
                        // Read file data into KaraokeTextFileModels
                        KaraokeTextFileModel model1 =
                            new KaraokeTextFileModel(part1.ReadFileData(), part1.AssertTrailingSpace);
                        KaraokeTextFileModel model2 =
                            new KaraokeTextFileModel(part2.ReadFileData(), part2.AssertTrailingSpace);

                        // Create the duet model
                        List<KaraokeTextFileModel> models = new List<KaraokeTextFileModel> { model1, model2 };
                        //List<string> voiceNames = new List<string> { part1.Name ?? "Unknown", part2.Name ?? "Unknown" };
                        List<string> voiceNames = new List<string> { "P1", "P2" };
                        KaraokeTextFileModel duetModel = DuettCreator.CreateDuett(models, voiceNames);

                        // Serialize the duet model to a string
                        string duetText = duetModel.GetText();

                        // Convert the string to a MemoryStream
                        MemoryStream duetStream = new MemoryStream(Encoding.UTF8.GetBytes(duetText));

                        // Create a new PartModel for the duet
                        PartModel duetPart = new PartModel
                        {
                            Name = part1.Name + " & " + part2.Name,
                            FileData = duetStream,
                            TemporaryDuetNames = new List<string> { part1.Name ?? "P1", part2.Name ?? "P2" }
                        };

                        // Copy AudioTracks from part1 to duetPart
                        foreach (var audioTrack in part1.AudioTracks)
                        {
                            duetPart.AudioTracks.Add(audioTrack);
                        }

                        // Add the new PartModel to the destination ProjectModel
                        destination?.Parts.Add(duetPart);
                    }
                }
            }
        }

        private static void CopyAndReferenceFile(MediaOutputRegistry mediaRegistry, string? preferredFileName,
            KaraokeTextFileModel karaokeTextFileModel, string? sourceFilePath, Tag tag)
        {
            if (mediaRegistry == null ||
                karaokeTextFileModel == null ||
                string.IsNullOrEmpty(preferredFileName) ||
                string.IsNullOrEmpty(sourceFilePath) ||
                !File.Exists(sourceFilePath))
            {
                return;
            }

            // Resolve the actual filename first (the registry may reuse or rename it to avoid
            // a collision) and only then point the tag at it, so a tag never references media
            // that was not actually created or reused successfully.
            string actualFileName = mediaRegistry.AddOrReuseFile(sourceFilePath, preferredFileName);
            karaokeTextFileModel.SetTag(tag, actualFileName);
        }

        private static void AddTextAndSaveImage(MediaOutputRegistry mediaRegistry, string? preferredFileName,
            KaraokeTextFileModel karaokeTextFileModel, string? sourceFilePath, Tag tag, double aspectRatio,
            string topLeftText, string bottomCenterText)
        {
            if (mediaRegistry == null ||
                karaokeTextFileModel == null ||
                string.IsNullOrEmpty(preferredFileName) ||
                string.IsNullOrEmpty(sourceFilePath) ||
                !File.Exists(sourceFilePath))
            {
                return;
            }

            using SKBitmap? srcBitmap = SKBitmap.Decode(sourceFilePath);
            if (srcBitmap == null) return;

            int newWidth = srcBitmap.Width;
            int newHeight = (int)(newWidth / aspectRatio);

            if (newHeight > srcBitmap.Height)
            {
                newHeight = srcBitmap.Height;
                newWidth = (int)(newHeight * aspectRatio);
            }

            SKRectI cropRect = new SKRectI(
                (srcBitmap.Width - newWidth) / 2,
                (srcBitmap.Height - newHeight) / 2,
                (srcBitmap.Width - newWidth) / 2 + newWidth,
                (srcBitmap.Height - newHeight) / 2 + newHeight);

            using SKBitmap croppedBitmap = new SKBitmap(cropRect.Width, cropRect.Height);
            srcBitmap.ExtractSubset(croppedBitmap, cropRect);

            using SKFont font = new SKFont(SKTypeface.Default, 240);
            using SKPaint bluePaint = new SKPaint { Color = new SKColor(1, 174, 234, 255), IsAntialias = true, Style = SKPaintStyle.Fill };
            using SKPaint redPaint = new SKPaint { Color = new SKColor(232, 2, 2, 255), IsAntialias = true, Style = SKPaintStyle.Fill };
            using SKPaint outlinePaint = new SKPaint { Color = SKColors.Black, IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 4 };
            using SKPaint shadowPaint = new SKPaint { Color = new SKColor(0, 0, 0, 128), IsAntialias = true, Style = SKPaintStyle.Fill };

            float xPos = croppedBitmap.Width * 0.84f;
            float yTopText = croppedBitmap.Height * 0.23f;
            float yBottomText = croppedBitmap.Height * 0.52f;
            float yShadowOffset = 20;
            float xShadowOffset = 10;

            // Right-align by subtracting measured text width from xPos
            float topX = xPos - font.MeasureText(topLeftText);
            float bottomX = xPos - font.MeasureText(bottomCenterText);

            using (SKCanvas canvas = new SKCanvas(croppedBitmap))
            {
                DrawTextWithEffects(canvas, topLeftText, topX, yTopText, xShadowOffset, yShadowOffset, font, bluePaint, outlinePaint, shadowPaint);
                DrawTextWithEffects(canvas, bottomCenterText, bottomX, yBottomText, xShadowOffset, yShadowOffset, font, redPaint, outlinePaint, shadowPaint);
            }

            // Encode the final rendered image first, then hand the bytes to the shared media
            // registry: two renders with identical final pixels (e.g. the same part rendered
            // for two different audio tracks) are deduplicated by their encoded content, while
            // two different overlays over the same source background are correctly kept apart.
            using SKData encodedData = croppedBitmap.Encode(SKEncodedImageFormat.Png, 100);
            string actualFileName = mediaRegistry.AddOrReuseBytes(encodedData.ToArray(), preferredFileName);
            karaokeTextFileModel.SetTag(tag, actualFileName);
        }

        private static void DrawTextWithEffects(SKCanvas canvas, string text, float x, float y, float shadowX, float shadowY, SKFont font, SKPaint fillPaint, SKPaint outlinePaint, SKPaint shadowPaint)
        {
            using SKTextBlob? blob = SKTextBlob.Create(text, font);
            if (blob == null) return;
            canvas.DrawText(blob, x + shadowX, y + shadowY, shadowPaint);
            canvas.DrawText(blob, x, y, outlinePaint);
            canvas.DrawText(blob, x, y, fillPaint);
        }
    }
}
