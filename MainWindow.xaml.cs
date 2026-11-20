using System;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Forms = System.Windows.Forms;
using Loli_doll.Core;
using Loli_doll.States;

namespace Loli_doll;

public partial class MainWindow : Window
{
    private readonly PetController _controller;
    private double _shakeOffset = 0;
    private double _currentScale = 1.0;
    private const double BaseWidth = 195;
    private const double BaseHeight = 185;

    private Forms.NotifyIcon? _notifyIcon;

    // Win32 константы для полного скрытия из Alt+Tab и Win+Tab (Task View)
    private const int GWL_EXSTYLE = -20;
    private const int WS_EX_TOOLWINDOW = 0x00000080;

    [DllImport("user32.dll", EntryPoint = "GetWindowLong")]
    private static extern int GetWindowLong32(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtr")]
    private static extern IntPtr GetWindowLongPtr64(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", EntryPoint = "SetWindowLong")]
    private static extern int SetWindowLong32(IntPtr hWnd, int nIndex, int dwNewLong);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtr")]
    private static extern IntPtr SetWindowLongPtr64(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

    public double WindowTop
    {
        get => this.Top;
        set => this.Top = value;
    }

    public double WindowLeft
    {
        get => this.Left;
        set => this.Left = value;
    }

    public double WindowHeight => this.Height;

    public MainWindow()
    {
        InitializeComponent();
        _controller = new PetController(this);
        _controller.StateChanged += OnStateChanged;
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        // Применяем WS_EX_TOOLWINDOW: окно полностью исчезает из Alt+Tab и Win+Tab
        IntPtr hwnd = new WindowInteropHelper(this).Handle;
        long exStyle = (IntPtr.Size == 8)
            ? GetWindowLongPtr64(hwnd, GWL_EXSTYLE).ToInt64()
            : GetWindowLong32(hwnd, GWL_EXSTYLE);

        long newExStyle = exStyle | WS_EX_TOOLWINDOW;

        if (IntPtr.Size == 8)
            SetWindowLongPtr64(hwnd, GWL_EXSTYLE, new IntPtr(newExStyle));
        else
            SetWindowLong32(hwnd, GWL_EXSTYLE, (int)newExStyle);
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        ResetToTaskbar();
        InitTrayIcon();
        _controller.Start();
    }

    private void InitTrayIcon()
    {
        _notifyIcon = new Forms.NotifyIcon
        {
            Text = "🌸 Loli_doll",
            Visible = true
        };

        // Загрузка иконки
        try
        {
            var uri = new Uri("pack://application:,,,/Assets/app_icon.ico");
            var streamInfo = System.Windows.Application.GetResourceStream(uri);
            if (streamInfo != null)
            {
                using var stream = streamInfo.Stream;
                _notifyIcon.Icon = new System.Drawing.Icon(stream);
            }
            else
            {
                string diskPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "app_icon.ico");
                if (File.Exists(diskPath))
                    _notifyIcon.Icon = new System.Drawing.Icon(diskPath);
                else
                    _notifyIcon.Icon = System.Drawing.SystemIcons.Application;
            }
        }
        catch
        {
            _notifyIcon.Icon = System.Drawing.SystemIcons.Application;
        }

        // Контекстное меню в системном трее
        var trayMenu = new Forms.ContextMenuStrip();

        var titleItem = new Forms.ToolStripMenuItem("🌸 Loli_doll") { Enabled = false };
        titleItem.Font = new System.Drawing.Font(titleItem.Font, System.Drawing.FontStyle.Bold);
        trayMenu.Items.Add(titleItem);
        trayMenu.Items.Add(new Forms.ToolStripSeparator());

        var showHideItem = new Forms.ToolStripMenuItem("Показать / Скрыть", null, (s, ev) => ToggleVisibility());
        trayMenu.Items.Add(showHideItem);

        var resetPosItem = new Forms.ToolStripMenuItem("Посадить на панель задач", null, (s, ev) =>
        {
            if (this.Visibility != Visibility.Visible) this.Visibility = Visibility.Visible;
            ResetToTaskbar();
        });
        trayMenu.Items.Add(resetPosItem);

        // Меню анимаций в трее
        var animMenu = new Forms.ToolStripMenuItem("Анимации");
        animMenu.DropDownItems.Add("Сесть (Sit)", null, (s, ev) => _controller.PlayCustomAnimation("sit", "Села", 1));
        animMenu.DropDownItems.Add("Помахать ручкой (Wave)", null, (s, ev) => _controller.PlayCustomAnimation("wave", "Машет ручкой", 2));
        animMenu.DropDownItems.Add("Танец (Dance)", null, (s, ev) => _controller.PlayCustomAnimation("dance", "Танцует", 3));
        animMenu.DropDownItems.Add("Покачивание (Happy Sway)", null, (s, ev) => _controller.PlayCustomAnimation("happysway", "Покачивается", 2));
        animMenu.DropDownItems.Add("Порадоваться (Joy)", null, (s, ev) => _controller.PlayCustomAnimation("joy", "Радуется", 2));
        animMenu.DropDownItems.Add("Потянуться (Stand Tall)", null, (s, ev) => _controller.PlayCustomAnimation("standtall", "Потянулась", 1));
        animMenu.DropDownItems.Add("Засмущаться (Sulk)", null, (s, ev) => _controller.PlayCustomAnimation("sulk", "Засмущалась", 1));
        trayMenu.Items.Add(animMenu);

        // Меню масштаба в трее
        var sizeMenu = new Forms.ToolStripMenuItem("Размер");
        foreach (var p in new[] { (50, 0.5), (75, 0.75), (100, 1.0), (125, 1.25), (150, 1.5), (200, 2.0) })
        {
            double scale = p.Item2;
            sizeMenu.DropDownItems.Add($"{p.Item1}%", null, (s, ev) => SetScale(scale));
        }
        trayMenu.Items.Add(sizeMenu);

        var topmostItem = new Forms.ToolStripMenuItem("Поверх всех окон", null, (s, ev) =>
        {
            if (s is Forms.ToolStripMenuItem mi)
            {
                mi.Checked = !mi.Checked;
                this.Topmost = mi.Checked;
                MenuTopmost.IsChecked = mi.Checked;
            }
        })
        {
            Checked = this.Topmost
        };
        trayMenu.Items.Add(topmostItem);

        trayMenu.Items.Add(new Forms.ToolStripSeparator());
        trayMenu.Items.Add("Выход", null, (s, ev) => ExitApp());

        _notifyIcon.ContextMenuStrip = trayMenu;

        // Двойной клик по иконке в трее переключает видимость
        _notifyIcon.DoubleClick += (s, ev) => ToggleVisibility();
    }

    private void ToggleVisibility()
    {
        if (this.Visibility == Visibility.Visible)
        {
            this.Visibility = Visibility.Collapsed;
        }
        else
        {
            this.Visibility = Visibility.Visible;
            ResetToTaskbar();
            this.Activate();
        }
    }

    public void UpdateSprite(ImageSource source)
    {
        PetImage.Source = source;
    }

    public void UpdateSprite(string uri)
    {
        try
        {
            var bitmap = new BitmapImage(new Uri(uri, UriKind.RelativeOrAbsolute));
            PetImage.Source = bitmap;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Ошибка загрузки спрайта: {ex.Message}");
        }
    }

    public void SetAngerMark(bool visible)
    {
        AngerMarkImage.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
    }

    public void ApplyShake(double offset)
    {
        this.Left += ((offset * _currentScale) - _shakeOffset);
        _shakeOffset = offset * _currentScale;
    }

    public void SetScale(double newScale)
    {
        newScale = Math.Round(Math.Clamp(newScale, 0.4, 2.5), 2);
        if (Math.Abs(_currentScale - newScale) < 0.01) return;

        double oldBottom = this.Top + this.Height;
        double oldCenterX = this.Left + this.Width / 2.0;

        _currentScale = newScale;

        PetScaleTransform.ScaleX = _currentScale;
        PetScaleTransform.ScaleY = _currentScale;

        this.Width = BaseWidth * _currentScale;
        this.Height = BaseHeight * _currentScale;

        this.Top = oldBottom - this.Height;
        this.Left = oldCenterX - this.Width / 2.0;

        OnStateChanged(_controller.CurrentState);
    }

    private void Window_MouseWheel(object sender, MouseWheelEventArgs e)
    {
        double step = (e.Delta > 0) ? 0.15 : -0.15;
        SetScale(_currentScale + step);
    }

    private void MenuScale_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuItem item && item.Tag is string tagStr && double.TryParse(tagStr, CultureInfo.InvariantCulture, out double scale))
        {
            SetScale(scale);
        }
    }

