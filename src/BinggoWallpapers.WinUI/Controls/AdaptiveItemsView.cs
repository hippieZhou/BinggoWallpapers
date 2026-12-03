// Copyright (c) hippieZhou. All rights reserved.

using System.Collections;
using System.Windows.Input;
using CommunityToolkit.WinUI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace BinggoWallpapers.WinUI.Controls;

/// <summary>
/// A WinUI 3 <see cref="ItemsView"/> that automatically adapts item width, column count,
/// and optional aspect ratio to the available container width, inspired by UWP AdaptiveGridView.
/// </summary>
public partial class AdaptiveItemsView : ItemsView
{
    private readonly UniformGridLayout _gridLayout;
    private bool _isSyncingSelection;

    public AdaptiveItemsView()
    {
        _gridLayout = new UniformGridLayout
        {
            Orientation = Orientation.Horizontal,
            ItemsStretch = UniformGridLayoutItemsStretch.Fill,
            MinColumnSpacing = 12,
            MinRowSpacing = 12
        };

        Layout = _gridLayout;
        SizeChanged += OnSizeChanged;
        Loaded += OnLoaded;
        ItemInvoked += OnItemInvoked;
        SelectionChanged += OnSelectionChanged;
    }

    #region DependencyProperties

    /// <summary>
    /// Gets or sets the desired minimum width of each item in pixels.
    /// </summary>
    [GeneratedDependencyProperty(DefaultValue = 280.0)]
    public partial double DesiredWidth { get; set; }

    /// <summary>
    /// Gets or sets a fixed height for each item. When NaN or &lt;= 0, <see cref="ItemAspectRatio"/> is used if set.
    /// </summary>
    [GeneratedDependencyProperty(DefaultValue = double.NaN)]
    public partial double ItemHeight { get; set; }

    /// <summary>
    /// Gets or sets the width-to-height aspect ratio (e.g. 16/9 ≈ 1.7778) used to calculate item height
    /// automatically when <see cref="ItemHeight"/> is not specified.
    /// </summary>
    [GeneratedDependencyProperty(DefaultValue = double.NaN)]
    public partial double ItemAspectRatio { get; set; }

    /// <summary>
    /// Gets or sets the horizontal spacing between columns.
    /// </summary>
    [GeneratedDependencyProperty(DefaultValue = 12.0)]
    public partial double ColumnSpacing { get; set; }

    /// <summary>
    /// Gets or sets the vertical spacing between rows.
    /// </summary>
    [GeneratedDependencyProperty(DefaultValue = 12.0)]
    public partial double RowSpacing { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether items are laid out in a single horizontal row.
    /// </summary>
    [GeneratedDependencyProperty(DefaultValue = false)]
    public partial bool OneRowModeEnabled { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether items stretch to fill the full width even when only a single row is present.
    /// </summary>
    [GeneratedDependencyProperty(DefaultValue = true)]
    public partial bool StretchContentForSingleRow { get; set; }

    /// <summary>
    /// Gets or sets the command executed when an item is invoked, passing the invoked data item as parameter.
    /// </summary>
    [GeneratedDependencyProperty]
    public partial ICommand? ItemClickCommand { get; set; }

    /// <summary>
    /// Gets or sets the currently selected item, providing writable binding support on top of <see cref="ItemsView"/>.
    /// </summary>
    [GeneratedDependencyProperty]
    public new partial object? SelectedItem { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the internal <see cref="ScrollView"/> scrolling is disabled
    /// (useful when hosted inside an outer <see cref="ScrollViewer"/>).
    /// </summary>
    [GeneratedDependencyProperty(DefaultValue = false)]
    public partial bool DisableInternalScrolling { get; set; }

    #endregion

    #region PropertyChanged Callbacks

    partial void OnDesiredWidthPropertyChanged(DependencyPropertyChangedEventArgs e) => RecalculateLayout(ActualWidth);

    partial void OnItemHeightPropertyChanged(DependencyPropertyChangedEventArgs e) => RecalculateLayout(ActualWidth);

    partial void OnItemAspectRatioPropertyChanged(DependencyPropertyChangedEventArgs e) => RecalculateLayout(ActualWidth);

    partial void OnColumnSpacingPropertyChanged(DependencyPropertyChangedEventArgs e) => RecalculateLayout(ActualWidth);

    partial void OnRowSpacingPropertyChanged(DependencyPropertyChangedEventArgs e) => RecalculateLayout(ActualWidth);

    partial void OnOneRowModeEnabledPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        ApplyScrollSettings();
        RecalculateLayout(ActualWidth);
    }

    partial void OnStretchContentForSingleRowPropertyChanged(DependencyPropertyChangedEventArgs e) => RecalculateLayout(ActualWidth);

    partial void OnItemClickCommandPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is ICommand)
        {
            IsItemInvokedEnabled = true;
        }
    }

