using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using Loli_doll.Core;

using Color = System.Windows.Media.Color;
using Brushes = System.Windows.Media.Brushes;
using Button = System.Windows.Controls.Button;
using RadioButton = System.Windows.Controls.RadioButton;
using MessageBox = System.Windows.MessageBox;
using MouseEventArgs = System.Windows.Input.MouseEventArgs;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;
using SaveFileDialog = Microsoft.Win32.SaveFileDialog;
using OpenFileDialog = Microsoft.Win32.OpenFileDialog;

namespace Loli_doll;

public partial class WardrobeWindow : Window
{
    private readonly MainWindow? _mainWindow;
    private string _currentCategory = "All";
    private string _currentSearch = "";
    private string _currentViewMode = "chibi"; // "chibi", "classic", "texture"
    private SkinItem? _selectedSkin;

    public static IValueConverter BoolToVisConverter { get; } = new BoolToVisibilityConverter();
    public static IValueConverter StarConverter { get; } = new StarValueConverter();

    public WardrobeWindow() : this(null)
    {
    }

    public WardrobeWindow(MainWindow? mainWindow)
    {
        InitializeComponent();
        _mainWindow = mainWindow;
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        RefreshCatalogView();
        UpdateMirrorState();

        // Выбираем активный скин или первый в списке
        var active = SkinCatalogManager.Instance.ActiveSkin ?? SkinCatalogManager.Instance.Skins.FirstOrDefault();
        SelectSkin(active);
    }

    private void RefreshCatalogView()
    {
        var allSkins = SkinCatalogManager.Instance.Skins;

        IEnumerable<SkinItem> filtered = allSkins;

        // Фильтрация по категории
        if (_currentCategory == "Favorites")
        {
            filtered = filtered.Where(s => s.IsFavorite);
        }
        else if (_currentCategory != "All")
        {
            filtered = filtered.Where(s => s.Category.Equals(_currentCategory, StringComparison.OrdinalIgnoreCase));
        }

        // Фильтрация по поиску
        if (!string.IsNullOrWhiteSpace(_currentSearch))
        {
            string q = _currentSearch.Trim().ToLowerInvariant();
            filtered = filtered.Where(s =>
                s.Name.ToLowerInvariant().Contains(q) ||
                s.Category.ToLowerInvariant().Contains(q) ||
                s.Tags.Any(t => t.ToLowerInvariant().Contains(q)) ||
                s.Description.ToLowerInvariant().Contains(q));
        }

        SkinsItemsControl.ItemsSource = filtered.ToList();
    }

    private void SelectSkin(SkinItem? skin)
    {
        _selectedSkin = skin;
        if (skin == null) return;

        DetailTitle.Text = skin.Name;
        DetailCategoryText.Text = skin.Category;
        DetailDesc.Text = skin.Description;
        DetailTags.Text = string.Join("  ", skin.Tags.Select(t => $"#{t}"));

        bool isCurrentActive = SkinCatalogManager.Instance.ActiveSkin == skin;
        DetailActiveBadge.Visibility = isCurrentActive ? Visibility.Visible : Visibility.Collapsed;

        UpdateInspectorPreviewImage();
    }

    private void UpdateInspectorPreviewImage()
    {
        if (_selectedSkin == null)
        {
            SelectedSkinPreviewImage.Source = null;
            return;
        }

        BitmapSource? src = _currentViewMode switch
        {
            "front" => _selectedSkin.FrontPreview,
            "classic" => _selectedSkin.ClassicPreview,
            "texture" => _selectedSkin.RawTexture,
            _ => _selectedSkin.ChibiPreview
        };

        SelectedSkinPreviewImage.Source = src;
    }

