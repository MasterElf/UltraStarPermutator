namespace UltraStarPermutator
{
    /// <summary>
    /// Applies the project-level UltraStar metadata overrides (ARTIST, LANGUAGE, YEAR,
    /// GENRE, CREATOR, EDITION) from <see cref="ProjectModel"/> to a generated
    /// <see cref="KaraokeTextFileModel"/>. This is the single place that maps those
    /// project fields to their UltraStar tags, so generation paths do not each repeat
    /// the same six SetTag calls.
    /// </summary>
    internal static class ProjectMetadataApplier
    {
        internal static void Apply(ProjectModel? projectModel, KaraokeTextFileModel? karaokeTextFileModel)
        {
            if (projectModel == null || karaokeTextFileModel == null)
            {
                return;
            }

            // Only non-empty/non-whitespace values override the tag inherited from the
            // source song; an empty project field leaves the source file's tag untouched.
            ApplyTag(karaokeTextFileModel, Tag.ARTIST, projectModel.Artist);
            ApplyTag(karaokeTextFileModel, Tag.LANGUAGE, projectModel.Language);
            ApplyTag(karaokeTextFileModel, Tag.YEAR, projectModel.Year);
            ApplyTag(karaokeTextFileModel, Tag.GENRE, projectModel.Genre);
            ApplyTag(karaokeTextFileModel, Tag.CREATOR, projectModel.Creator);
            ApplyTag(karaokeTextFileModel, Tag.EDITION, projectModel.Edition);
        }

        private static void ApplyTag(KaraokeTextFileModel karaokeTextFileModel, Tag tag, string? value)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                karaokeTextFileModel.SetTag(tag, value);
            }
        }
    }
}