    partial void OnSelectedItemPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        SyncSelectionFromProperty(e.NewValue);
    }

    partial void OnDisableInternalScrollingPropertyChanged(DependencyPropertyChangedEventArgs e) => ApplyScrollSettings();

    #endregion

    public UIElement? TryGetElementForItem(object? item)
    {
        if (item is null || ItemsSource is not IList list)
        {
            return null;
        }

        var index = list.IndexOf(item);
        if (index < 0)
        {
            return null;
        }

        var repeater = ScrollView?.Content as ItemsRepeater ?? this.FindDescendant<ItemsRepeater>();
        return repeater?.TryGetElement(index);
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        ApplyScrollSettings();
        RecalculateLayout(ActualWidth);
        SyncSelectionFromProperty(SelectedItem);
    }

    private void OnSizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (Math.Abs(e.PreviousSize.Width - e.NewSize.Width) > 0.5)
        {
            RecalculateLayout(e.NewSize.Width);
        }
    }

    private void OnItemInvoked(ItemsView sender, ItemsViewItemInvokedEventArgs args)
    {
        _isSyncingSelection = true;
        try
        {
            SelectedItem = args.InvokedItem;
        }
        finally
        {
            _isSyncingSelection = false;
        }

        if (ItemClickCommand is { } command && command.CanExecute(args.InvokedItem))
        {
            command.Execute(args.InvokedItem);
        }
    }

    private void OnSelectionChanged(ItemsView sender, ItemsViewSelectionChangedEventArgs args)
    {
        if (_isSyncingSelection)
        {
            return;
        }

        _isSyncingSelection = true;
        try
        {
            SelectedItem = base.SelectedItem;
        }
        finally
        {
            _isSyncingSelection = false;
        }
    }

    private void SyncSelectionFromProperty(object? value)
    {
        if (_isSyncingSelection || SelectionMode == ItemsViewSelectionMode.None)
        {
            return;
        }

        _isSyncingSelection = true;
        try
        {
            if (value is null)
            {
                DeselectAll();
                return;
            }

            if (ItemsSource is IList list)
            {
                var index = list.IndexOf(value);
                if (index >= 0)
                {
                    Select(index);
                }
            }
        }
        finally
        {
            _isSyncingSelection = false;
        }
    }

    private void ApplyScrollSettings()
    {
        if (ScrollView is null)
        {
            return;
        }

        if (DisableInternalScrolling)
        {
            ScrollView.VerticalScrollMode = ScrollingScrollMode.Disabled;
            ScrollView.VerticalScrollBarVisibility = ScrollingScrollBarVisibility.Hidden;
            ScrollView.HorizontalScrollMode = ScrollingScrollMode.Disabled;
            ScrollView.HorizontalScrollBarVisibility = ScrollingScrollBarVisibility.Hidden;
            return;
        }

        if (OneRowModeEnabled)
        {
            ScrollView.HorizontalScrollMode = ScrollingScrollMode.Enabled;
            ScrollView.HorizontalScrollBarVisibility = ScrollingScrollBarVisibility.Auto;
            ScrollView.VerticalScrollMode = ScrollingScrollMode.Disabled;
            ScrollView.VerticalScrollBarVisibility = ScrollingScrollBarVisibility.Hidden;
        }
        else
        {
            ScrollView.HorizontalScrollMode = ScrollingScrollMode.Disabled;
            ScrollView.HorizontalScrollBarVisibility = ScrollingScrollBarVisibility.Hidden;
            ScrollView.VerticalScrollMode = ScrollingScrollMode.Enabled;
            ScrollView.VerticalScrollBarVisibility = ScrollingScrollBarVisibility.Auto;
        }
    }

    private void RecalculateLayout(double containerWidth)
    {
        if (containerWidth <= 0 || double.IsNaN(containerWidth) || double.IsInfinity(containerWidth))
        {
            return;
        }

        var availableWidth = Math.Max(0, containerWidth - Padding.Left - Padding.Right);
        if (availableWidth <= 0)
        {
            return;
        }

        var colSpacing = Math.Max(0, ColumnSpacing);
        var rowSpacing = Math.Max(0, RowSpacing);
        var desiredWidth = !double.IsNaN(DesiredWidth) && DesiredWidth > 0 ? DesiredWidth : availableWidth;

        _gridLayout.MinColumnSpacing = colSpacing;
        _gridLayout.MinRowSpacing = rowSpacing;

        if (OneRowModeEnabled)
        {
            _gridLayout.Orientation = Orientation.Vertical;
            _gridLayout.MaximumRowsOrColumns = 1;
            _gridLayout.ItemsStretch = UniformGridLayoutItemsStretch.None;
            _gridLayout.MinItemWidth = desiredWidth;
            _gridLayout.MinItemHeight = ResolveItemHeight(desiredWidth);
            return;
        }

        var columns = CalculateColumns(availableWidth, desiredWidth, colSpacing);
        var itemWidth = Math.Floor((availableWidth - (colSpacing * (columns - 1))) / columns);

        var hasPartialSingleRow = !StretchContentForSingleRow
            && ItemsSource is ICollection collection
            && collection.Count > 0
            && collection.Count < columns;

        if (hasPartialSingleRow)
        {
            itemWidth = Math.Min(itemWidth, desiredWidth);
            _gridLayout.ItemsStretch = UniformGridLayoutItemsStretch.None;
        }
        else
        {
            _gridLayout.ItemsStretch = StretchContentForSingleRow
                ? UniformGridLayoutItemsStretch.Fill
                : UniformGridLayoutItemsStretch.None;
        }

        itemWidth = Math.Max(1, itemWidth);
        _gridLayout.Orientation = Orientation.Horizontal;
        _gridLayout.MaximumRowsOrColumns = columns;
        _gridLayout.MinItemWidth = itemWidth;
        _gridLayout.MinItemHeight = ResolveItemHeight(itemWidth);
    }

    /// <summary>
    /// Calculates the number of columns that fit in the available width using the AdaptiveGridView formula.
    /// </summary>
    public static int CalculateColumns(double containerWidth, double desiredWidth, double columnSpacing = 0)
    {
        if (containerWidth <= 0 || desiredWidth <= 0)
        {
            return 1;
        }

        var columns = (int)Math.Floor((containerWidth + columnSpacing) / (desiredWidth + columnSpacing));
        return Math.Max(1, columns);
    }

    private double ResolveItemHeight(double itemWidth)
    {
        if (!double.IsNaN(ItemHeight) && ItemHeight > 0)
        {
            return ItemHeight;
        }

        if (!double.IsNaN(ItemAspectRatio) && ItemAspectRatio > 0)
        {
            return Math.Max(1, Math.Floor(itemWidth / ItemAspectRatio));
        }

        return double.NaN;
    }
}
