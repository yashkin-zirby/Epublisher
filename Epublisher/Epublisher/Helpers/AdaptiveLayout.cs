using Avalonia.Controls.Primitives;
using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.Generic;
using System.Text;

namespace Epublisher.Helpers
{
    public partial class AdaptiveLayout : ObservableObject
    {
        public static AdaptiveLayout Current { get; } = new();

        private AdaptiveLayout() { _isCompact = OperatingSystem.IsAndroid() || OperatingSystem.IsIOS(); }

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsWide))]
        [NotifyPropertyChangedFor(nameof(ToolbarScrollVisibility))]
        private bool _isCompact;
        public ScrollBarVisibility ToolbarScrollVisibility =>
        IsCompact ? ScrollBarVisibility.Auto : ScrollBarVisibility.Disabled;
        public bool IsWide => !IsCompact;

        public void UpdateWidth(double width)
        {
            if (width <= 0) return;
            IsCompact = width < 860;
        }
    }
}
