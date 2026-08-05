using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace UltraAccessibleKit.Mvvm
{
    /// <summary>
    /// Shared base for ViewModels across the Ultra suite. Keeping this in
    /// one shared place means every app gets the same INotifyPropertyChanged
    /// plumbing without redefining it per app.
    ///
    /// Originally written for Ultra Shield; moved here so every app in the
    /// Ultra suite shares one implementation.
    /// </summary>
    public abstract class ViewModelBase : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        protected bool SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
        {
            if (Equals(field, value)) return false;
            field = value;
            OnPropertyChanged(propertyName);
            return true;
        }

        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
