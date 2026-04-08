// Автор: Никифоров Н.С. | tom_yinkes@inbox.ru
// Проектирование интеллектуальных систем, 2026

// ObservableCollection — коллекция, которая автоматически уведомляет UI при добавлении/удалении элементов
using System.Collections.ObjectModel;

// ICommand — интерфейс для привязки кнопок к методам в MVVM
using System.Windows.Input;

// DispatcherTimer — таймер, который работает в потоке UI (безопасен для обновления интерфейса)
using System.Windows.Threading;

// Подключаем движок генетического алгоритма
using NetworkGA.GA;

// Подключаем вспомогательные классы (ObservableObject, RelayCommand)
using NetworkGA.Helpers;

// Подключаем модели данных (настройки, хромосома, граф)
using NetworkGA.Models;

namespace NetworkGA.ViewModels;

/// <summary>
/// Главная ViewModel — связь между интерфейсом (View) и генетическим алгоритмом (Model).
///
/// Это центральный класс паттерна MVVM:
/// - Хранит состояние приложения (настройки, текущее поколение, лучший путь и т.д.)
/// - Предоставляет команды для кнопок (Старт, Стоп, Сброс, Шаг)
/// - Управляет запуском ГА в двух режимах (циклический и пошаговый)
/// - Обновляет данные для отображения в таблице и на графе
///
/// Наследуется от ObservableObject, чтобы UI автоматически обновлялся
/// при изменении свойств (через INotifyPropertyChanged).
/// </summary>
public class MainViewModel : ObservableObject
{
    // Движок генетического алгоритма — выполняет все вычисления
    public GaEngine Engine { get; private set; }

    // Настройки ГА (размер популяции, число поколений, мутация и т.д.)
    public GaSettings Settings { get; } = new();

    // Коллекция строк для таблицы хромосом в интерфейсе.
    // ObservableCollection автоматически обновляет DataGrid при изменениях.
    public ObservableCollection<ChromosomeRow> Rows { get; } = new();

    // =============================================
    // === СВОЙСТВА ДЛЯ ПРИВЯЗКИ К ИНТЕРФЕЙСУ ===
    // =============================================
    // Каждое свойство использует SetField() из ObservableObject,
    // чтобы автоматически уведомлять UI при изменении значения.

    // Текст статуса внизу окна ("Готов к запуску", "Циклический режим запущен..." и т.д.)
    private string _statusText = "Готов к запуску";
    public string StatusText { get => _statusText; set => SetField(ref _statusText, value); }

    // Строковое представление лучшего пути (например, "0→3→5")
    private string _bestPath = "";
    public string BestPath { get => _bestPath; set => SetField(ref _bestPath, value); }

    // Fitness лучшей хромосомы (чем меньше — тем лучше)
    private int _bestFitness;
    public int BestFitness { get => _bestFitness; set => SetField(ref _bestFitness, value); }

    // Номер текущего поколения
    private int _generation;
    public int Generation { get => _generation; set => SetField(ref _generation, value); }

    // Флаг: включён ли пошаговый режим (true = пошаговый, false = циклический)
    private bool _isStepMode;
    public bool IsStepMode { get => _isStepMode; set => SetField(ref _isStepMode, value); }

    // Название текущего шага (для пошагового режима): "Селекция", "Скрещивание" и т.д.
    private string _currentStepName = "";
    public string CurrentStepName { get => _currentStepName; set => SetField(ref _currentStepName, value); }

    // Размер популяции — привязан к TextBox в интерфейсе
    private int _populationSize = 30;
    public int PopulationSize { get => _populationSize; set => SetField(ref _populationSize, value); }

    // Максимальное число поколений — привязано к TextBox
    private int _maxGenerations = 100;
    public int MaxGenerations { get => _maxGenerations; set => SetField(ref _maxGenerations, value); }

    // Вероятность мутации — привязана к TextBox
    private double _mutationRate = 0.3;
    public double MutationRate { get => _mutationRate; set => SetField(ref _mutationRate, value); }

    // Количество узлов в сети — привязано к TextBox
    private int _nodeCount = 6;
    public int NodeCount { get => _nodeCount; set => SetField(ref _nodeCount, value); }

    // Индекс выбранного типа кроссовера (0 = одноточечный, 1 = двухточечный) — привязан к ComboBox
    private int _crossoverIndex;
    public int CrossoverIndex { get => _crossoverIndex; set => SetField(ref _crossoverIndex, value); }

    // =============================================
    // === КОМАНДЫ ДЛЯ КНОПОК ===
    // =============================================
    // Каждая команда привязывается к кнопке через Binding в XAML.
    // RelayCommand оборачивает обычный метод в интерфейс ICommand.

