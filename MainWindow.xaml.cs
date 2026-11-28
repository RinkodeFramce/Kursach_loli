using System;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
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
    private const double BaseHeight = 230;

    private Forms.NotifyIcon? _notifyIcon;
    private Forms.ToolStripMenuItem? _trayAnimMenu;
    private WardrobeWindow? _wardrobeWindow;
    private BitmapImage? _pixelHeartSource;
    private BitmapImage? _appleSource;
    private BitmapImage? _cookieSource;
    private BitmapImage? _cakeSource;
    private BitmapImage? _zzzSource;

    private Storyboard? _bubbleFloatStoryboard;
    private Storyboard? _heartPulseStoryboard;

    // Детектор поглаживания мышью
    private DateTime _lastStrokeTime = DateTime.MinValue;
    private double _lastStrokeX = 0;
    private int _strokeDirection = 0;
    private int _strokeCount = 0;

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
        AffectionManager.Instance.StatsChanged += () => OnStateChanged(_controller.CurrentState);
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
        _pixelHeartSource = LoadBitmapSafe("pack://application:,,,/Assets/pixel_heart.png");
        _appleSource = LoadBitmapSafe("pack://application:,,,/Assets/food_apple.png");
        _cookieSource = LoadBitmapSafe("pack://application:,,,/Assets/food_cookie.png");
        _cakeSource = LoadBitmapSafe("pack://application:,,,/Assets/food_cake.png");
        _zzzSource = LoadBitmapSafe("pack://application:,,,/Assets/sleep_zzz.png");

        ResetToTaskbar();
        InitTrayIcon();

        // Загружаем и применяем настройки приложения
        SettingsManager.Instance.SettingsChanged += ApplySettings;
        ApplySettings();

        var activeSkin = SkinCatalogManager.Instance.ActiveSkin;
        SpriteSheetManager.Instance.SetActiveSkin(activeSkin);
        if (activeSkin != null && !activeSkin.Id.Equals("loli_default", StringComparison.OrdinalIgnoreCase))
        {
            MenuCurrentSkin.Header = $"👗 Наряд: {activeSkin.Name}";
        }

        _controller.Start();
    }

    private static BitmapImage? LoadBitmapSafe(string packUri)
    {
        try
        {
            return new BitmapImage(new Uri(packUri, UriKind.RelativeOrAbsolute));
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Ошибка загрузки {packUri}: {ex.Message}");
            return null;
        }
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

        var petItem = new Forms.ToolStripMenuItem("❤️ Погладить", null, (s, ev) => _controller.Pet());
        petItem.Font = new System.Drawing.Font(petItem.Font, System.Drawing.FontStyle.Bold);
        trayMenu.Items.Add(petItem);

        var feedMenu = new Forms.ToolStripMenuItem("🍴 Покормить");
        feedMenu.DropDownItems.Add("🍎 Сочное яблоко", null, (s, ev) => _controller.Feed("apple"));
        feedMenu.DropDownItems.Add("🍪 Сладкое печенье", null, (s, ev) => _controller.Feed("cookie"));
        feedMenu.DropDownItems.Add("🎂 Кусочек торта", null, (s, ev) => _controller.Feed("cake"));
        trayMenu.Items.Add(feedMenu);

        var wardrobeItem = new Forms.ToolStripMenuItem("👗 Гардероб (Каталог скинов)", null, (s, ev) =>
        {
            Dispatcher.Invoke(OpenWardrobe);
        });
        wardrobeItem.Font = new System.Drawing.Font(wardrobeItem.Font, System.Drawing.FontStyle.Bold);
        trayMenu.Items.Add(wardrobeItem);

        var sleepItem = new Forms.ToolStripMenuItem("💤 Уложить спать / Разбудить", null, (s, ev) => _controller.ToggleSleep());
        trayMenu.Items.Add(sleepItem);

        var wishTestItem = new Forms.ToolStripMenuItem("🌸 Проверить желание (Тест)", null, (s, ev) => _controller.TriggerWishForTest());
        trayMenu.Items.Add(wishTestItem);
        trayMenu.Items.Add(new Forms.ToolStripSeparator());

        var showHideItem = new Forms.ToolStripMenuItem("Показать / Скрыть", null, (s, ev) => ToggleVisibility());
        trayMenu.Items.Add(showHideItem);

        var resetPosItem = new Forms.ToolStripMenuItem("Посадить на панель задач", null, (s, ev) =>
        {
            if (this.Visibility != Visibility.Visible) this.Visibility = Visibility.Visible;
            ResetToTaskbar();
        });
        trayMenu.Items.Add(resetPosItem);

        // Меню анимаций в трее (динамически обновляется по уровням)
        _trayAnimMenu = new Forms.ToolStripMenuItem("Анимации");
        trayMenu.Opening += (s, ev) => UpdateTrayAnimationsMenu();
        UpdateTrayAnimationsMenu();
        trayMenu.Items.Add(_trayAnimMenu);

        // Меню масштаба в трее
        var sizeMenu = new Forms.ToolStripMenuItem("Размер");
        foreach (var p in new[] { (50, 0.5), (75, 0.75), (100, 1.0), (125, 1.25), (150, 1.5), (200, 2.0) })
        {
            double scale = p.Item2;
            sizeMenu.DropDownItems.Add($"{p.Item1}%", null, (s, ev) => SetScale(scale));
        }
        trayMenu.Items.Add(sizeMenu);

        var settingsItem = new Forms.ToolStripMenuItem("⚙️ Настройки...", null, (s, ev) =>
        {
            Dispatcher.Invoke(OpenSettings);
        });
        settingsItem.Font = new System.Drawing.Font(settingsItem.Font, System.Drawing.FontStyle.Bold);
        trayMenu.Items.Add(settingsItem);

        var mirrorItem = new Forms.ToolStripMenuItem("↔️ Направление: 4/3 (Влево)", null, (s, ev) =>
        {
            if (s is Forms.ToolStripMenuItem mi)
            {
                bool next = !SettingsManager.Instance.Settings.IsMirrored;
                SettingsManager.Instance.UpdateIsMirrored(next);
                mi.Checked = next;
                Dispatcher.Invoke(ApplySettings);
            }
        })
        {
            Checked = SettingsManager.Instance.Settings.IsMirrored
        };
        trayMenu.Items.Add(mirrorItem);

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

        trayMenu.Opening += (s, ev) =>
        {
            mirrorItem.Checked = SettingsManager.Instance.Settings.IsMirrored;
            topmostItem.Checked = this.Topmost;
        };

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

    public void SetWishBubble(bool visible)
    {
        if (visible)
        {
            WishBubbleGrid.Visibility = Visibility.Visible;
            StartWishAnimations();
            _notifyIcon?.ShowBalloonTip(3000, "🌸 Loli_doll", "Она хочет, чтобы её погладили! ❤️", Forms.ToolTipIcon.Info);
        }
        else
        {
            WishBubbleGrid.Visibility = Visibility.Collapsed;
            StopWishAnimations();
        }
        OnStateChanged(_controller.CurrentState);
    }

    private void StartWishAnimations()
    {
        if (_bubbleFloatStoryboard != null) return;

        // Покачивание облачка вверх-вниз
        var floatAnim = new DoubleAnimation
        {
            From = 0,
            To = -6,
            Duration = TimeSpan.FromSeconds(1.2),
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever,
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
        };
        _bubbleFloatStoryboard = new Storyboard();
        _bubbleFloatStoryboard.Children.Add(floatAnim);
        Storyboard.SetTarget(floatAnim, WishBubbleGrid);
        Storyboard.SetTargetProperty(floatAnim, new PropertyPath("(UIElement.RenderTransform).(TranslateTransform.Y)"));
        _bubbleFloatStoryboard.Begin();

        // Пульсация сердечка
        var pulseX = new DoubleAnimation
        {
            From = 1.0,
            To = 1.25,
            Duration = TimeSpan.FromSeconds(0.55),
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever,
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
        };
        var pulseY = new DoubleAnimation
        {
            From = 1.0,
            To = 1.25,
            Duration = TimeSpan.FromSeconds(0.55),
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever,
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
        };
        _heartPulseStoryboard = new Storyboard();
        _heartPulseStoryboard.Children.Add(pulseX);
        _heartPulseStoryboard.Children.Add(pulseY);
        Storyboard.SetTarget(pulseX, WishHeartImage);
        Storyboard.SetTargetProperty(pulseX, new PropertyPath("(UIElement.RenderTransform).(ScaleTransform.ScaleX)"));
        Storyboard.SetTarget(pulseY, WishHeartImage);
        Storyboard.SetTargetProperty(pulseY, new PropertyPath("(UIElement.RenderTransform).(ScaleTransform.ScaleY)"));
        _heartPulseStoryboard.Begin();
    }

    private void StopWishAnimations()
    {
        _bubbleFloatStoryboard?.Stop();
        _bubbleFloatStoryboard = null;
        _heartPulseStoryboard?.Stop();
        _heartPulseStoryboard = null;
    }

    private void WishBubble_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        e.Handled = true;
        _controller.Pet();
    }

    private void MenuPet_Click(object sender, RoutedEventArgs e)
    {
        _controller.Pet();
    }

    private void MenuTestWish_Click(object sender, RoutedEventArgs e)
    {
        _controller.TriggerWishForTest();
    }

    private void PetImage_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed) return;

        System.Windows.Point pt = e.GetPosition(PetImage);

        // Область головы: Y от 55 до 125, X от 55 до 140
        if (pt.Y >= 55 && pt.Y <= 125 && pt.X >= 55 && pt.X <= 140)
        {
            var now = DateTime.Now;
            if ((now - _lastStrokeTime).TotalSeconds > 1.4)
            {
                _strokeCount = 0;
            }

            double dx = pt.X - _lastStrokeX;
            if (Math.Abs(dx) > 12)
            {
                int newDir = (dx > 0) ? 1 : -1;
                if (newDir != _strokeDirection && _strokeDirection != 0)
                {
                    _strokeCount++;
                    _lastStrokeTime = now;

                    // Сердечки появляются только спустя 3-4 поглаживания
                    if (_strokeCount == 3)
                    {
                        // Первое сердечко появляется ровно на 3-м поглаживании
                        SpawnSingleFloatingHeart(pt.X, 68 + pt.Y, scale: 0.85);
                    }
                    else if (_strokeCount >= 4)
                    {
                        // На 4-м поглаживании - полноценный взрыв сердечек и довольное мурчание
                        _strokeCount = 0;
                        _controller.Pet();
                    }
                }
                _strokeDirection = newDir;
                _lastStrokeX = pt.X;
            }
        }
    }

    public void SpawnHeartsBurst()
    {
        Random rnd = new Random();
        for (int i = 0; i < 7; i++)
        {
            double startX = 97 + rnd.Next(-30, 30);
            double startY = 120 + rnd.Next(-15, 15);
            double delaySec = i * 0.08;
            SpawnSingleFloatingHeart(startX, startY, scale: 0.9 + rnd.NextDouble() * 0.4, delaySec);
        }
    }

    public void SpawnSingleFloatingHeart(double startX, double startY, double scale = 1.0, double delaySec = 0)
    {
        if (_pixelHeartSource == null) return;

        System.Windows.Controls.Image heart = new System.Windows.Controls.Image
        {
            Width = 18 * scale,
            Height = 15 * scale,
            Source = _pixelHeartSource,
            IsHitTestVisible = false,
            Opacity = 1.0,
            RenderTransformOrigin = new System.Windows.Point(0.5, 0.5)
        };
        RenderOptions.SetBitmapScalingMode(heart, BitmapScalingMode.NearestNeighbor);
        RenderOptions.SetEdgeMode(heart, EdgeMode.Aliased);

        TranslateTransform tt = new TranslateTransform(0, 0);
        ScaleTransform st = new ScaleTransform(0.7, 0.7);
        TransformGroup tg = new TransformGroup();
        tg.Children.Add(st);
        tg.Children.Add(tt);
        heart.RenderTransform = tg;

        Canvas.SetLeft(heart, startX - (heart.Width / 2.0));
        Canvas.SetTop(heart, startY - (heart.Height / 2.0));
        HeartsCanvas.Children.Add(heart);

        Random rnd = new Random();
        double targetY = -(45 + rnd.Next(20, 50));
        double targetX = rnd.Next(-25, 25);

        DoubleAnimation animY = new DoubleAnimation
        {
            From = 0,
            To = targetY,
            Duration = TimeSpan.FromSeconds(1.4),
            BeginTime = TimeSpan.FromSeconds(delaySec),
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
        };

        DoubleAnimation animX = new DoubleAnimation
        {
            From = 0,
            To = targetX,
            Duration = TimeSpan.FromSeconds(1.4),
            BeginTime = TimeSpan.FromSeconds(delaySec),
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
        };

        DoubleAnimation animScale = new DoubleAnimation
        {
            From = 0.7,
            To = 1.2,
            Duration = TimeSpan.FromSeconds(0.4),
            BeginTime = TimeSpan.FromSeconds(delaySec)
        };

        DoubleAnimation animFade = new DoubleAnimation
        {
            From = 1.0,
            To = 0.0,
            Duration = TimeSpan.FromSeconds(0.6),
            BeginTime = TimeSpan.FromSeconds(delaySec + 0.8)
        };

        animFade.Completed += (s, e) =>
        {
            HeartsCanvas.Children.Remove(heart);
        };

        tt.BeginAnimation(TranslateTransform.YProperty, animY);
        tt.BeginAnimation(TranslateTransform.XProperty, animX);
        st.BeginAnimation(ScaleTransform.ScaleXProperty, animScale);
        st.BeginAnimation(ScaleTransform.ScaleYProperty, animScale);
        heart.BeginAnimation(UIElement.OpacityProperty, animFade);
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

    private void MenuFeed_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuItem item && item.Tag is string foodType)
        {
            _controller.Feed(foodType);
        }
    }

    private void MenuSleepToggle_Click(object sender, RoutedEventArgs e)
    {
        _controller.ToggleSleep();
    }

    private void MenuMusicReaction_Click(object sender, RoutedEventArgs e)
    {
        AudioMonitor.Instance.IsEnabled = MenuMusicReaction.IsChecked;
    }

    private void MenuTypingReaction_Click(object sender, RoutedEventArgs e)
    {
        TypingMonitor.Instance.IsEnabled = MenuTypingReaction.IsChecked;
    }

    private void MenuSkinHelp_Click(object sender, RoutedEventArgs e)
    {
        _notifyIcon?.ShowBalloonTip(3000, "🌸 Смена скина", "Перетащите любой файл skin.png или chibi-spritesheet.png прямо на окно питомца!", Forms.ToolTipIcon.Info);
    }

    private void Window_DragOver(object sender, System.Windows.DragEventArgs e)
    {
        if (e.Data.GetDataPresent(System.Windows.DataFormats.FileDrop))
        {
            e.Effects = System.Windows.DragDropEffects.Copy;
        }
        else
        {
            e.Effects = System.Windows.DragDropEffects.None;
        }
        e.Handled = true;
    }

    private void Window_Drop(object sender, System.Windows.DragEventArgs e)
    {
        if (e.Data.GetDataPresent(System.Windows.DataFormats.FileDrop))
        {
            string[] files = (string[])e.Data.GetData(System.Windows.DataFormats.FileDrop);
            if (files != null && files.Length > 0)
            {
                string file = files[0];
                if (file.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                {
                    ApplyDroppedSkinFile(file);
                }
            }
        }
    }

    private void MenuWardrobe_Click(object sender, RoutedEventArgs e)
    {
        OpenWardrobe();
    }

    public void OpenWardrobe()
    {
        if (_wardrobeWindow == null || !_wardrobeWindow.IsLoaded)
        {
            _wardrobeWindow = new WardrobeWindow(this);
            _wardrobeWindow.Closed += (s, ev) => _wardrobeWindow = null;
            _wardrobeWindow.Show();
        }
        else
        {
            _wardrobeWindow.Activate();
            if (_wardrobeWindow.WindowState == WindowState.Minimized)
                _wardrobeWindow.WindowState = WindowState.Normal;
        }
    }

    public void ApplySkinFromWardrobe(SkinItem skin)
    {
        if (skin == null) return;

        // 1. Устанавливаем скин в менеджере спрайтов
        SpriteSheetManager.Instance.SetActiveSkin(skin);

        // 2. Уведомление
        ShowNotification("👗 Новый наряд!", $"Девочка надела: «{skin.Name}»! ✨");

        // 3. Обновляем статус
        MenuCurrentSkin.Header = $"👗 Наряд: {skin.Name}";

        // 4. Сразу переключаем анимацию, чтобы персонаж на рабочем столе мгновенно сменил вид!
        _controller.ChangeState(new SittingIdleState(_controller));
        _controller.PlayCustomAnimation("joy", $"Примерила наряд: {skin.Name}! ✨", 2);

        SpawnHeartsBurst();
    }

    private void ApplyDroppedSkinFile(string filePath)
    {
        try
        {
            using (var bmp = new System.Drawing.Bitmap(filePath))
            {
                if (bmp.Width > 1000)
                {
                    string dest = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "chibi-custom-spritesheet.png");
                    File.Copy(filePath, dest, true);
                    ShowNotification("🌸 Новый наряд!", "Полноценный спрайтшит успешно загружен!");
                    _controller.PlayCustomAnimation("dance", "Примеряет новый наряд! ✨", 2);
                }
                else
                {
                    var imported = SkinCatalogManager.Instance.ImportSkinFile(filePath);
                    if (imported != null)
                    {
                        ApplySkinFromWardrobe(imported);
                    }
                    else
                    {
                        ShowNotification("🌸 Скин Minecraft", "Скин сохранен в гардероб!");
                    }
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Ошибка применения скина: {ex.Message}");
        }
    }

    public void SpawnFoodAnimation(string foodType)
    {
        BitmapImage? src = foodType switch
        {
            "apple" => _appleSource,
            "cookie" => _cookieSource,
            "cake" => _cakeSource,
            _ => _appleSource
        };
        if (src == null) return;

        System.Windows.Controls.Image food = new System.Windows.Controls.Image
        {
            Width = 26,
            Height = 26,
            Source = src,
            IsHitTestVisible = false
        };
        RenderOptions.SetBitmapScalingMode(food, BitmapScalingMode.NearestNeighbor);
        RenderOptions.SetEdgeMode(food, EdgeMode.Aliased);

        TranslateTransform tt = new TranslateTransform(0, 0);
        ScaleTransform st = new ScaleTransform(1.0, 1.0);
        TransformGroup tg = new TransformGroup();
        tg.Children.Add(st);
        tg.Children.Add(tt);
        food.RenderTransform = tg;

        Canvas.SetLeft(food, 97 - 13);
        Canvas.SetTop(food, 35);
        HeartsCanvas.Children.Add(food);

        DoubleAnimation animY = new DoubleAnimation
        {
            From = 0,
            To = 95,
            Duration = TimeSpan.FromSeconds(0.6),
            EasingFunction = new BounceEase { Bounces = 1, Bounciness = 2, EasingMode = EasingMode.EaseOut }
        };

        DoubleAnimation animScale = new DoubleAnimation
        {
            From = 1.0,
            To = 0.0,
            Duration = TimeSpan.FromSeconds(0.35),
            BeginTime = TimeSpan.FromSeconds(0.65)
        };

        animScale.Completed += (s, e) =>
        {
            HeartsCanvas.Children.Remove(food);
        };

        tt.BeginAnimation(TranslateTransform.YProperty, animY);
        st.BeginAnimation(ScaleTransform.ScaleXProperty, animScale);
        st.BeginAnimation(ScaleTransform.ScaleYProperty, animScale);
    }

    public void SpawnFoodCrumbs()
    {
        Random rnd = new Random();
        for (int i = 0; i < 6; i++)
        {
            double startX = 97 + rnd.Next(-18, 18);
            double startY = 135 + rnd.Next(-6, 6);
            SpawnSingleFloatingHeart(startX, startY, scale: 0.55, delaySec: i * 0.04);
        }
    }

    public void SpawnZzzParticle()
    {
        if (_zzzSource == null) return;

        System.Windows.Controls.Image zzz = new System.Windows.Controls.Image
        {
            Width = 22,
            Height = 18,
            Source = _zzzSource,
            IsHitTestVisible = false,
            Opacity = 0.95
        };
        RenderOptions.SetBitmapScalingMode(zzz, BitmapScalingMode.NearestNeighbor);

        TranslateTransform tt = new TranslateTransform(0, 0);
        zzz.RenderTransform = tt;

        Canvas.SetLeft(zzz, 105);
        Canvas.SetTop(zzz, 120);
        HeartsCanvas.Children.Add(zzz);

        DoubleAnimation animY = new DoubleAnimation
        {
            From = 0,
            To = -55,
            Duration = TimeSpan.FromSeconds(2.0),
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseOut }
        };

        DoubleAnimation animX = new DoubleAnimation
        {
            From = 0,
            To = 14,
            Duration = TimeSpan.FromSeconds(2.0),
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
        };

        DoubleAnimation animFade = new DoubleAnimation
        {
            From = 0.95,
            To = 0.0,
            Duration = TimeSpan.FromSeconds(0.8),
            BeginTime = TimeSpan.FromSeconds(1.2)
        };

        animFade.Completed += (s, e) =>
        {
            HeartsCanvas.Children.Remove(zzz);
        };

        tt.BeginAnimation(TranslateTransform.YProperty, animY);
        tt.BeginAnimation(TranslateTransform.XProperty, animX);
        zzz.BeginAnimation(UIElement.OpacityProperty, animFade);
    }

    public void SpawnLevelUpFanfare(int newLevel)
    {
        _notifyIcon?.ShowBalloonTip(4000, "⭐ НОВЫЙ УРОВЕНЬ ДРУЖБЫ!", $"Поздравляем! Питомец теперь: {AffectionManager.Instance.FriendshipTitle} (Ур. {newLevel})! Открыты новые анимации!", Forms.ToolTipIcon.Info);
        SpawnHeartsBurst();
        SpawnHeartsBurst();
    }

    private void OnStateChanged(IPetState state)
    {
        string wishNote = _controller.IsWishing ? " [Хочет ласки! ❤️]" : "";
        string hapBar = AffectionManager.Instance.GetHappinessBar();
        string lvlTitle = AffectionManager.Instance.FriendshipTitle;
        int lvl = AffectionManager.Instance.Level;

        string activeSkinName = SkinCatalogManager.Instance.ActiveSkin?.Name ?? "Оригинал";
        MenuCurrentSkin.Header = $"👗 Наряд: {activeSkinName}";
        MenuStatus.Header = $"Состояние: {state.Name}{wishNote}";
        MenuAffection.Header = $"💖 {hapBar} | Ур. {lvl} ({lvlTitle}) {AffectionManager.Instance.GetProgressString()}";
        MenuExpInfo.Header = (lvl >= 5) ? "Опыт: МАКСИМАЛЬНЫЙ УРОВЕНЬ 👑" : $"Опыт: {AffectionManager.Instance.Experience} / {AffectionManager.Instance.ExpForNextLevel} XP";
        MenuSleepItem.Header = (_controller.CurrentState is SleepingState) ? "⏰ Разбудить" : "💤 Уложить спать";

        // Полностью удаляем всплывающий тултип при наведении на персонажа
        PetImage.ToolTip = null;

        UpdateAnimationMenuState();

        if (_notifyIcon != null)
        {
            string notifyText = $"🌸 Loli_doll | {hapBar} | Ур. {lvl}";
            _notifyIcon.Text = notifyText.Substring(0, Math.Min(63, notifyText.Length));
        }
    }

    public void ShowNotification(string title, string message, Forms.ToolTipIcon icon = Forms.ToolTipIcon.Info)
    {
        _notifyIcon?.ShowBalloonTip(3000, title, message, icon);
    }

    private void MenuResetProgress_Click(object sender, RoutedEventArgs e)
    {
        AffectionManager.Instance.ResetProgress();
        ShowNotification("🔄 Прогресс сброшен", "Уровень дружбы сброшен до 1 (Знакомый).");
        OnStateChanged(_controller.CurrentState);
    }

    private void UpdateAnimationMenuState()
    {
        int level = AffectionManager.Instance.Level;

        UpdateGroup(MenuLvl1Group, 1, "🌸 Уровень 1 (Знакомый)");
        UpdateGroup(MenuLvl2Group, 2, "🌸 Уровень 2 (Приятель)");
        UpdateGroup(MenuLvl3Group, 3, "⭐ Уровень 3 (Хороший друг)");
        UpdateGroup(MenuLvl4Group, 4, "💖 Уровень 4 (Лучший друг)");
        UpdateGroup(MenuLvl5Group, 5, "👑 Уровень 5 (Родная душа)");

        void UpdateGroup(MenuItem? group, int reqLvl, string groupTitle)
        {
            if (group == null) return;
            bool isGroupUnlocked = level >= reqLvl;
            group.Header = isGroupUnlocked ? groupTitle : $"🔒 {groupTitle} (Нужен Ур. {reqLvl})";

            foreach (var itemObj in group.Items)
            {
                if (itemObj is MenuItem mi && mi.Tag is string tag)
                {
                    mi.IsEnabled = isGroupUnlocked;
                    string baseName = AffectionManager.GetAnimationDisplayName(tag);
                    mi.Header = isGroupUnlocked ? baseName : $"🔒 {baseName}";
                }
            }
        }
    }

    private void UpdateTrayAnimationsMenu()
    {
        if (_trayAnimMenu == null) return;
        _trayAnimMenu.DropDownItems.Clear();

        int level = AffectionManager.Instance.Level;

        var tiers = new[]
        {
            (1, "🌸 Уровень 1 (Знакомый)", new[] { ("sit", "Сесть"), ("standtall", "Потянуться"), ("wave", "Помахать"), ("sulk", "Засмущаться"), ("nod", "Кивнуть"), ("eat", "Кушать"), ("love", "Любовь") }),
            (2, "🌸 Уровень 2 (Приятель)", new[] { ("happysway", "Покачивание"), ("joy", "Радость"), ("bounce", "Подпрыгнуть"), ("spin", "Покружиться") }),
            (3, "⭐ Уровень 3 (Хороший друг)", new[] { ("dance", "Танец"), ("clap", "Аплодисменты"), ("spotlight", "Внимание"), ("bow", "Поклон") }),
            (4, "💖 Уровень 4 (Лучший друг)", new[] { ("cheer", "Поддержка"), ("celebrate", "Праздник"), ("piglindance", "Танец пиглина"), ("drinkpotion", "Зелье") }),
            (5, "👑 Уровень 5 (Родная душа)", new[] { ("totem", "Тотем"), ("goldenapple", "Золотое яблоко"), ("levelup", "Level Up"), ("rainbowgallop", "Радужный бег") }),
        };

        foreach (var (reqLvl, title, clips) in tiers)
        {
            bool unlocked = level >= reqLvl;
            var subMenu = new Forms.ToolStripMenuItem(unlocked ? title : $"🔒 {title} (Ур. {reqLvl})");
            foreach (var (clip, name) in clips)
            {
                var item = new Forms.ToolStripMenuItem(unlocked ? name : $"🔒 {name}", null, (s, ev) =>
                {
                    _controller.PlayCustomAnimation(clip, name, 2);
                })
                {
                    Enabled = unlocked
                };
                subMenu.DropDownItems.Add(item);
            }
            _trayAnimMenu.DropDownItems.Add(subMenu);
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

    private void MenuView34Toggle_Click(object sender, RoutedEventArgs e)
    {
        bool use34 = MenuView34Toggle.IsChecked;
        SettingsManager.Instance.UpdateUse34View(use34);
        ApplySettings();
        _controller.ChangeState(new SittingIdleState(_controller));
        ShowNotification("📐 Ракурс чиби", use34 ? "Включен 3/4 View (nogard.dev стиль) ✨" : "Включен плоский 2D фас 🎀");
    }

    private void MenuViewMirrorToggle_Click(object sender, RoutedEventArgs e)
    {
        bool mirrored = MenuViewMirrorToggle.IsChecked;
        SettingsManager.Instance.UpdateIsMirrored(mirrored);
        ApplySettings();
        ShowNotification("↔️ Направление взгляда", mirrored ? "Включен 4/3 View (смотрит влево / отзеркалено) 🎀" : "Включен 3/4 View (смотрит вправо) ✨");
    }

    private void MenuSettings_Click(object sender, RoutedEventArgs e)
    {
        OpenSettings();
    }

    private SettingsWindow? _settingsWindow;
    public void OpenSettings()
    {
        if (_settingsWindow != null && _settingsWindow.IsLoaded)
        {
            _settingsWindow.Activate();
            if (_settingsWindow.WindowState == WindowState.Minimized)
                _settingsWindow.WindowState = WindowState.Normal;
            return;
        }

        _settingsWindow = new SettingsWindow(this);
        _settingsWindow.Closed += (s, e) => _settingsWindow = null;
        _settingsWindow.Show();
    }

    public void ApplySettings()
    {
        var settings = SettingsManager.Instance.Settings;

        // 1. Масштаб
        SetScale(settings.Scale);

        // 2. Поверх окон
        this.Topmost = settings.Topmost;
        if (MenuTopmost != null) MenuTopmost.IsChecked = settings.Topmost;

        // 3. Ракурс 3/4 View
        SpriteSheetManager.Instance.Use34View = settings.Use34View;
        if (MenuView34Toggle != null) MenuView34Toggle.IsChecked = settings.Use34View;

        // 4. Отражение 3/4 ⟷ 4/3 View
        if (PetImageFlipTransform != null)
        {
            PetImageFlipTransform.ScaleX = settings.IsMirrored ? -1.0 : 1.0;
        }
        if (MenuViewMirrorToggle != null)
        {
            MenuViewMirrorToggle.IsChecked = settings.IsMirrored;
        }

        // 5. Интеграция с Windows
        AudioMonitor.Instance.IsEnabled = settings.MusicReaction;
        if (MenuMusicReaction != null) MenuMusicReaction.IsChecked = settings.MusicReaction;

        TypingMonitor.Instance.IsEnabled = settings.TypingReaction;
        if (MenuTypingReaction != null) MenuTypingReaction.IsChecked = settings.TypingReaction;
    }

    public void ResetPosition()
    {
        if (this.Visibility != Visibility.Visible) this.Visibility = Visibility.Visible;
        ResetToTaskbar();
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
