// Автор: Никифоров Н.С. | tom_yinkes@inbox.ru
// Проектирование интеллектуальных систем, 2026

// Подключаем базовый класс Window для создания окна WPF
using System.Windows;

namespace NetworkGA.Views;

/// <summary>
/// Окно «О программе» — показывает информацию об авторе и проекте.
///
/// Это простое модальное окно без логики.
/// Вся разметка (текст, кнопки) находится в AboutWindow.xaml.
/// Code-behind содержит только конструктор с вызовом InitializeComponent().
///
/// Окно вызывается из MainViewModel через ShowDialog(), что делает его
/// модальным — основное окно блокируется до закрытия этого окна.
/// </summary>
public partial class AboutWindow : Window
{
    /// <summary>
    /// Конструктор окна «О программе».
    /// InitializeComponent() загружает разметку из AboutWindow.xaml.
    /// </summary>
    public AboutWindow()
    {
        // Загружает визуальные компоненты из XAML-файла
        InitializeComponent();
    }
}