    public ICommand StartCommand { get; }     // Кнопка «Старт»
    public ICommand StopCommand { get; }      // Кнопка «Стоп»
    public ICommand ResetCommand { get; }     // Кнопка «Сброс»
    public ICommand StepCommand { get; }      // Кнопка «Шаг»
    public ICommand GenerateNetworkCommand { get; }  // Кнопка «Создать сеть»
    public ICommand AboutCommand { get; }     // Кнопка «О программе»

    // Таймер для циклического режима — выполняет одно поколение каждые 50 мс
    private DispatcherTimer? _timer;

    // Флаг: запущен ли циклический режим (чтобы не запустить дважды)
    private bool _running;

    // Событие для перерисовки графа на Canvas.
    // Вызывается из ViewModel, обрабатывается в MainWindow (code-behind).
    public event Action? GraphChanged;

    /// <summary>
    /// Конструктор ViewModel.
    /// Создаёт движок ГА, инициализирует все команды и генерирует начальную сеть.
    /// </summary>
    public MainViewModel()
    {
        // Создаём движок ГА с настройками по умолчанию
        Engine = new GaEngine(Settings);

        // Привязываем команды к методам
        StartCommand = new RelayCommand(Start);
        StopCommand = new RelayCommand(Stop);
        ResetCommand = new RelayCommand(Reset);
        StepCommand = new RelayCommand(Step);
        GenerateNetworkCommand = new RelayCommand(GenerateNetwork);
        AboutCommand = new RelayCommand(ShowAbout);

        // При запуске приложения сразу генерируем сеть и начальную популяцию
        GenerateNetwork();
    }

    /// <summary>
    /// Переносит текущие значения из свойств ViewModel в объект Settings.
    ///
    /// Зачем: пользователь вводит значения в TextBox-ы, которые привязаны к свойствам ViewModel.
    /// Перед запуском алгоритма нужно скопировать эти значения в GaSettings,
    /// чтобы движок ГА использовал актуальные настройки.
    /// </summary>
    private void ApplySettings()
    {
        Settings.PopulationSize = PopulationSize;
        Settings.MaxGenerations = MaxGenerations;
        Settings.MutationRate = MutationRate;
        Settings.NodeCount = NodeCount;

        // Стартовый узел — всегда первый (0)
        Settings.StartNode = 0;

        // Конечный узел — всегда последний (NodeCount - 1)
        Settings.EndNode = NodeCount - 1;

        // Преобразуем индекс ComboBox в enum: 0 → OnePoint, 1 → TwoPoint
        Settings.Crossover = CrossoverIndex == 0 ? CrossoverType.OnePoint : CrossoverType.TwoPoint;
    }

    /// <summary>
    /// Генерирует новую случайную сеть и инициализирует начальную популяцию.
    /// Вызывается при нажатии кнопки «Создать сеть» и при первом запуске.
    /// </summary>
    public void GenerateNetwork()
    {
        // Применяем текущие настройки из интерфейса
        ApplySettings();

        // Создаём новый движок с новым случайным графом
        Engine = new GaEngine(Settings);

        // Создаём начальную популяцию
        Engine.Initialize();

        // Обновляем все данные в интерфейсе
        UpdateUI();

        // Уведомляем MainWindow о необходимости перерисовать граф
        GraphChanged?.Invoke();

        // Обновляем текст статуса
        StatusText = $"Сеть создана: {NodeCount} узлов. Популяция: {PopulationSize}";
    }

    /// <summary>
    /// Запуск генетического алгоритма.
    ///
    /// Если выбран пошаговый режим — просто обновляет UI и ждёт нажатия «Шаг».
    /// Если выбран циклический режим — запускает таймер, который каждые 50 мс
    /// выполняет одно поколение и обновляет интерфейс.
    /// </summary>
    public void Start()
    {
        // Если уже запущен — ничего не делаем (защита от двойного нажатия)
        if (_running) return;

        // Применяем текущие настройки
        ApplySettings();

        // Если алгоритм ещё не инициализирован или завершён — инициализируем заново
        if (!Engine.IsRunning)
            Engine.Initialize();

        if (IsStepMode)
        {
            // В пошаговом режиме Старт = подготовка, дальше пользователь жмёт «Шаг»
            UpdateUI();
            StatusText = "Пошаговый режим. Нажмите «Шаг»";
            return;
        }

        // === Циклический режим ===

        // Устанавливаем флаг запуска
        _running = true;

        // Создаём таймер с интервалом 50 мс (20 поколений в секунду)
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(50) };

