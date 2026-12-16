// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Forma.Catalog;

public sealed class CatalogShellViewModel : INotifyPropertyChanged
{
    private string _hotReloadStatus = "XAML compiled";
    private string _hotReloadDetails = string.Empty;
    private bool _hasHotReloadIssues;
    private bool _dynamicTextEnabled;

    public event PropertyChangedEventHandler PropertyChanged;
    public string HotReloadStatus { get => _hotReloadStatus; set => Set(ref _hotReloadStatus, value); }
    public string HotReloadDetails { get => _hotReloadDetails; set => Set(ref _hotReloadDetails, value); }
    public bool HasHotReloadIssues { get => _hasHotReloadIssues; set => Set(ref _hasHotReloadIssues, value); }
    public bool DynamicTextEnabled { get => _dynamicTextEnabled; set => Set(ref _dynamicTextEnabled, value); }

    private void Set<T>(ref T field, T value, [CallerMemberName] string name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}