    private void MenuPlayAnim_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuItem item && item.Tag is string clipName)
        {
            string header = item.Header?.ToString() ?? clipName;
            _controller.PlayCustomAnimation(clipName, header, 2);
        }
    }

    private void OnStateChanged(IPetState state)
    {
        string statusText = $"🌸 Loli_doll\nСостояние: {state.Name}\nРазмер: {(int)(_currentScale * 100)}%\nЛКМ: Поднять\nКолесико: Изменить размер\nПКМ: Меню";
        MenuStatus.Header = $"Состояние: {state.Name} (Размер: {(int)(_currentScale * 100)}%)";
        PetImage.ToolTip = statusText;

        if (_notifyIcon != null)
        {
            _notifyIcon.Text = $"🌸 Loli_doll ({(int)(_currentScale * 100)}%)".Substring(0, Math.Min(63, $"🌸 Loli_doll ({(int)(_currentScale * 100)}%)".Length));
        }
    }

    private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed)
        {
            _controller.StartDragging();
            try
            {
                DragMove();
            }
            finally
            {
                _controller.StopDragging();
            }
        }
    }

    private void MenuResetPos_Click(object sender, RoutedEventArgs e)
    {
        ResetToTaskbar();
    }

    private void MenuHideToTray_Click(object sender, RoutedEventArgs e)
    {
        this.Visibility = Visibility.Collapsed;
        _notifyIcon?.ShowBalloonTip(1500, "🌸 Loli_doll", "Персонаж спрятан в системный трей. Кликните дважды, чтобы вернуть.", Forms.ToolTipIcon.Info);
    }

    private void MenuTopmost_Click(object sender, RoutedEventArgs e)
    {
        this.Topmost = MenuTopmost.IsChecked;
    }

    private void MenuExit_Click(object sender, RoutedEventArgs e)
    {
        ExitApp();
    }

    private void ExitApp()
    {
        if (_notifyIcon != null)
        {
            _notifyIcon.Visible = false;
            _notifyIcon.Dispose();
        }
        System.Windows.Application.Current.Shutdown();
    }

    private void Window_Closed(object? sender, EventArgs e)
    {
        if (_notifyIcon != null)
        {
            _notifyIcon.Visible = false;
            _notifyIcon.Dispose();
        }
    }

    public void ResetToTaskbar()
    {
        var workArea = SystemParameters.WorkArea;
        this.Left = workArea.Right - this.Width - 120;
        this.Top = workArea.Bottom - this.Height;
    }
}
