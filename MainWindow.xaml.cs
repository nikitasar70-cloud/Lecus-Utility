using LecusUtility.Services;
using System.Diagnostics;
using System.Data;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace LecusUtility;

public partial class MainWindow : Window
{
    private readonly LocalAiService ai = new();
    private readonly Dictionary<string, Button> navButtons = new();
    private StackPanel? aiMessages;
    private TextBox? aiInput;
    private TextBlock? resultText;
    private TextBox? detailsBox;
    private string currentPage = "Главная";
    private DataGrid? systemGrid;
    private TextBox? systemSearch;
    private TextBlock? systemStatus;
    private string systemKind = "processes";
    private DataTable? systemTable;
    private DataGrid? diskGrid;
    private TextBlock? diskStatus;
    private readonly Brush accent = new SolidColorBrush(Color.FromRgb(155, 92, 255));
    private readonly Brush muted = new SolidColorBrush(Color.FromRgb(169, 157, 187));

    public MainWindow()
    {
        InitializeComponent();
        BuildNavigation();
        ShowPage("Главная");
        Closed += (_, _) => ai.Dispose();
    }

    private void BuildNavigation()
    {
        string[] names = ["Главная", "Сканирование", "Система", "Безопасность", "Инструменты", "Диски", "LECUS AI", "Оптимизация", "Установка ОС"];
        string[] icons = ["⌂", "⌕", "▦", "◇", "⚙", "▤", "✦", "⇧", "↓"];
        for (int i = 0; i < names.Length; i++)
        {
            var b = new Button { Content = new TextBlock { Text = $"{icons[i]}     {names[i]}", FontSize = 13 }, HorizontalContentAlignment = HorizontalAlignment.Left, Background = Brushes.Transparent, Foreground = muted, Margin = new Thickness(0, 2, 0, 2), Padding = new Thickness(14, 12, 8, 12), Tag = names[i] };
            b.Click += (_, _) => ShowPage((string)b.Tag);
            navButtons[names[i]] = b; NavPanel.Children.Add(b);
        }
    }

    private void ShowPage(string name)
    {
        currentPage = name;
        foreach (var item in navButtons) { item.Value.Background = item.Key == name ? new SolidColorBrush(Color.FromRgb(48, 30, 72)) : Brushes.Transparent; item.Value.Foreground = item.Key == name ? Brushes.White : muted; }
        PageHost.Content = name switch
        {
            "Главная" => HomePage(), "Сканирование" => ScanPage(), "Система" => SystemPage(),
            "Безопасность" => SecurityPage(), "Инструменты" => ToolsPage(), "Диски" => DiskPage(),
            "LECUS AI" => AiPage(), "Оптимизация" => OptimizationPage(), "Установка ОС" => OsPage(), _ => HomePage()
        };
    }

