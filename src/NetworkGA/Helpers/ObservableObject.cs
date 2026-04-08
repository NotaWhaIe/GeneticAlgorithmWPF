// Автор: Никифоров Н.С. | tom_yinkes@inbox.ru
// Проектирование интеллектуальных систем, 2026

// Подключаем пространство имён для интерфейса INotifyPropertyChanged,
// который нужен для уведомления интерфейса (UI) об изменениях свойств
using System.ComponentModel;

// CallerMemberName — атрибут, который автоматически подставляет имя вызывающего свойства,
// чтобы не писать его вручную каждый раз
using System.Runtime.CompilerServices;

namespace NetworkGA.Helpers;

/// <summary>
/// Базовый класс для привязки данных (INotifyPropertyChanged).
///
/// Зачем нужен: в WPF для того, чтобы интерфейс автоматически обновлялся
/// при изменении данных, нужно реализовать интерфейс INotifyPropertyChanged.
/// Этот класс делает это один раз, и все ViewModel/модели наследуются от него.
///
/// Паттерн MVVM: этот класс — часть инфраструктуры привязки данных (data binding).
/// </summary>
public class ObservableObject : INotifyPropertyChanged
{
    // Событие, на которое подписывается WPF-интерфейс.
    // Когда мы его вызываем — UI узнаёт, что свойство изменилось, и перерисовывает элемент.
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>
    /// Метод для вызова события PropertyChanged.
    /// [CallerMemberName] автоматически подставляет имя свойства, из которого вызван метод.
    /// Например, если вызвать OnPropertyChanged() из свойства "StatusText",
    /// то name автоматически станет "StatusText".
    /// </summary>
    protected void OnPropertyChanged([CallerMemberName] string? name = null)
    {
        // ?. — безопасный вызов: если никто не подписан на событие, ничего не произойдёт
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    /// <summary>
    /// Универсальный метод для установки значения свойства с уведомлением UI.
    ///
    /// Как работает:
    /// 1. Сравнивает старое и новое значение
    /// 2. Если они одинаковые — ничего не делает (возвращает false)
    /// 3. Если разные — записывает новое значение и уведомляет UI
    ///
    /// Зачем: чтобы не дублировать код проверки и уведомления в каждом свойстве.
    /// Вместо 5 строк кода в каждом set — одна строка: SetField(ref _field, value).
    /// </summary>
    /// <typeparam name="T">Тип свойства (int, string, double и т.д.)</typeparam>
    /// <param name="field">Ссылка на backing field (приватное поле)</param>
    /// <param name="value">Новое значение</param>
    /// <param name="name">Имя свойства (подставляется автоматически)</param>
    /// <returns>true, если значение изменилось; false — если осталось прежним</returns>
    protected bool SetField<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        // Если новое значение совпадает со старым — не обновляем (оптимизация)
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;

        // Записываем новое значение в поле
        field = value;

        // Уведомляем UI, что свойство изменилось
        OnPropertyChanged(name);

        // Возвращаем true — значение было обновлено
        return true;
    }
}