    private void SkinCard_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is FrameworkElement elem && elem.Tag is SkinItem skin)
        {
            SelectSkin(skin);
        }
    }

    private void SkinCard_MouseEnter(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (sender is Border border)
        {
            border.BorderBrush = new SolidColorBrush(Color.FromRgb(255, 64, 129));
            border.Background = new SolidColorBrush(Color.FromRgb(37, 40, 54));
        }
    }

    private void SkinCard_MouseLeave(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (sender is Border border)
        {
            border.BorderBrush = new SolidColorBrush(Color.FromRgb(39, 42, 59));
            border.Background = new SolidColorBrush(Color.FromRgb(28, 30, 42));
        }
    }

    private void Category_Checked(object sender, RoutedEventArgs e)
    {
        if (sender is RadioButton rb && rb.Tag is string cat)
        {
            _currentCategory = cat;
            RefreshCatalogView();
        }
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        _currentSearch = SearchBox.Text;
        SearchPlaceholder.Visibility = string.IsNullOrEmpty(_currentSearch) ? Visibility.Visible : Visibility.Collapsed;
        ClearSearchBtn.Visibility = string.IsNullOrEmpty(_currentSearch) ? Visibility.Collapsed : Visibility.Visible;
        RefreshCatalogView();
    }

    private void ClearSearchBtn_Click(object sender, RoutedEventArgs e)
    {
        SearchBox.Text = "";
    }

    private void FavoriteStar_Click(object sender, MouseButtonEventArgs e)
    {
        e.Handled = true;
        if (sender is FrameworkElement elem && elem.Tag is SkinItem skin)
        {
            skin.IsFavorite = !skin.IsFavorite;
            SkinCatalogManager.Instance.SaveCatalogJson();
            if (_currentCategory == "Favorites")
            {
                RefreshCatalogView();
            }
        }
    }

    private void BtnOpenSettings_Click(object sender, RoutedEventArgs e)
    {
        if (_mainWindow != null)
        {
            _mainWindow.OpenSettings();
        }
        else
        {
            var win = new SettingsWindow(null!);
            win.Owner = this;
            win.ShowDialog();
        }
    }

    private void BtnToggleMirror_Click(object sender, RoutedEventArgs e)
    {
        bool newMirror = !SettingsManager.Instance.Settings.IsMirrored;
        SettingsManager.Instance.UpdateIsMirrored(newMirror);
        UpdateMirrorState();
        _mainWindow?.ApplySettings();
    }

    private void UpdateMirrorState()
    {
        bool isMirrored = SettingsManager.Instance.Settings.IsMirrored;
        if (PreviewMirrorTransform != null)
        {
            PreviewMirrorTransform.ScaleX = isMirrored ? -1.0 : 1.0;
        }
        if (BtnToggleMirror != null)
        {
            BtnToggleMirror.Content = isMirrored ? "↔️ 4/3 (Влево)" : "↔️ 3/4 (Вправо)";
            BtnToggleMirror.Background = isMirrored ? new SolidColorBrush(Color.FromRgb(255, 64, 129)) : new SolidColorBrush(Color.FromRgb(38, 41, 58));
        }
    }

    private void BtnViewMode_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string mode)
        {
            _currentViewMode = mode;

            void StyleBtn(Button b, bool active)
            {
                b.Background = active ? new SolidColorBrush(Color.FromRgb(255, 64, 129)) : new SolidColorBrush(Color.FromRgb(38, 41, 58));
                b.Foreground = active ? Brushes.White : new SolidColorBrush(Color.FromRgb(160, 164, 184));
            }

            StyleBtn(BtnViewChibi, mode == "chibi");
            StyleBtn(BtnViewFront, mode == "front");
            StyleBtn(BtnViewClassic, mode == "classic");
            StyleBtn(BtnViewTexture, mode == "texture");

            UpdateInspectorPreviewImage();
        }
    }

    private void BtnApplySkin_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedSkin == null) return;

        SkinCatalogManager.Instance.ApplySkin(_selectedSkin);
        SelectSkin(_selectedSkin);
        RefreshCatalogView();

        if (_mainWindow != null)
        {
            _mainWindow.ApplySkinFromWardrobe(_selectedSkin);
        }
        else
        {
            MessageBox.Show($"Скин «{_selectedSkin.Name}» успешно выбран!", "🌸 Гардероб", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private void BtnExportSkin_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedSkin == null || !File.Exists(_selectedSkin.FilePath)) return;

        var dlg = new SaveFileDialog
        {
            Title = "Сохранить скин Minecraft",
            FileName = _selectedSkin.FileName,
            Filter = "PNG Image (*.png)|*.png|All Files (*.*)|*.*",
            DefaultExt = ".png"
        };

        if (dlg.ShowDialog() == true)
        {
            try
            {
                File.Copy(_selectedSkin.FilePath, dlg.FileName, true);
                MessageBox.Show($"Скин сохранен:\n{dlg.FileName}", "💾 Успех", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка сохранения: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    private void BtnOpenNogard_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = "https://nogard.dev/tools/minecraft-chibi-skin-maker",
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Не удалось открыть сайт: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void BtnImportSkin_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog
        {
            Title = "Выберите файл скина Minecraft (64x64 PNG)",
            Filter = "PNG Image (*.png)|*.png|All Files (*.*)|*.*",
            Multiselect = false
        };

        if (dlg.ShowDialog() == true)
        {
            var imported = SkinCatalogManager.Instance.ImportSkinFile(dlg.FileName);
            if (imported != null)
            {
                RefreshCatalogView();
                SelectSkin(imported);
                MessageBox.Show($"Скин «{imported.Name}» успешно добавлен в ваш гардероб!", "🌸 Импорт", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }
    }

    private void BtnFetchByNick_Click(object sender, RoutedEventArgs e)
    {
        NickModalGrid.Visibility = Visibility.Visible;
        PlayerNickTextBox.Text = "";
        NickErrorText.Visibility = Visibility.Collapsed;
        PlayerNickTextBox.Focus();
    }

    private void BtnCancelNick_Click(object sender, RoutedEventArgs e)
    {
        NickModalGrid.Visibility = Visibility.Collapsed;
    }

    private async void BtnConfirmNick_Click(object sender, RoutedEventArgs e)
    {
        string nick = PlayerNickTextBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(nick))
        {
            NickErrorText.Text = "Пожалуйста, введите никнейм игрока.";
            NickErrorText.Visibility = Visibility.Visible;
            return;
        }

        BtnConfirmNick.IsEnabled = false;
        BtnConfirmNick.Content = "Загрузка...";
        NickErrorText.Visibility = Visibility.Collapsed;

        var downloaded = await SkinCatalogManager.Instance.DownloadSkinByNicknameAsync(nick);
        BtnConfirmNick.IsEnabled = true;
        BtnConfirmNick.Content = "Скачать и примерить";

        if (downloaded != null)
        {
            NickModalGrid.Visibility = Visibility.Collapsed;
            RefreshCatalogView();
            SelectSkin(downloaded);
            BtnApplySkin_Click(this, new RoutedEventArgs());
        }
        else
        {
            NickErrorText.Text = "Не удалось найти или скачать скин для этого ника. Проверьте правильность написания.";
            NickErrorText.Visibility = Visibility.Visible;
        }
    }

    private void PlayerNickTextBox_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            BtnConfirmNick_Click(sender, e);
        }
        else if (e.Key == Key.Escape)
        {
            BtnCancelNick_Click(sender, e);
        }
    }

    private void BtnRandom_Click(object sender, RoutedEventArgs e)
    {
        var skins = SkinCatalogManager.Instance.Skins;
        if (skins.Count == 0) return;

        var rnd = new Random();
        int idx = rnd.Next(skins.Count);
        var chosen = skins[idx];
        SelectSkin(chosen);
        BtnApplySkin_Click(this, new RoutedEventArgs());
    }

    private class BoolToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return (value is true) ? Visibility.Visible : Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotImplementedException();
    }

    private class StarValueConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return (value is true) ? "⭐" : "☆";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotImplementedException();
    }
}
