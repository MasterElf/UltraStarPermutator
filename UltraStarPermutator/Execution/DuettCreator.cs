using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace UltraStarPermutator
{
    internal class DuettCreator
    {
        internal static void Create(ProjectModel projectModel)
        {
            if (projectModel != null && Directory.Exists(projectModel.TagetFolder))
            {
                List<KaraokeTextFileModel> models = new List<KaraokeTextFileModel>();
                List<string> voiceNames = new List<string>();
                int partNbr = 1;

                foreach (PartModel? part in projectModel.Parts)
                {
                    if (part != null && part.HaveFileData()) // Använder HaveFileData
                    {
                        string fileContent = part.ReadFileData(); // Använder ReadFileData
                        KaraokeTextFileModel model = new KaraokeTextFileModel(fileContent, part.AssertTrailingSpace);
                        models.Add(model);
                        //voiceNames.Add(part.Name ?? "Unknown");
                        voiceNames.Add("P" + partNbr++);
                    }
                }

                KaraokeTextFileModel duettModel = CreateDuett(models, voiceNames);

                // Apply project-level metadata overrides (ARTIST/LANGUAGE/YEAR/GENRE/CREATOR/EDITION)
                ProjectMetadataApplier.Apply(projectModel, duettModel);

                // Write the duett model to a text file
                string textFileName = projectModel.Name + " - Duett.txt";
                string destinationTextFile = Path.Combine(projectModel.TagetFolder, textFileName);
                File.WriteAllText(destinationTextFile, duettModel.GetText());
            }
        }

        public static KaraokeTextFileModel CreateDuett(List<KaraokeTextFileModel> models, List<string> voiceNames)
        {
            if (models.Count != voiceNames.Count)
            {
                throw new ArgumentException("The number of models must match the number of voice names.");
            }

            KaraokeTextFileModel duettModel = new KaraokeTextFileModel("", false);
            StringBuilder duettBody = new StringBuilder();

            // Keep the existing policy: the duet uses the lowest valid #GAP among the voices.
            double targetGapMilliseconds = DetermineTargetGapMilliseconds(models);

            // Copy tags from the first model (this also copies #BPM, which becomes the duet's
            // target BPM below).
            foreach (KeyValuePair<Tag, string> tag in models[0].Tags)
            {
                duettModel.SetTag(tag.Key, tag.Value);
            }

            double targetBpm = ParseRequiredBpm(duettModel.Tags, "duet");

            // Update GAP tag using a stable, culture-independent representation.
            duettModel.SetTag(Tag.GAP, UltraStarNumberFormat.Format(targetGapMilliseconds));

            // Combine bodies. Each voice's beat positions are converted onto the duet's
            // GAP/BPM grid so that absolute audio time is preserved; the source models
            // themselves are not mutated.
            for (int i = 0; i < models.Count; i++)
            {
                duettBody.AppendLine($"{voiceNames[i]}:");

                double sourceGapMilliseconds = ParseRequiredGapMilliseconds(models[i].Tags, voiceNames[i]);
                double sourceBpm = ParseRequiredBpm(models[i].Tags, voiceNames[i]);

                foreach (KaraokeBodyRowModel bodyRow in models[i].BodyRows)
                {
                    // Skip 'E' rows; a single combined 'E' row is appended once at the end.
                    if (bodyRow.Components.Length >= 1 && bodyRow.Components[0] == "E")
                    {
                        continue;
                    }

                    string[] convertedComponents = ConvertRowToTargetGrid(
                        bodyRow, sourceGapMilliseconds, sourceBpm, targetGapMilliseconds, targetBpm);

                    duettBody.AppendLine(string.Join(' ', convertedComponents));
                }
            }

            // Add final 'E' row
            duettBody.AppendLine("E");

            // Set the duett body
            duettModel.SetBody(duettBody.ToString(), false);

            return duettModel;
        }

        /// <summary>
        /// Converts the beat position(s) of a single body row from the source GAP/BPM grid to
        /// the target GAP/BPM grid. Returns a new array; <paramref name="bodyRow"/> is not
        /// modified. Pitch, lyric and note-type markers are copied through unchanged.
        /// </summary>
        private static string[] ConvertRowToTargetGrid(
            KaraokeBodyRowModel bodyRow,
            double sourceGapMilliseconds,
            double sourceBpm,
            double targetGapMilliseconds,
            double targetBpm)
        {
            string[] convertedComponents = (string[])bodyRow.Components.Clone();

            switch (bodyRow.NoteType)
            {
                case NoteType.Regular:
                case NoteType.Golden:
                case NoteType.Freestyle:
                    // Layout: ":" <startBeat> <durationBeats> <pitch> <lyric>
                    if (convertedComponents.Length > 2)
                    {
                        int sourceStartBeat = int.Parse(convertedComponents[1], CultureInfo.InvariantCulture);
                        int sourceDurationBeats = int.Parse(convertedComponents[2], CultureInfo.InvariantCulture);
                        int sourceEndBeat = sourceStartBeat + sourceDurationBeats;

                        // Convert both the start and the end of the note, then derive the
                        // duration from the converted values instead of assuming duration is
                        // independent of BPM.
                        int targetStartBeat = UltraStarTimingConverter.ConvertBeatPosition(
                            sourceStartBeat, sourceGapMilliseconds, sourceBpm, targetGapMilliseconds, targetBpm);
                        int targetEndBeat = UltraStarTimingConverter.ConvertBeatPosition(
                            sourceEndBeat, sourceGapMilliseconds, sourceBpm, targetGapMilliseconds, targetBpm);

                        convertedComponents[1] = targetStartBeat.ToString(CultureInfo.InvariantCulture);
                        convertedComponents[2] = (targetEndBeat - targetStartBeat).ToString(CultureInfo.InvariantCulture);
                    }
                    break;

                case NoteType.LineBreak:
                    // Layout: "-" <beat> [<beat>...]; convert every beat position present.
                    for (int componentIndex = 1; componentIndex < convertedComponents.Length; componentIndex++)
                    {
                        int sourceBeat = int.Parse(convertedComponents[componentIndex], CultureInfo.InvariantCulture);
                        int targetBeat = UltraStarTimingConverter.ConvertBeatPosition(
                            sourceBeat, sourceGapMilliseconds, sourceBpm, targetGapMilliseconds, targetBpm);
                        convertedComponents[componentIndex] = targetBeat.ToString(CultureInfo.InvariantCulture);
                    }
                    break;

                default:
                    // Unknown row types (should not normally occur in a body) are left untouched.
                    break;
            }

            return convertedComponents;
        }

        private static double DetermineTargetGapMilliseconds(List<KaraokeTextFileModel> models)
        {
            double? lowestGapMilliseconds = null;

            foreach (KaraokeTextFileModel model in models)
            {
                if (model.Tags.TryGetValue(Tag.GAP, out string? gapValue) &&
                    UltraStarNumberFormat.TryParse(gapValue, out double gapMilliseconds))
                {
                    if (lowestGapMilliseconds == null || gapMilliseconds < lowestGapMilliseconds.Value)
                    {
                        lowestGapMilliseconds = gapMilliseconds;
                    }
                }
            }

            if (lowestGapMilliseconds == null)
            {
                throw new FormatException("None of the voices being combined into a duet have a valid #GAP value.");
            }

            return lowestGapMilliseconds.Value;
        }

        private static double ParseRequiredGapMilliseconds(Dictionary<Tag, string> tags, string voiceName)
        {
            if (!tags.TryGetValue(Tag.GAP, out string? gapValue))
            {
                throw new FormatException($"Voice '{voiceName}' has no #GAP tag; cannot synchronize its duet timing.");
            }

            return UltraStarNumberFormat.ParseRequired(gapValue, $"#GAP for voice '{voiceName}'");
        }

        private static double ParseRequiredBpm(Dictionary<Tag, string> tags, string voiceName)
        {
            if (!tags.TryGetValue(Tag.BPM, out string? bpmValue))
            {
                throw new FormatException($"Voice '{voiceName}' has no #BPM tag; cannot synchronize its duet timing.");
            }

            double bpm = UltraStarNumberFormat.ParseRequired(bpmValue, $"#BPM for voice '{voiceName}'");

            if (bpm <= 0)
            {
                throw new FormatException($"Voice '{voiceName}' has a non-positive #BPM value ('{bpmValue}'); cannot synchronize its duet timing.");
            }

            return bpm;
        }
    }
}
