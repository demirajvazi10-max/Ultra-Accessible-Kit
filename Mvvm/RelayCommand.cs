using System;
using System.Windows.Input;

namespace UltraAccessibleKit.Mvvm
{
    /// <summary>
    /// Minimal ICommand implementation so buttons can bind to ViewModel
    /// actions instead of using code-behind click handlers.
    /// Using ICommand (not raw Click events) keeps buttons reachable and
    /// correctly announced via keyboard + screen reader by default.
    ///
    /// Originally written for Ultra Shield; moved here so every app in the
    /// Ultra suite shares one implementation.
    /// </summary>
    public class RelayCommand : ICommand
    {
        private readonly Action<object?> _execute;
        private readonly Func<object?, bool>? _canExecute;

        public RelayCommand(Action<object?> execute, Func<object?, bool>? canExecute = null)
        {
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
            _canExecute = canExecute;
        }

        public bool CanExecute(object? parameter) => _canExecute?.Invoke(parameter) ?? true;

        public void Execute(object? parameter) => _execute(parameter);

        public event EventHandler? CanExecuteChanged
        {
            add => CommandManager.RequerySuggested += value;
            remove => CommandManager.RequerySuggested -= value;
        }
    }
}
