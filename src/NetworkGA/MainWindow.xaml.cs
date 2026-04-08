// Автор: Никифоров Н.С. | tom_yinkes@inbox.ru
// Проектирование интеллектуальных систем, 2026

// CultureInfo — для корректной работы конвертера (локаль)
using System.Globalization;

// Window — базовый класс окна WPF
using System.Windows;

// Canvas — контейнер для рисования графа
using System.Windows.Controls;

// IValueConverter — интерфейс для конвертеров данных в XAML
using System.Windows.Data;

// Brushes — набор цветов для рисования (Red, Green, Navy и т.д.)
using System.Windows.Media;

// Line, Ellipse — графические фигуры для рисования рёбер и узлов графа
using System.Windows.Shapes;

// Подключаем ViewModel
using NetworkGA.ViewModels;

namespace NetworkGA;

/// <summary>
/// Код позади (code-behind) главного окна приложения.
///
/// В паттерне MVVM code-behind содержит минимум логики — только то,
/// что нельзя сделать через привязку данных (Binding).
/// В нашем случае это рисование графа на Canvas, потому что WPF Canvas
/// не поддерживает привязку к коллекции фигур через MVVM.
/// </summary>
public partial class MainWindow : Window
{
    // Ссылка на ViewModel для доступа к данным алгоритма
    private MainViewModel _vm;

    /// <summary>
    /// Конструктор главного окна.
    /// Инициализирует компоненты XAML, создаёт ViewModel и подписывается
    /// на событие перерисовки графа.
    /// </summary>
    public MainWindow()
    {
        // Загружает разметку из MainWindow.xaml (кнопки, таблицы, Canvas и т.д.)
        InitializeComponent();

        // Создаём ViewModel
        _vm = new MainViewModel();

        // Устанавливаем DataContext — через него работают все Binding-и в XAML
        DataContext = _vm;

        // Подписываемся на событие GraphChanged: когда ViewModel сообщает,
        // что данные графа изменились — перерисовываем его на Canvas
        _vm.GraphChanged += DrawGraph;

        // При загрузке окна рисуем граф в первый раз
        Loaded += (s, e) => DrawGraph();
    }