        // На каждый «тик» таймера выполняем одно поколение
        _timer.Tick += (s, e) =>
        {
            // Если алгоритм завершился (достигнуто MaxGenerations) — останавливаем таймер
            if (!Engine.IsRunning)
            {
                Stop();
                return;
            }

            // Выполняем одно полное поколение ГА
            Engine.RunOneGeneration();

            // Обновляем интерфейс
            UpdateUI();
        };

        // Запускаем таймер
        _timer.Start();
        StatusText = "Циклический режим запущен...";
    }

    /// <summary>
    /// Останавливает выполнение алгоритма (циклический режим).
    /// Останавливает таймер и сбрасывает флаг запуска.
    /// </summary>
    public void Stop()
    {
        _running = false;
        _timer?.Stop();
        StatusText = "Остановлен";
    }

    /// <summary>
    /// Полный сброс: останавливает алгоритм, создаёт новый граф и новую популяцию.
    /// Как будто приложение запущено заново.
    /// </summary>
    public void Reset()
    {
        // Останавливаем, если запущен
        Stop();

        // Применяем настройки
        ApplySettings();

        // Создаём новый движок с новым графом и популяцией
        Engine = new GaEngine(Settings);
        Engine.Initialize();

        // Обновляем интерфейс
        UpdateUI();

        // Перерисовываем граф
        GraphChanged?.Invoke();

        StatusText = "Сброс. Готов к запуску";
    }

    /// <summary>
    /// Выполняет один шаг генетического алгоритма (для пошагового режима).
    /// Если алгоритм не запущен — инициализирует его.
    /// </summary>
    public void Step()
    {
        // Если алгоритм не инициализирован — инициализируем
        if (!Engine.IsRunning)
        {
            ApplySettings();
            Engine.Initialize();
        }

        // Выполняем один оператор ГА (Селекция / Скрещивание / Мутация / Редукция)
        Engine.RunOneStep();

        // Обновляем интерфейс
        UpdateUI();
    }

    /// <summary>
    /// Обновляет все данные интерфейса: номер поколения, лучший путь,
    /// таблицу хромосом и граф.
    ///
    /// Вызывается после каждого шага/поколения алгоритма.
    /// </summary>
    private void UpdateUI()
    {
        // Обновляем числовые показатели
        Generation = Engine.CurrentGeneration;
        BestFitness = Engine.BestChromosome?.Fitness ?? 0;     // ?. на случай если ещё нет лучшей
        BestPath = Engine.BestChromosome?.GetPathString() ?? "";
        CurrentStepName = Engine.StepNames[Engine.CurrentStep];

        // Обновляем таблицу хромосом (DataGrid)
        Rows.Clear();

        // Сортируем хромосомы по fitness (лучшие — сверху)
        var sorted = Engine.Population.OrderBy(c => c.Fitness).ToList();

        // Заполняем таблицу строками
        for (int i = 0; i < sorted.Count; i++)
        {
            Rows.Add(new ChromosomeRow
            {
                Index = i + 1,                            // Номер (начиная с 1)
                Genes = sorted[i].GetGenesString(),       // Гены в формате [0, 3, 2, 5]
                Fitness = sorted[i].Fitness,              // Значение fitness
                Path = sorted[i].GetPathString()          // Эффективный путь (без повторов)
            });
        }

        // Уведомляем MainWindow о необходимости перерисовать граф
        GraphChanged?.Invoke();
    }

    /// <summary>
    /// Открывает окно «О программе» (модальное диалоговое окно).
    /// </summary>
    private void ShowAbout()
    {
        var about = new Views.AboutWindow();
        about.ShowDialog();  // ShowDialog — модальное окно (блокирует основное до закрытия)
    }
}

/// <summary>
/// Вспомогательный класс — строка таблицы хромосом для DataGrid.
///
/// Каждый объект ChromosomeRow представляет одну строку в таблице:
/// номер, гены, fitness и путь. Привязывается к DataGrid через Binding.
/// </summary>
public class ChromosomeRow
{
    /// <summary>Порядковый номер хромосомы в таблице (1, 2, 3, ...)</summary>
    public int Index { get; set; }

    /// <summary>Строковое представление генов, например "[0, 3, 2, 5]"</summary>
    public string Genes { get; set; } = "";

    /// <summary>Значение приспособленности (сумма весов рёбер маршрута)</summary>
    public int Fitness { get; set; }

    /// <summary>Эффективный путь без повторяющихся узлов, например "0→3→2→5"</summary>
    public string Path { get; set; } = "";
}
