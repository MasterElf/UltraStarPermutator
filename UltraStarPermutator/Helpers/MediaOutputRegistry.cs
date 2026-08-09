using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;

namespace UltraStarPermutator
{
    /// <summary>
    /// Deduplicates generated media (audio, cover images, generated background images, and
    /// potentially other media types such as video in the future) by content, so that
    /// identical bytes are stored only once per output folder and every UltraStar file that
    /// needs that content references the same actual output filename.
    ///
    /// Media identity is the full SHA-256 hash of the content, computed by streaming rather
    /// than by filename, source path or timestamps. A short hash prefix is only ever used to
    /// disambiguate output filenames when two different files want the same basename.
    ///
    /// One instance should be created per generation run and shared across every part/audio
    /// variant produced by that run. It holds no static state, so different runs never leak
    /// state into each other.
    /// </summary>
    internal sealed class MediaOutputRegistry
    {
        private readonly string targetFolder;

        // Full content hash (hex) -> the output filename already assigned to that content
        // during this run.
        private readonly Dictionary<string, string> hashToFileName = new();

        // Output filename (as it will appear in the target folder) -> the content hash (hex)
        // confirmed to already occupy that filename, whether written by this run or found
        // pre-existing in the target folder.
        private readonly Dictionary<string, string> fileNameToHash = new(StringComparer.OrdinalIgnoreCase);

        internal MediaOutputRegistry(string targetFolder)
        {
            if (string.IsNullOrEmpty(targetFolder))
            {
                throw new ArgumentException("Target folder must not be empty.", nameof(targetFolder));
            }

            this.targetFolder = targetFolder;
        }

        /// <summary>
        /// Registers a source file (audio, cover, ...) with the registry, copying it into the
        /// target folder only if identical content is not already present, and returns the
        /// actual output filename to use in the UltraStar tag.
        /// </summary>
        internal string AddOrReuseFile(string sourceFilePath, string preferredFileName)
        {
            if (string.IsNullOrEmpty(sourceFilePath))
            {
                throw new ArgumentException("Source file path must not be empty.", nameof(sourceFilePath));
            }

            if (string.IsNullOrEmpty(preferredFileName))
            {
                throw new ArgumentException("Preferred file name must not be empty.", nameof(preferredFileName));
            }

            string hash = ComputeFileHash(sourceFilePath);

            return AddOrReuse(hash, preferredFileName, () => File.OpenRead(sourceFilePath));
        }

        /// <summary>
        /// Registers already-in-memory content (such as a freshly rendered background PNG)
        /// with the registry and returns the actual output filename to use in the UltraStar
        /// tag. The bytes are written only if identical content is not already present.
        /// </summary>
        internal string AddOrReuseBytes(byte[] content, string preferredFileName)
        {
            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            if (string.IsNullOrEmpty(preferredFileName))
            {
                throw new ArgumentException("Preferred file name must not be empty.", nameof(preferredFileName));
            }

            string hash = ComputeContentHash(content);

            return AddOrReuse(hash, preferredFileName, () => new MemoryStream(content, writable: false));
        }

        private string AddOrReuse(string hash, string preferredFileName, Func<Stream> openContentStream)
        {
            // Already emitted during this run: reuse the filename chosen the first time.
            if (hashToFileName.TryGetValue(hash, out string? knownFileName))
            {
                return knownFileName;
            }

            string fileName = ResolveAvailableFileName(preferredFileName, hash);

            // The candidate filename may already hold identical content, either because we
            // just confirmed that while resolving it (pre-existing target file) or because the
            // source file is already located at the destination path. In that case no physical
            // write is needed.
            bool alreadyPresent = fileNameToHash.TryGetValue(fileName, out string? presentHash) && presentHash == hash;

            if (!alreadyPresent)
            {
                string destinationPath = Path.Combine(targetFolder, fileName);
                using Stream content = openContentStream();
                using FileStream destination = File.Create(destinationPath);
                content.CopyTo(destination);
            }

            hashToFileName[hash] = fileName;
            fileNameToHash[fileName] = hash;
            return fileName;
        }

        /// <summary>
        /// Finds a filename that either does not exist yet or already holds content matching
        /// <paramref name="hash"/>, starting from <paramref name="preferredFileName"/> and
        /// falling back to hash-prefixed variants when the preferred name is taken by
        /// different content. Never returns a name that would overwrite different content.
        /// </summary>
        private string ResolveAvailableFileName(string preferredFileName, string hash)
        {
            if (IsFileNameAvailableFor(preferredFileName, hash))
            {
                return preferredFileName;
            }

            string nameWithoutExtension = Path.GetFileNameWithoutExtension(preferredFileName);
            string extension = Path.GetExtension(preferredFileName);

            for (int hashPrefixLength = 6; hashPrefixLength <= hash.Length; hashPrefixLength += 6)
            {
                string candidate = $"{nameWithoutExtension}_{hash[..hashPrefixLength]}{extension}";
                if (IsFileNameAvailableFor(candidate, hash))
                {
                    return candidate;
                }
            }

            // Practically unreachable (would require the full SHA-256 hex string to already
            // be taken by different content), but resolve deterministically instead of failing.
            int suffix = 1;
            string fallback;
            do
            {
                fallback = $"{nameWithoutExtension}_{hash}_{suffix}{extension}";
                suffix++;
            } while (!IsFileNameAvailableFor(fallback, hash));

            return fallback;
        }

        /// <summary>
        /// Returns true if <paramref name="fileName"/> can safely be used for content with the
        /// given hash: either nothing occupies it yet, or whatever occupies it (in this run or
        /// already on disk) is byte-identical. As a side effect, remembers the hash of any
        /// pre-existing target file it had to inspect, so it is hashed at most once.
        /// </summary>
        private bool IsFileNameAvailableFor(string fileName, string hash)
        {
            if (fileNameToHash.TryGetValue(fileName, out string? knownHash))
            {
                return knownHash == hash;
            }

            string path = Path.Combine(targetFolder, fileName);
            if (!File.Exists(path))
            {
                return true;
            }

            string existingHash = ComputeFileHash(path);
            fileNameToHash[fileName] = existingHash;
            return existingHash == hash;
        }

        private static string ComputeFileHash(string filePath)
        {
            using FileStream stream = File.OpenRead(filePath);
            byte[] hash = SHA256.HashData(stream);
            return Convert.ToHexString(hash);
        }

        private static string ComputeContentHash(byte[] content)
        {
            byte[] hash = SHA256.HashData(content);
            return Convert.ToHexString(hash);
        }
    }
}