    /// <summary>
    /// Рисует граф сети на Canvas.
    ///
    /// Алгоритм визуализации:
    /// 1. Рассчитываем позиции узлов с помощью силовой раскладки (force-directed layout)
    /// 2. Нормализуем позиции, чтобы граф вписался в Canvas
    /// 3. Определяем рёбра лучшего пути для подсветки красным
    /// 4. Рисуем рёбра (линии) с весами
    /// 5. Рисуем узлы (круги) с номерами
    ///
    /// Цветовая кодировка:
    /// - Зелёный круг = стартовый узел (отправитель)
    /// - Тёмно-красный круг = конечный узел (получатель)
    /// - Синий круг = промежуточный узел
    /// - Красная линия = ребро лучшего пути
    /// - Серая линия = обычное ребро
    /// </summary>
    private void DrawGraph()
    {
        // Очищаем Canvas перед перерисовкой
        GraphCanvas.Children.Clear();

        // Получаем граф из движка ГА
        var graph = _vm.Engine.Graph;
        int n = graph.NodeCount;

        // Если узлов меньше 2 — рисовать нечего
        if (n < 2) return;

        // Определяем размеры Canvas (или значения по умолчанию, если Canvas ещё не отрисован)
        double canvasW = GraphCanvas.ActualWidth > 0 ? GraphCanvas.ActualWidth : 700;
        double canvasH = GraphCanvas.ActualHeight > 0 ? GraphCanvas.ActualHeight : 450;

        // Центр Canvas
        double cx = canvasW / 2;
        double cy = canvasH / 2;

        // Радиус окружности для начального размещения узлов
        double radius = Math.Min(canvasW, canvasH) * 0.38;

        // Радиус кружка узла в пикселях
        double nodeR = 22;

        // =============================================
        // === СИЛОВАЯ РАСКЛАДКА (FORCE-DIRECTED LAYOUT) ===
        // =============================================
        // Цель: расположить узлы так, чтобы расстояние между ними на экране
        // было пропорционально весу ребра. Лёгкие рёбра = узлы ближе, тяжёлые = дальше.

        // Массив позиций каждого узла на Canvas
        var positions = new Point[n];

        // Масштаб: 1 единица веса ребра = 30 пикселей идеального расстояния
        double scale = 30.0; // масштаб: 1 единица веса = 30 пикселей

        // Начальные позиции — равномерно по окружности
        for (int i = 0; i < n; i++)
        {
            // Угол для i-го узла (начинаем с -90 градусов, чтобы первый узел был сверху)
            double angle = 2 * Math.PI * i / n - Math.PI / 2;
            positions[i] = new Point(cx + radius * Math.Cos(angle), cy + radius * Math.Sin(angle));
        }

        // Итеративная силовая раскладка: 200 итераций
        // На каждой итерации для каждой пары узлов рассчитываем силу:
        // - Если узлы дальше идеального расстояния — притягиваем
        // - Если ближе — отталкиваем
        for (int iter = 0; iter < 200; iter++)
        {
            // Массив сил для каждого узла (сколько сдвинуть на этой итерации)
            var forces = new Point[n]; // сила для каждого узла

            // Для каждой пары узлов рассчитываем силу взаимодействия
            for (int i = 0; i < n; i++)
            {
                for (int j = i + 1; j < n; j++)
                {
                    // Вектор между узлами
                    double dx = positions[j].X - positions[i].X;
                    double dy = positions[j].Y - positions[i].Y;

                    // Текущее расстояние между узлами (минимум 1, чтобы не делить на 0)
                    double dist = Math.Sqrt(dx * dx + dy * dy);
                    if (dist < 1) dist = 1;

                    // Идеальное расстояние = вес ребра * масштаб
                    // (тяжёлое ребро = узлы должны быть дальше)
                    double idealDist = graph.GetWeight(i, j) * scale;

                    // Разница: положительная = слишком далеко, отрицательная = слишком близко
                    double diff = dist - idealDist;

                    // Сила пропорциональна разнице (коэффициент 0.01 для плавности)
                    // Сила: притяжение если далеко, отталкивание если близко
                    double force = diff * 0.01;

                    // Проецируем силу на оси X и Y
                    double fx = (dx / dist) * force;
                    double fy = (dy / dist) * force;

                    // Применяем силу к обоим узлам (третий закон Ньютона)
                    forces[i] = new Point(forces[i].X + fx, forces[i].Y + fy);
                    forces[j] = new Point(forces[j].X - fx, forces[j].Y - fy);
                }
            }

            // Применяем рассчитанные силы — сдвигаем узлы
            for (int i = 0; i < n; i++)
                positions[i] = new Point(positions[i].X + forces[i].X, positions[i].Y + forces[i].Y);
        }

        // =============================================
        // === НОРМАЛИЗАЦИЯ ПОЗИЦИЙ ===
        // =============================================
        // После силовой раскладки узлы могут выйти за пределы Canvas.
        // Нормализуем: вписываем все позиции в Canvas с отступами.

        // Находим минимальные и максимальные координаты
        double minX = positions[0].X, maxX = positions[0].X;
        double minY = positions[0].Y, maxY = positions[0].Y;
        for (int i = 1; i < n; i++)
        {
            if (positions[i].X < minX) minX = positions[i].X;
            if (positions[i].X > maxX) maxX = positions[i].X;
            if (positions[i].Y < minY) minY = positions[i].Y;
            if (positions[i].Y > maxY) maxY = positions[i].Y;
        }

        // Диапазон координат (минимум 1, чтобы не делить на 0)
        double rangeX = maxX - minX; if (rangeX < 1) rangeX = 1;
        double rangeY = maxY - minY; if (rangeY < 1) rangeY = 1;

        // Отступ от краёв Canvas в пикселях
        double pad = 50; // отступ от краёв

        // Пересчитываем позиции: масштабируем в диапазон [pad, canvasW - pad]
        for (int i = 0; i < n; i++)
        {
            double nx = pad + (positions[i].X - minX) / rangeX * (canvasW - 2 * pad);
            double ny = pad + (positions[i].Y - minY) / rangeY * (canvasH - 2 * pad);
            positions[i] = new Point(nx, ny);
        }

        // =============================================
        // === ОПРЕДЕЛЕНИЕ РЁБЕР ЛУЧШЕГО ПУТИ ===
        // =============================================
        // Собираем множество рёбер лучшего маршрута, чтобы подсветить их красным.

        var bestGenes = _vm.Engine.BestChromosome?.Genes;
        var bestEdges = new HashSet<(int, int)>();  // Множество рёбер лучшего пути

        if (bestGenes != null)
        {
            // Проходим по парам соседних генов лучшей хромосомы
            for (int i = 0; i < bestGenes.Length - 1; i++)
            {
                // Пропускаем петли (одинаковые соседние узлы)
                if (bestGenes[i] != bestGenes[i + 1])
                    // Сохраняем ребро в нормализованном виде (меньший индекс первым)
                    bestEdges.Add((Math.Min(bestGenes[i], bestGenes[i + 1]),
                                   Math.Max(bestGenes[i], bestGenes[i + 1])));
            }
        }

        // =============================================
        // === РИСОВАНИЕ РЁБЕР ===
        // =============================================
        // Для каждой пары узлов рисуем линию с весом.
        // Рёбра лучшего пути — красные и толстые, остальные — серые и тонкие.

        for (int i = 0; i < n; i++)
        {
            for (int j = i + 1; j < n; j++)
            {
                int w = graph.GetWeight(i, j);

                // Пропускаем отсутствующие связи (вес 99999)
                if (w >= 99999) continue;

                // Проверяем, является ли это ребро частью лучшего пути
                bool isBest = bestEdges.Contains((i, j));

                // Рисуем линию между узлами i и j
                var line = new Line
                {
                    X1 = positions[i].X, Y1 = positions[i].Y,  // Начало линии (узел i)
                    X2 = positions[j].X, Y2 = positions[j].Y,  // Конец линии (узел j)
                    Stroke = isBest ? Brushes.Red : Brushes.LightGray,  // Цвет: красный или серый
                    StrokeThickness = isBest ? 3 : 1  // Толщина: 3 для лучшего пути, 1 для остальных
                };

                // Рёбра лучшего пути рисуем поверх обычных (ZIndex = слой)
                if (isBest) Canvas.SetZIndex(line, 1);
                GraphCanvas.Children.Add(line);

                // Рисуем вес ребра посередине линии
                double mx = (positions[i].X + positions[j].X) / 2;  // Середина по X
                double my = (positions[i].Y + positions[j].Y) / 2;  // Середина по Y
                var label = new TextBlock
                {
                    Text = w.ToString(),
                    FontSize = 10,
                    Foreground = isBest ? Brushes.Red : Brushes.Gray
                };
                Canvas.SetLeft(label, mx - 6);   // Сдвиг влево для центрирования
                Canvas.SetTop(label, my - 10);    // Сдвиг вверх для центрирования
                if (isBest) Canvas.SetZIndex(label, 2);  // Поверх линий
                GraphCanvas.Children.Add(label);
            }
        }

        // =============================================
        // === РИСОВАНИЕ УЗЛОВ ===
        // =============================================
        // Рисуем кружки (Ellipse) и номера (TextBlock) для каждого узла.

        for (int i = 0; i < n; i++)
        {
            // Определяем цвет узла:
            // - Зелёный = стартовый (отправитель)
            // - Тёмно-красный = конечный (получатель)
            // - Тёмно-синий = промежуточный
            Brush fill = Brushes.Navy;
            if (i == _vm.Settings.StartNode) fill = Brushes.Green;
            if (i == _vm.Settings.EndNode) fill = Brushes.DarkRed;

            // Рисуем круг (Ellipse) для узла
            var ellipse = new Ellipse
            {
                Width = nodeR * 2, Height = nodeR * 2,  // Диаметр = 2 * радиус
                Fill = fill,                              // Цвет заливки
                Stroke = Brushes.DarkSlateGray,           // Цвет обводки
                StrokeThickness = 2                       // Толщина обводки
            };

            // Позиционируем круг (Canvas.Left/Top — координаты левого верхнего угла)
            Canvas.SetLeft(ellipse, positions[i].X - nodeR);
            Canvas.SetTop(ellipse, positions[i].Y - nodeR);
            Canvas.SetZIndex(ellipse, 3);  // Узлы поверх рёбер
            GraphCanvas.Children.Add(ellipse);

            // Рисуем номер узла поверх круга
            var text = new TextBlock
            {
                Text = i.ToString(),
                Foreground = Brushes.White,    // Белый текст на цветном фоне
                FontWeight = FontWeights.Bold,
                FontSize = 14
            };

            // Измеряем размер текста для точного центрирования
            text.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));

            // Центрируем текст внутри круга
            Canvas.SetLeft(text, positions[i].X - text.DesiredSize.Width / 2);
            Canvas.SetTop(text, positions[i].Y - text.DesiredSize.Height / 2);
            Canvas.SetZIndex(text, 4);  // Текст поверх всего
            GraphCanvas.Children.Add(text);
        }
    }
}

/// <summary>
/// Конвертер для инверсии bool-значения.
///
/// Зачем нужен: в интерфейсе есть два RadioButton: «Пошаговый» и «Циклический».
/// Оба привязаны к свойству IsStepMode (bool):
/// - «Пошаговый» привязан напрямую: IsChecked = IsStepMode
/// - «Циклический» привязан через инвертор: IsChecked = !IsStepMode
///
/// WPF не умеет инвертировать bool в Binding, поэтому нужен конвертер.
/// </summary>
public class InverseBoolConverter : IValueConverter
{
    /// <summary>
    /// Прямое преобразование: bool → !bool (для отображения в UI)
    /// </summary>
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => !(bool)value;

    /// <summary>
    /// Обратное преобразование: !bool → bool (при изменении пользователем)
    /// </summary>
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => !(bool)value;
}
