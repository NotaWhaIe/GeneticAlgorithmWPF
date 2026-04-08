// Автор: Никифоров Н.С. | tom_yinkes@inbox.ru
// Проектирование интеллектуальных систем, 2026

// Подключаем интерфейс ICommand — стандартный интерфейс WPF для команд,
// которые привязываются к кнопкам через Binding
using System.Windows.Input;

namespace NetworkGA.Helpers;

/// <summary>
/// Простая команда для привязки кнопок к методам (паттерн RelayCommand / DelegateCommand).
///
/// Зачем нужна: в MVVM нельзя напрямую привязать кнопку к методу.
/// Вместо этого кнопка привязывается к объекту ICommand, который хранит
/// ссылку на нужный метод. RelayCommand — обёртка, которая делает это удобно.
///
/// Пример использования:
///   StartCommand = new RelayCommand(Start);
///   В XAML: &lt;Button Command="{Binding StartCommand}"/&gt;
/// </summary>
public class RelayCommand : ICommand
{
    // Делегат, который хранит ссылку на метод, выполняемый при нажатии кнопки
    private readonly Action _execute;

    // Делегат, который определяет, доступна ли кнопка (может быть null — тогда всегда доступна)
    private readonly Func<bool>? _canExecute;

    /// <summary>
    /// Конструктор команды.
    /// </summary>
    /// <param name="execute">Метод, который вызывается при выполнении команды (нажатии кнопки)</param>
    /// <param name="canExecute">Метод, который возвращает true/false — доступна ли команда.
    /// Если null, команда всегда доступна.</param>
    public RelayCommand(Action execute, Func<bool>? canExecute = null)
    {
        _execute = execute;
        _canExecute = canExecute;
    }

    /// <summary>
    /// Событие, которое WPF вызывает, когда нужно перепроверить доступность команды.
    ///
    /// Мы перенаправляем его на CommandManager.RequerySuggested — это встроенный
    /// механизм WPF, который автоматически перепроверяет все команды при действиях
    /// пользователя (клик, ввод текста и т.д.).
    ///
    /// Зачем: чтобы кнопки автоматически становились активными/неактивными
    /// в зависимости от состояния приложения.
    /// </summary>
    public event EventHandler? CanExecuteChanged
    {
        add => CommandManager.RequerySuggested += value;
        remove => CommandManager.RequerySuggested -= value;
    }

    /// <summary>
    /// Проверяет, можно ли выполнить команду.
    /// Если _canExecute не задан (null) — возвращаем true (всегда можно).
    /// Иначе — вызываем функцию проверки.
    /// </summary>
    public bool CanExecute(object? parameter) => _canExecute == null || _canExecute();

    /// <summary>
    /// Выполняет команду — вызывает метод, переданный в конструкторе.
    /// WPF вызывает этот метод при нажатии кнопки.
    /// </summary>
    public void Execute(object? parameter) => _execute();
}
