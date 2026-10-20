using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace LinkRouter.App.ViewModels;

/// <summary>
/// The change notification every view model needs, so the window updates when
/// a property changes. Written by hand, no MVVM library.
/// </summary>
public abstract class ViewModelBase : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

    /// <returns>True if the value actually changed (and the change was announced).</returns>
    protected bool SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }
}