    private StackPanel PageBase(string eyebrow, string title, string subtitle)
    {
        var root = new StackPanel();
        root.Children.Add(Txt(eyebrow.ToUpperInvariant(), 10, "#A77BE2", true));
        root.Children.Add(Txt(title, 30, "#F7F1FF", true, new Thickness(0, 7, 0, 4)));
        root.Children.Add(Txt(subtitle, 13, "#A99DBB", false, new Thickness(0, 0, 0, 22)));
        return root;
    }
    private TextBlock Txt(string text, double size = 14, string color = "#F5F0FF", bool bold = false, Thickness? margin = null) => new() { Text = text, FontSize = size, Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color)), FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal, Margin = margin ?? new Thickness(0, 0, 0, 6), TextWrapping = TextWrapping.Wrap };
    private Border Card(string title, string description, UIElement content)
    {
        var stack = new StackPanel(); stack.Children.Add(Txt(title, 17, "#F4EDFF", true)); stack.Children.Add(Txt(description, 12, "#A99DBB", false, new Thickness(0, 4, 0, 14))); stack.Children.Add(content);
        return new Border { Background = new SolidColorBrush(Color.FromRgb(21, 15, 33)), BorderBrush = new SolidColorBrush(Color.FromRgb(44, 31, 62)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(16), Padding = new Thickness(20), Margin = new Thickness(0, 0, 0, 14), Child = stack };
    }
    private Button Btn(string text, Action action, bool primary = true)
    {
        var b = new Button { Content = text, Background = primary ? new SolidColorBrush(Color.FromRgb(104, 55, 158)) : new SolidColorBrush(Color.FromRgb(42, 32, 55)), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 4, 8, 0), MinWidth = 110 };
        b.Click += (_, _) => action(); return b;
    }
    private UIElement HomePage()
    {
        var p = PageBase("Control center / Windows", "LECUS UTILITY", "Единый центр диагностики, обслуживания и управления Windows.");
        var hero = new Border { CornerRadius = new CornerRadius(22), Padding = new Thickness(30), Background = new LinearGradientBrush(Color.FromRgb(42, 22, 66), Color.FromRgb(17, 12, 27), 0), Margin = new Thickness(0, 0, 0, 18) };
        var h = new StackPanel(); h.Children.Add(Txt("LECUS", 48, "#FFFFFF", true)); h.Children.Add(Txt("UTILITY", 36, "#C18AFF", true)); h.Children.Add(Txt("PRECISION TOOLS FOR YOUR WINDOWS PC", 10, "#B9A7D2", true, new Thickness(0, 12, 0, 0))); hero.Child = h; p.Children.Add(hero);
        var grid = new UniformGrid { Columns = 2 };
        grid.Children.Add(Card("Быстрая диагностика", "Проверь системные файлы и сетевое подключение.", Btn("Открыть диагностику", () => ShowPage("Инструменты"))));
        grid.Children.Add(Card("Локальный помощник", "Чат с локальной моделью Qwen без облачной отправки запросов.", Btn("Открыть LECUS AI", () => ShowPage("LECUS AI"))));
        grid.Children.Add(Card("Состояние системы", "Процессы, характеристики ПК и накопители.", Btn("Сведения о ПК", () => ShowPage("Система"), false)));
        grid.Children.Add(Card("Настройка Windows", "Переключатели нескольких пользовательских настроек.", Btn("Открыть оптимизацию", () => ShowPage("Оптимизация"), false)));
        p.Children.Add(grid); return p;
    }
    private UIElement ScanPage()
    {
        var p = PageBase("Security / scan", "Сканирование", "Проверка выбранных папок Microsoft Defender и управление обнаружениями.");
        var path = new TextBox { Text = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), Margin = new Thickness(0, 0, 0, 10), Padding = new Thickness(9), Background = new SolidColorBrush(Color.FromRgb(15, 11, 23)), Foreground = Brushes.White };
        var output = Txt("Выбери папку и запусти проверку.", 12, "#CFC4DE");
        var threats = new DataGrid { Height = 260, AutoGenerateColumns = true, IsReadOnly = true, SelectionMode = DataGridSelectionMode.Single, Background = new SolidColorBrush(Color.FromRgb(15, 11, 23)), Foreground = Brushes.White, RowBackground = new SolidColorBrush(Color.FromRgb(21, 15, 33)), AlternatingRowBackground = new SolidColorBrush(Color.FromRgb(29, 21, 42)) };
        var row = new WrapPanel();
        row.Children.Add(Btn("Выбрать папку", () => { var d = new Microsoft.Win32.OpenFolderDialog(); if (d.ShowDialog() == true) path.Text = d.FolderName; }, false));
        row.Children.Add(Btn("Запустить проверку", async () => { try { output.Text = "Defender выполняет проверку…"; string result = await LegacyWindowsFeatures.RunPowerShellAsync("Start-MpScan -ScanType CustomScan -ScanPath '" + path.Text.Replace("'", "''") + "'; 'Проверка завершена'"); output.Text = result; await RefreshThreats(threats); } catch (Exception ex) { output.Text = ex.Message; } }));
        row.Children.Add(Btn("Обновить обнаружения", async () => await RefreshThreats(threats), false));
        p.Children.Add(Card("Проверка выбранной папки", "Обнаруженные угрозы не удаляются автоматически.", new StackPanel { Children = { path, row, output } }));
        var actions = new WrapPanel();
        actions.Children.Add(Btn("Открыть расположение файла", () => { if (threats.SelectedItem is DataRowView r) { string res = Convert.ToString(r["Resources"]) ?? ""; string file = System.Text.RegularExpressions.Regex.Match(res, "[A-Za-z]:\\[^;\\r\\n]+", System.Text.RegularExpressions.RegexOptions.IgnoreCase).Value; if (File.Exists(file)) Process.Start(new ProcessStartInfo("explorer.exe", "/select,\"" + file + "\"") { UseShellExecute = true }); else MessageBox.Show("Defender не предоставил доступный путь к файлу."); } }, false));
        actions.Children.Add(Btn("Удалить выбранный файл…", () => { if (threats.SelectedItem is not DataRowView r) return; string res = Convert.ToString(r["Resources"]) ?? ""; string file = System.Text.RegularExpressions.Regex.Match(res, "[A-Za-z]:\\[^;\\r\\n]+", System.Text.RegularExpressions.RegexOptions.IgnoreCase).Value.Trim(); if (!File.Exists(file)) { MessageBox.Show("Путь к файлу недоступен."); return; } if (MessageBox.Show("Удалить файл?\n" + file + "\n\nУбедись, что это не нужный тебе файл.", "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes) { try { File.Delete(file); MessageBox.Show("Файл удалён."); } catch (Exception ex) { MessageBox.Show(ex.Message, "Не удалось удалить"); } } }, false));
        actions.Children.Add(Btn("Удалить угрозу через Defender", async () => { if (threats.SelectedItem is not DataRowView r) return; string id = Convert.ToString(r["ThreatID"]) ?? ""; if (string.IsNullOrWhiteSpace(id)) return; if (MessageBox.Show("Передать Microsoft Defender команду удаления выбранной угрозы?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return; try { output.Text = await LegacyWindowsFeatures.ActionAsync("scan", "remove", new[] { id }); await RefreshThreats(threats); } catch (Exception ex) { output.Text = ex.Message; } }));
        p.Children.Add(Card("Обнаруженные угрозы", "Выбери запись, чтобы открыть расположение или попросить Defender обработать угрозу.", new StackPanel { Children = { threats, actions } }));
        _ = RefreshThreats(threats); return p;
    }

    private async Task RefreshThreats(DataGrid grid)
    {
        try { var table = await LegacyWindowsFeatures.QueryAsync("threats"); grid.ItemsSource = table.DefaultView; }
        catch (Exception ex) { MessageBox.Show("Не удалось получить историю обнаружений Defender: " + ex.Message, "LECUS UTILITY"); }
    }

    private UIElement SystemPage()
    {
        var p = PageBase("System / live control", "Мониторинг и управление", "Интерактивные списки Windows. Действия с процессами и системными компонентами требуют подтверждения.");
        var nav = new WrapPanel { Margin = new Thickness(0, 0, 0, 12) };
        var views = new (string, string)[] { ("Процессы", "processes"), ("Службы", "services"), ("Задания", "tasks"), ("Автозагрузка", "startup"), ("Система", "system"), ("Видеокарта", "gpu"), ("Защита", "security") };
        foreach (var view in views) nav.Children.Add(Btn(view.Item1, () => LoadSystemView(view.Item2), view.Item2 == "processes"));
        p.Children.Add(nav);
        systemSearch = new TextBox { Height = 36, FontSize = 13, Margin = new Thickness(0, 0, 0, 8), Background = new SolidColorBrush(Color.FromRgb(15, 11, 23)), Foreground = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(65, 45, 88)), Padding = new Thickness(10), ToolTip = "Поиск по текущему списку" };
        systemSearch.TextChanged += (_, _) => { if (systemTable != null) ApplySystemFilter(); };
        p.Children.Add(systemSearch);
        systemGrid = new DataGrid { Height = 460, AutoGenerateColumns = true, IsReadOnly = true, CanUserSortColumns = true, CanUserResizeColumns = true, SelectionMode = DataGridSelectionMode.Single, Background = new SolidColorBrush(Color.FromRgb(15, 11, 23)), Foreground = Brushes.White, RowBackground = new SolidColorBrush(Color.FromRgb(21, 15, 33)), AlternatingRowBackground = new SolidColorBrush(Color.FromRgb(29, 21, 42)), BorderBrush = new SolidColorBrush(Color.FromRgb(44, 31, 62)), GridLinesVisibility = DataGridGridLinesVisibility.Horizontal };
        p.Children.Add(Card("Данные Windows", "Нажми заголовок столбца для сортировки. Поиск фильтрует текущую таблицу.", systemGrid));
        systemStatus = Txt("Загружаю процессы…", 12, "#C9B6DD"); p.Children.Add(systemStatus);
        LoadSystemView("processes");
        return p;
    }

    private async void LoadSystemView(string kind)
    {
        systemKind = kind;
        if (systemStatus != null) systemStatus.Text = "Получаю данные Windows…";
        if (systemGrid != null) systemGrid.ItemsSource = null;
        try
        {
            systemTable = await LegacyWindowsFeatures.QueryAsync(kind);
            if (systemGrid != null) systemGrid.ItemsSource = systemTable.DefaultView;
            if (systemStatus != null) systemStatus.Text = $"Раздел: {kind} • Записей: {systemTable.Rows.Count} • Обновлено: {DateTime.Now:T}";
            if (systemGrid != null) BuildSystemContextMenu();
        }
        catch (Exception ex) { if (systemStatus != null) systemStatus.Text = "Ошибка получения данных: " + ex.Message; }
    }

    private void ApplySystemFilter()
    {
        if (systemTable == null || systemGrid == null) return;
        string term = systemSearch?.Text.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(term)) { systemGrid.ItemsSource = systemTable.DefaultView; return; }
        var filtered = systemTable.Clone();
        foreach (DataRow row in systemTable.Rows)
            if (string.Join(" ", row.ItemArray).Contains(term, StringComparison.OrdinalIgnoreCase)) filtered.ImportRow(row);
        systemGrid.ItemsSource = filtered.DefaultView;
        if (systemStatus != null) systemStatus.Text = $"Найдено: {filtered.Rows.Count} из {systemTable.Rows.Count}";
    }

    private void BuildSystemContextMenu()
    {
        if (systemGrid == null) return;
        var menu = new ContextMenu();
        void Add(string title, string action) { var item = new MenuItem { Header = title }; item.Click += async (_, _) => await RunSelectedSystemAction(action); menu.Items.Add(item); }
        if (systemKind == "processes") { Add("Завершить процесс", "stop"); Add("Открыть расположение файла", "open"); }
        if (systemKind == "services") { Add("Запустить службу", "start"); Add("Остановить службу", "stop"); }
        if (systemKind == "tasks") { Add("Запустить задание", "run"); Add("Включить задание", "enable"); Add("Отключить задание", "disable"); }
        if (systemKind == "startup") Add("Отключить автозагрузку (с резервной копией)", "disable");
        systemGrid.ContextMenu = menu;
    }

    private async Task RunSelectedSystemAction(string action)
    {
        if (systemGrid?.SelectedItem is not DataRowView row) return;
        string Get(string name) => systemTable?.Columns.Contains(name) == true ? Convert.ToString(row[name]) ?? "" : "";
        if (action == "open")
        {
            string path = Get("ExecutablePath");
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) { MessageBox.Show("Путь к файлу недоступен.", "LECUS UTILITY"); return; }
            Process.Start(new ProcessStartInfo("explorer.exe", "/select,\"" + path + "\"") { UseShellExecute = true }); return;
        }
        if (systemKind == "processes" && int.TryParse(Get("ProcessId"), out int selectedPid) && selectedPid == Environment.ProcessId) { MessageBox.Show("Нельзя завершить саму LECUS UTILITY."); return; }
        string title = action switch { "stop" when systemKind == "processes" => "Завершить процесс?", "start" => "Запустить службу?", "stop" => "Остановить службу?", "disable" => "Отключить задание?", "enable" => "Включить задание?", "run" => "Запустить задание?", _ => "Изменить автозагрузку?" };
        string label = systemKind == "processes" ? Get("Name") + " (PID " + Get("ProcessId") + ")" : Get("DisplayName") + Get("TaskName") + Get("Name");
        if (MessageBox.Show($"{title}\n{label}\n\nПродолжить?", "Подтверждение LECUS", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
        try
        {
            string[] values = systemKind switch
            {
                "processes" => new[] { Get("ProcessId") },
                "services" => new[] { Get("Name") },
                "tasks" => new[] { Get("TaskName"), Get("TaskPath") },
                "startup" => new[] { Get("Name") },
                _ => Array.Empty<string>()
            };
            StatusText.Text = "ВЫПОЛНЯЕТСЯ ОПЕРАЦИЯ";
            string result = await LegacyWindowsFeatures.ActionAsync(systemKind, action, values);
            MessageBox.Show(result, "LECUS UTILITY", MessageBoxButton.OK, MessageBoxImage.Information);
            LoadSystemView(systemKind);
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Операция не выполнена", MessageBoxButton.OK, MessageBoxImage.Error); }
        finally { StatusText.Text = "СИСТЕМА ГОТОВА"; }
    }

    private UIElement SecurityPage()
    {
        var p = PageBase("Security / status", "Безопасность", "Состояние встроенной защиты Windows.");
        var result = Txt("Нажми кнопку, чтобы запросить состояние Microsoft Defender.", 13, "#D9CDE8");
        p.Children.Add(Card("Microsoft Defender", "Получение состояния антивирусной защиты.", new StackPanel { Children = { Btn("Проверить состояние", async () => { result.Text = await RunPowerShell("Get-MpComputerStatus | Select-Object AMServiceEnabled,AntivirusEnabled,RealTimeProtectionEnabled,AntivirusSignatureLastUpdated | Format-List"); }), result } })); return p;
    }
    private UIElement ToolsPage()
    {
        var p = PageBase("Diagnostics / maintenance", "Инструменты", "Понятная диагностика Windows без всплывающих консольных окон.");
        resultText = Txt("Выбери проверку. Результат появится здесь.", 13, "#E4D9F0"); detailsBox = new TextBox { IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Height = 220, Background = new SolidColorBrush(Color.FromRgb(12, 9, 18)), Foreground = new SolidColorBrush(Color.FromRgb(190, 174, 211)) };
        p.Children.Add(Card("Проверка системных файлов (SFC)", "Запускает sfc /scannow с запросом UAC. Проверка может занять продолжительное время.", Btn("Запустить SFC", async () => await ShowToolResult(await WindowsTools.RunSfcAsync()))));
        p.Children.Add(Card("Диагностика сети", "Показывает адаптер, IPv4, шлюз, DNS и доступность интернета.", Btn("Проверить сеть", () => ShowToolResult(WindowsTools.NetworkDiagnostics()))));
        p.Children.Add(Card("Восстановление хранилища компонентов", "Запускает DISM /Online /Cleanup-Image /RestoreHealth с повышением прав.", Btn("Запустить DISM", async () => await ShowToolResult(await RunElevatedTool("DISM.exe", "/Online /Cleanup-Image /RestoreHealth")))));
        p.Children.Add(Card("Дополнительные инструменты", "Очистка временных файлов текущего пользователя и сетевые команды Windows.", new WrapPanel { Children = { Btn("Очистить временные файлы", async () => { if (MessageBox.Show("Удалить содержимое временной папки пользователя? Открытые файлы будут пропущены.", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return; try { string r = await LegacyWindowsFeatures.RunPowerShellAsync("$p=$env:TEMP;$n=0;Get-ChildItem -LiteralPath $p -Force -ErrorAction SilentlyContinue | ForEach-Object { try { Remove-Item -LiteralPath $_.FullName -Recurse -Force -ErrorAction Stop;$n++ } catch {} };\"Удалено элементов: $n\""); await ShowToolResult(new ToolResult(true, "Очистка временных файлов", "Операция завершена.", r)); } catch (Exception ex) { await ShowToolResult(new ToolResult(false, "Очистка временных файлов", ex.Message)); } }), Btn("Сбросить DNS", async () => await ShowToolResult(new ToolResult(true, "Сброс DNS", await LegacyWindowsFeatures.RunPowerShellAsync("ipconfig.exe /flushdns")))), Btn("Сведения IP", async () => await ShowToolResult(new ToolResult(true, "Конфигурация IP", await LegacyWindowsFeatures.RunPowerShellAsync("ipconfig.exe /all"))), false) } }));
        p.Children.Add(Card("Результат диагностики", "Краткий итог и подробности выполнения.", new StackPanel { Children = { resultText, detailsBox } })); return p;
    }
    private UIElement DiskPage()
    {
        var p = PageBase("Storage / volumes", "Управление дисками", "Сведения о томах, рекомендации и штатная оптимизация Windows.");
        diskGrid = new DataGrid { Height = 330, AutoGenerateColumns = true, IsReadOnly = true, SelectionMode = DataGridSelectionMode.Single, Background = new SolidColorBrush(Color.FromRgb(15, 11, 23)), Foreground = Brushes.White, RowBackground = new SolidColorBrush(Color.FromRgb(21, 15, 33)), AlternatingRowBackground = new SolidColorBrush(Color.FromRgb(29, 21, 42)), BorderBrush = new SolidColorBrush(Color.FromRgb(44, 31, 62)) };
        p.Children.Add(Card("Тома и разделы", "Выбери том для просмотра сведений или оптимизации. Разметка и форматирование не выполняются.", diskGrid));
        var actions = new WrapPanel(); actions.Children.Add(Btn("Обновить", LoadDisks)); actions.Children.Add(Btn("Оптимизировать выбранный диск", OptimizeSelectedDisk)); actions.Children.Add(Btn("Рекомендации по хранилищу", ShowDiskRecommendations, false)); p.Children.Add(actions);
        diskStatus = Txt("Получаю список томов…", 12, "#C9B6DD"); p.Children.Add(diskStatus); LoadDisks(); return p;
    }

    private async void LoadDisks()
    {
        try { var table = await LegacyWindowsFeatures.QueryAsync("volumes"); if (diskGrid != null) diskGrid.ItemsSource = table.DefaultView; if (diskStatus != null) diskStatus.Text = $"Томов: {table.Rows.Count}"; }
        catch { var fallback = WindowsTools.GetVolumes(); if (diskGrid != null) diskGrid.ItemsSource = fallback.Select(x => new { Сведения = x }).ToList(); }
    }
    private async void OptimizeSelectedDisk()
    {
        if (diskGrid?.SelectedItem is not DataRowView row || !row.Row.Table.Columns.Contains("DeviceID")) { MessageBox.Show("Выбери том в таблице.", "LECUS UTILITY"); return; }
        string drive = (Convert.ToString(row["DeviceID"]) ?? "").Trim().TrimEnd(':');
        if (drive.Length != 1 || !char.IsLetter(drive[0])) { MessageBox.Show("Для выбранного тома не определена буква."); return; }
        if (MessageBox.Show($"Запустить штатную оптимизацию тома {drive}:? Windows сама выберет подходящую операцию для SSD или HDD.", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
        try { if (diskStatus != null) diskStatus.Text = "Оптимизация выполняется…"; string result = await LegacyWindowsFeatures.ActionAsync("disks", "optimize", new[] { drive }); if (diskStatus != null) diskStatus.Text = result; }
        catch (Exception ex) { if (diskStatus != null) diskStatus.Text = ex.Message; }
    }
    private void ShowDiskRecommendations()
    {
        var lines = DriveInfo.GetDrives().Where(d => d.IsReady).Select(d => $"{d.Name} — свободно {d.AvailableFreeSpace / 1073741824d:0.0} ГБ из {d.TotalSize / 1073741824d:0.0} ГБ ({100d * d.AvailableFreeSpace / d.TotalSize:0.0}%)");
        MessageBox.Show(string.Join(Environment.NewLine, lines), "Рекомендации по хранилищу");
    }

    private UIElement AiPage()
    {
        var p = PageBase("Local intelligence / private", "LECUS AI", "Локальный помощник на Qwen 2.5 3B. Модель запускается на этом компьютере.");
        var panel = new Border { Background = new SolidColorBrush(Color.FromRgb(15, 11, 24)), BorderBrush = new SolidColorBrush(Color.FromRgb(45, 31, 64)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(16), Padding = new Thickness(16) };
        var layout = new DockPanel(); aiInput = new TextBox { Height = 46, VerticalContentAlignment = VerticalAlignment.Center, Text = "Напиши сообщение…", Margin = new Thickness(0, 12, 10, 0) };
        var send = Btn("Отправить", SendAiMessage); var inputRow = new DockPanel(); DockPanel.SetDock(send, Dock.Right); inputRow.Children.Add(send); inputRow.Children.Add(aiInput); DockPanel.SetDock(inputRow, Dock.Bottom); layout.Children.Add(inputRow);
        var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Height = 390 }; aiMessages = new StackPanel(); scroll.Content = aiMessages; layout.Children.Add(scroll); panel.Child = layout;
        AddAiMessage("LECUS AI", "Привет! Я локальный помощник. При первом запуске потребуется скачать модель примерно 2 ГБ.");
        p.Children.Add(Card("Локальный чат", "Первая загрузка требует интернета. Последующие запросы обрабатываются локально.", panel));
        p.Children.Add(Card("Модель", "Qwen 2.5 3B Instruct • GGUF Q4_K_M • CPU runtime", Btn("Проверить / загрузить модель", async () => { AddAiMessage("Система", "Проверяю модель и загружаю её при необходимости…"); try { await ai.LoadAsync(new Progress<double>(v => Dispatcher.Invoke(() => StatusText.Text = $"ЗАГРУЗКА МОДЕЛИ {v:P0}"))); StatusText.Text = "LECUS AI ГОТОВ"; AddAiMessage("LECUS AI", "Модель загружена и готова к работе."); } catch (Exception ex) { AddAiMessage("Ошибка", "Не удалось загрузить модель: " + ex.Message); } })));
        return p;
    }
    private void AddAiMessage(string who, string text)
    {
        if (aiMessages is null) return;
        var b = new Border { Background = new SolidColorBrush(who == "LECUS AI" ? Color.FromRgb(39, 25, 57) : Color.FromRgb(24, 19, 33)), CornerRadius = new CornerRadius(12), Padding = new Thickness(13), Margin = new Thickness(0, 0, 0, 9) };
        var s = new StackPanel(); s.Children.Add(Txt(who, 10, "#C18AFF", true)); s.Children.Add(Txt(text, 13, "#F0E9F8", false, new Thickness(0, 4, 0, 0))); b.Child = s; aiMessages.Children.Add(b);
    }
    private async void SendAiMessage()
    {
        string prompt = aiInput?.Text.Trim() ?? ""; if (string.IsNullOrWhiteSpace(prompt) || prompt == "Напиши сообщение…") return;
        AddAiMessage("Вы", prompt); aiInput!.Clear(); AddAiMessage("LECUS AI", "Думаю…");
        try { string? local = await TryLocalAiCommand(prompt); string answer = local ?? await ai.AskAsync(prompt); if (aiMessages!.Children.Count > 0) aiMessages.Children.RemoveAt(aiMessages.Children.Count - 1); AddAiMessage("LECUS AI", answer); }
        catch (Exception ex) { if (aiMessages!.Children.Count > 0) aiMessages.Children.RemoveAt(aiMessages.Children.Count - 1); AddAiMessage("Ошибка", ex.Message); }
    }
    private async Task<string?> TryLocalAiCommand(string prompt)
    {
        string q = prompt.ToLowerInvariant();
        if (new[] { "нагрузк", "процессор", "оперативн", "процессы", "cpu", "память", "ram" }.Any(q.Contains))
        {
            var table = await LegacyWindowsFeatures.QueryAsync("processes");
            var top = table.Rows.Cast<DataRow>().OrderByDescending(r => double.TryParse(Convert.ToString(r["MemoryMB"]), out var m) ? m : 0).Take(8);
            double total = GC.GetGCMemoryInfo().TotalAvailableMemoryBytes / 1073741824d;
            return "Топ процессов по используемой памяти:\n" + string.Join("\n", top.Select(r => $"{r["Name"]} — {r["MemoryMB"]} МБ (PID {r["ProcessId"]})")) + $"\n\nЛогических потоков CPU: {Environment.ProcessorCount}\nДоступная приложению память: {total:0.0} ГБ";
        }
        if (new[] { "версия windows", "какая windows", "информация о системе" }.Any(q.Contains)) return WindowsTools.GetSystemSummary();
        if (new[] { "временн", "temp", "очисти мусор" }.Any(q.Contains)) return "Очистка временных файлов доступна во вкладке «Инструменты». Перед запуском приложение просит подтверждение.";
        return null;
    }

    private UIElement OptimizationPage()
    {
        var p = PageBase("Windows / user preferences", "Оптимизация", "Переключатели пользовательских настроек. Системные службы и Defender не отключаются.");
        var game = new CheckBox { Content = "Включить Windows Game Mode", IsChecked = ReadRegDword(@"HKEY_CURRENT_USER\Software\Microsoft\GameBar", "AllowAutoGameMode", 0) == 1 };
        var dvr = new CheckBox { Content = "Отключить запись Game DVR", IsChecked = ReadRegDword(@"HKEY_CURRENT_USER\System\GameConfigStore", "GameDVR_Enabled", 1) == 0 };
        var visual = new CheckBox { Content = "Режим производительности визуальных эффектов", IsChecked = ReadRegDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\VisualEffects", "VisualFXSetting", 0) == 2, Margin = new Thickness(0, 6, 0, 0) };
        var apply = Btn("Применить выбранные настройки", () => { try { string backupDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LecusUtility"); Directory.CreateDirectory(backupDir); string backupFile = Path.Combine(backupDir, "optimization_backup.txt"); if (!File.Exists(backupFile)) File.WriteAllText(backupFile, "AllowAutoGameMode=" + ReadRegDword(@"HKEY_CURRENT_USER\Software\Microsoft\GameBar", "AllowAutoGameMode", 0) + Environment.NewLine + "GameDVR_Enabled=" + ReadRegDword(@"HKEY_CURRENT_USER\System\GameConfigStore", "GameDVR_Enabled", 1) + Environment.NewLine + "VisualFXSetting=" + ReadRegDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\VisualEffects", "VisualFXSetting", 0)); Microsoft.Win32.Registry.SetValue(@"HKEY_CURRENT_USER\Software\Microsoft\GameBar", "AllowAutoGameMode", game.IsChecked == true ? 1 : 0, Microsoft.Win32.RegistryValueKind.DWord); Microsoft.Win32.Registry.SetValue(@"HKEY_CURRENT_USER\System\GameConfigStore", "GameDVR_Enabled", dvr.IsChecked == true ? 0 : 1, Microsoft.Win32.RegistryValueKind.DWord); Microsoft.Win32.Registry.SetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\VisualEffects", "VisualFXSetting", visual.IsChecked == true ? 2 : 0, Microsoft.Win32.RegistryValueKind.DWord); MessageBox.Show("Настройки применены. Для некоторых изменений может потребоваться перезапуск приложения или выход из учётной записи.", "LECUS UTILITY"); } catch (Exception ex) { MessageBox.Show(ex.Message, "Не удалось применить"); } });
        p.Children.Add(Card("Игровые настройки", "Изменяются только параметры текущего пользователя. Перед применением проверь выбранные значения.", new StackPanel { Children = { game, dvr, visual, apply, Btn("Восстановить исходные настройки", RestoreOptimizationBackup, false) } })); return p;
    }
    private void RestoreOptimizationBackup()
    {
        string f = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LecusUtility", "optimization_backup.txt");
        if (!File.Exists(f)) { MessageBox.Show("Резервная копия ещё не создана."); return; }
        if (MessageBox.Show("Вернуть значения реестра, сохранённые перед первым изменением?", "Восстановление", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
        try
        {
            foreach (string line in File.ReadAllLines(f))
            {
                var parts = line.Split('=', 2); if (parts.Length != 2 || !int.TryParse(parts[1], out int value)) continue;
                string key = parts[0] switch { "AllowAutoGameMode" => @"HKEY_CURRENT_USER\Software\Microsoft\GameBar", "GameDVR_Enabled" => @"HKEY_CURRENT_USER\System\GameConfigStore", "VisualFXSetting" => @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\VisualEffects", _ => "" };
                if (key.Length > 0) Microsoft.Win32.Registry.SetValue(key, parts[0], value, Microsoft.Win32.RegistryValueKind.DWord);
            }
            File.Delete(f); MessageBox.Show("Исходные значения восстановлены.");
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Не удалось восстановить"); }
    }

    private UIElement OsPage()
    {
        var p = PageBase("Operating systems / official sources", "Установка ОС", "Официальные страницы загрузки. Lecus не форматирует диск и не переустанавливает ОС самостоятельно.");
        p.Children.Add(Card("Windows 11", "Скачать официальный ISO или средство создания установочного носителя Microsoft.", Btn("Открыть Microsoft", () => OpenUrl("https://www.microsoft.com/software-download/windows11"))));
        p.Children.Add(Card("Ubuntu Linux", "Скачать официальный образ Ubuntu Desktop.", Btn("Открыть Ubuntu", () => OpenUrl("https://ubuntu.com/download/desktop"))));
        p.Children.Add(Txt("Важно: создание загрузочной флешки может удалить все данные на выбранном USB-накопителе. Перед такой операцией нужна отдельная проверка выбранного устройства.", 12, "#C9B6DD")); return p;
    }
    private async Task ShowToolResult(ToolResult r)
    {
        if (resultText is not null) resultText.Text = r.Title + " — " + r.Message;
        if (detailsBox is not null) detailsBox.Text = r.Details;
        StatusText.Text = r.Success ? "ПРОВЕРКА ЗАВЕРШЕНА" : "ТРЕБУЕТСЯ ВНИМАНИЕ";
    }
    private static int ReadRegDword(string key, string name, int fallback) { try { return Convert.ToInt32(Microsoft.Win32.Registry.GetValue(key, name, fallback)); } catch { return fallback; } }
    private static void OpenUrl(string url) => Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
    private static async Task<ToolResult> RunDefenderScan(string path)
    {
        string escaped = path.Replace("'", "''"); string output = await RunPowerShell($"Start-MpScan -ScanType CustomScan -ScanPath '{escaped}'; Get-MpThreatDetection | Select-Object ThreatName,Resources,InitialDetectionTime | Format-List");
        return new ToolResult(true, "Microsoft Defender", "Запрос сканирования передан Defender. Проверь историю защиты Windows для найденных угроз.", output);
    }
    private static async Task<string> RunPowerShell(string command)
    {
        var psi = new ProcessStartInfo("powershell.exe", "-NoProfile -ExecutionPolicy Bypass -Command \"$OutputEncoding=[Console]::OutputEncoding=[System.Text.UTF8Encoding]::new(); " + command.Replace("\"", "`\"") + "\"") { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true, StandardOutputEncoding = System.Text.Encoding.UTF8, StandardErrorEncoding = System.Text.Encoding.UTF8 };
        using var p = Process.Start(psi)!; string stdout = await p.StandardOutput.ReadToEndAsync(); string stderr = await p.StandardError.ReadToEndAsync(); await p.WaitForExitAsync(); return string.IsNullOrWhiteSpace(stderr) ? stdout : stdout + Environment.NewLine + stderr;
    }
    private static async Task<ToolResult> RunElevatedTool(string exe, string args)
    {
        try { var psi = new ProcessStartInfo("powershell.exe", "-NoProfile -Command \"$child=Start-Process -FilePath '" + exe + "' -ArgumentList '" + args + "' -Verb RunAs -Wait -PassThru; exit $child.ExitCode\"") { UseShellExecute = false, CreateNoWindow = true, WindowStyle = ProcessWindowStyle.Hidden }; using var p = Process.Start(psi)!; await p.WaitForExitAsync(); return new ToolResult(p.ExitCode == 0, exe, "Процесс завершён. Код возврата оболочки: " + p.ExitCode, "Для подробного отчёта используйте журнал DISM в C:\\Windows\\Logs\\DISM\\dism.log."); } catch (Exception ex) { return new ToolResult(false, exe, ex.Message); }
    }
}
