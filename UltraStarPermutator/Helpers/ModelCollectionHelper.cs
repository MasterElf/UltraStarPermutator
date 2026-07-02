using System.Collections;

namespace UltraStarPermutator
{
    /// <summary>
    /// Small, testable collection mutations used by the GUI (per-row delete and
    /// drag-and-drop reorder). Operates on the underlying model collections so
    /// that changes survive save/load.
    /// </summary>
    internal static class ModelCollectionHelper
    {
        /// <summary>
        /// Moves the item at <paramref name="oldIndex"/> to <paramref name="newIndex"/>.
        /// Returns false (without mutating) for null lists, out-of-range indices or a no-op move.
        /// </summary>
        internal static bool MoveItem(IList? list, int oldIndex, int newIndex)
        {
            if (list == null ||
                oldIndex < 0 || oldIndex >= list.Count ||
                newIndex < 0 || newIndex >= list.Count ||
                oldIndex == newIndex)
            {
                return false;
            }

            // Prefer ObservableCollection<T>.Move so WPF gets a single Move notification
            var moveMethod = list.GetType().GetMethod("Move", new[] { typeof(int), typeof(int) });
            if (moveMethod != null)
            {
                moveMethod.Invoke(list, new object[] { oldIndex, newIndex });
            }
            else
            {
                object? item = list[oldIndex];
                list.RemoveAt(oldIndex);
                list.Insert(newIndex, item);
            }

            return true;
        }

        /// <summary>
        /// Removes the given item from the list. Returns false (without mutating)
        /// if the list is null, the item is null or the item is not in the list.
        /// </summary>
        internal static bool RemoveItem(IList? list, object? item)
        {
            if (list == null || item == null || !list.Contains(item))
            {
                return false;
            }

            list.Remove(item);
            return true;
        }
    }
}
