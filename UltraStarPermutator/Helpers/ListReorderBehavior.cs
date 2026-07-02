using System.Collections;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace UltraStarPermutator
{
    /// <summary>
    /// Attached behavior that enables drag-and-drop reordering of items in an
    /// <see cref="ItemsControl"/>. Set <c>IsReorderTarget</c> on the list and
    /// <c>IsDragHandle</c> on an element inside the item template. The reorder
    /// mutates the underlying ItemsSource (via <see cref="ModelCollectionHelper"/>),
    /// so the new order is what gets serialized. Items can only be reordered
    /// within the list they came from.
    /// </summary>
    internal static class ListReorderBehavior
    {
        private sealed class ReorderPayload
        {
            public ReorderPayload(IList sourceList, object item)
            {
                SourceList = sourceList;
                Item = item;
            }

            public IList SourceList { get; }
            public object Item { get; }
        }

        #region IsDragHandle attached property

        public static readonly DependencyProperty IsDragHandleProperty =
            DependencyProperty.RegisterAttached(
                "IsDragHandle",
                typeof(bool),
                typeof(ListReorderBehavior),
                new PropertyMetadata(false, OnIsDragHandleChanged));

        public static bool GetIsDragHandle(DependencyObject obj) => (bool)obj.GetValue(IsDragHandleProperty);
        public static void SetIsDragHandle(DependencyObject obj, bool value) => obj.SetValue(IsDragHandleProperty, value);

        private static readonly DependencyProperty DragStartPointProperty =
            DependencyProperty.RegisterAttached(
                "DragStartPoint",
                typeof(Point?),
                typeof(ListReorderBehavior),
                new PropertyMetadata(null));

        private static void OnIsDragHandleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is not FrameworkElement element)
            {
                return;
            }

            if ((bool)e.NewValue)
            {
                element.PreviewMouseLeftButtonDown += Handle_PreviewMouseLeftButtonDown;
                element.PreviewMouseMove += Handle_PreviewMouseMove;
                element.PreviewMouseLeftButtonUp += Handle_PreviewMouseLeftButtonUp;
            }
            else
            {
                element.PreviewMouseLeftButtonDown -= Handle_PreviewMouseLeftButtonDown;
                element.PreviewMouseMove -= Handle_PreviewMouseMove;
                element.PreviewMouseLeftButtonUp -= Handle_PreviewMouseLeftButtonUp;
            }
        }

        private static void Handle_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is FrameworkElement element)
            {
                element.SetValue(DragStartPointProperty, e.GetPosition(null));
            }
        }

        private static void Handle_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (sender is FrameworkElement element)
            {
                element.SetValue(DragStartPointProperty, null);
            }
        }

        private static void Handle_PreviewMouseMove(object sender, MouseEventArgs e)
        {
            if (sender is not FrameworkElement element ||
                e.LeftButton != MouseButtonState.Pressed ||
                element.GetValue(DragStartPointProperty) is not Point startPoint)
            {
                return;
            }

            Point currentPoint = e.GetPosition(null);
            if (Math.Abs(currentPoint.X - startPoint.X) < SystemParameters.MinimumHorizontalDragDistance &&
                Math.Abs(currentPoint.Y - startPoint.Y) < SystemParameters.MinimumVerticalDragDistance)
            {
                return;
            }

            element.SetValue(DragStartPointProperty, null);

            ItemsControl? itemsControl = FindAncestorReorderTarget(element);
            object? item = element.DataContext;

            if (itemsControl?.ItemsSource is IList list && item != null && list.Contains(item))
            {
                var payload = new ReorderPayload(list, item);
                DragDrop.DoDragDrop(element, new DataObject(typeof(ReorderPayload), payload), DragDropEffects.Move);
            }
        }

        private static ItemsControl? FindAncestorReorderTarget(DependencyObject start)
        {
            DependencyObject? current = start;
            while (current != null)
            {
                if (current is ItemsControl itemsControl && GetIsReorderTarget(itemsControl))
                {
                    return itemsControl;
                }

                current = VisualTreeHelper.GetParent(current);
            }

            return null;
        }

        #endregion

        #region IsReorderTarget attached property

        public static readonly DependencyProperty IsReorderTargetProperty =
            DependencyProperty.RegisterAttached(
                "IsReorderTarget",
                typeof(bool),
                typeof(ListReorderBehavior),
                new PropertyMetadata(false, OnIsReorderTargetChanged));

        public static bool GetIsReorderTarget(DependencyObject obj) => (bool)obj.GetValue(IsReorderTargetProperty);
        public static void SetIsReorderTarget(DependencyObject obj, bool value) => obj.SetValue(IsReorderTargetProperty, value);

        private static void OnIsReorderTargetChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is not ItemsControl itemsControl)
            {
                return;
            }

            if ((bool)e.NewValue)
            {
                itemsControl.AllowDrop = true;
                itemsControl.DragOver += Target_DragOver;
                itemsControl.Drop += Target_Drop;
            }
            else
            {
                itemsControl.AllowDrop = false;
                itemsControl.DragOver -= Target_DragOver;
                itemsControl.Drop -= Target_Drop;
            }
        }

        private static void Target_DragOver(object sender, DragEventArgs e)
        {
            // Only claim the drag if it belongs to this list; otherwise let it
            // bubble so an outer list (nested audio/part lists) can handle it.
            if (sender is ItemsControl itemsControl && GetPayloadFor(itemsControl, e) != null)
            {
                e.Effects = DragDropEffects.Move;
                e.Handled = true;
            }
        }

        private static void Target_Drop(object sender, DragEventArgs e)
        {
            if (sender is not ItemsControl itemsControl)
            {
                return;
            }

            ReorderPayload? payload = GetPayloadFor(itemsControl, e);
            if (payload == null)
            {
                return;
            }

            e.Handled = true;

            int oldIndex = payload.SourceList.IndexOf(payload.Item);
            int newIndex = GetDropIndex(itemsControl, e);

            ModelCollectionHelper.MoveItem(payload.SourceList, oldIndex, newIndex);
        }

        private static ReorderPayload? GetPayloadFor(ItemsControl itemsControl, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(typeof(ReorderPayload)) &&
                e.Data.GetData(typeof(ReorderPayload)) is ReorderPayload payload &&
                ReferenceEquals(payload.SourceList, itemsControl.ItemsSource))
            {
                return payload;
            }

            return null;
        }

        private static int GetDropIndex(ItemsControl itemsControl, DragEventArgs e)
        {
            if (e.OriginalSource is DependencyObject source)
            {
                DependencyObject? container = ItemsControl.ContainerFromElement(itemsControl, source);
                if (container != null)
                {
                    int index = itemsControl.ItemContainerGenerator.IndexFromContainer(container);
                    if (index >= 0)
                    {
                        return index;
                    }
                }
            }

            // Dropped on empty space below the rows: move to the end
            return itemsControl.Items.Count - 1;
        }

        #endregion
    }
}
