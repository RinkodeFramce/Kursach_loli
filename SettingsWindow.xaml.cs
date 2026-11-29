using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using Loli_doll.Core;

namespace Loli_doll;

public partial class SettingsWindow : Window
{
    private readonly MainWindow _mainWindow;
    private bool _isInitializing = true;

    public SettingsWindow(MainWindow mainWindow)
    {
        InitializeComponent();
        _mainWindow = mainWindow;
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        LoadCurrentSettings();
        _isInitializing = false;
    }

    private void LoadCurrentSettings()
    {
        var settings = SettingsManager.Instance.Settings;

        // Ракурс
        RadioView34.IsChecked = settings.Use34View;
        RadioView2D.IsChecked = !settings.Use34View;

        // Направление (3/4 вправо / 4/3 влево)
        RadioDirRight.IsChecked = !settings.IsMirrored;
        RadioDirLeft.IsChecked = settings.IsMirrored;

        // Масштаб
        SliderScale.Value = settings.Scale;
        TxtScaleValue.Text = $"{(int)Math.Round(settings.Scale * 100)}%";

        // Чекбоксы
        ChkTopmost.IsChecked = settings.Topmost;
        ChkMusicReaction.IsChecked = settings.MusicReaction;
        ChkTypingReaction.IsChecked = settings.TypingReaction;
        ChkAutoSleep.IsChecked = settings.AutoSleep;
        ChkAutoStart.IsChecked = settings.RunAtStartup;

        // Статистика дружбы
        UpdateStatsDisplay();
    }

    private void UpdateStatsDisplay()
    {
        var aff = AffectionManager.Instance;
        TxtFriendshipTitle.Text = $"Дружба: Ур. {aff.Level} ({aff.FriendshipTitle})";
        TxtExpInfo.Text = (aff.Level >= 5) ? "Опыт: МАКСИМАЛЬНЫЙ УРОВЕНЬ 👑" : $"Опыт: {aff.Experience} / {aff.ExpForNextLevel} XP";
        TxtHappinessBar.Text = $"Счастье: {aff.GetHappinessBar()}";
    }

    private void RadioView_Checked(object sender, RoutedEventArgs e)
    {
        if (_isInitializing) return;
        bool use34 = (RadioView34.IsChecked == true);
        SettingsManager.Instance.UpdateUse34View(use34);
        _mainWindow.ApplySettings();
    }

    private void RadioDir_Checked(object sender, RoutedEventArgs e)
    {
        if (_isInitializing) return;
        bool isMirrored = (RadioDirLeft.IsChecked == true);
        SettingsManager.Instance.UpdateIsMirrored(isMirrored);
        _mainWindow.ApplySettings();
    }

    private void SliderScale_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (TxtScaleValue == null) return;
        TxtScaleValue.Text = $"{(int)Math.Round(SliderScale.Value * 100)}%";
        if (_isInitializing) return;

        SettingsManager.Instance.UpdateScale(SliderScale.Value);
        _mainWindow.SetScale(SliderScale.Value);
    }

    private void BtnScalePreset_Click(object sender, RoutedEventArgs e)
    {
        if (sender is System.Windows.Controls.Button btn && btn.Tag is string tag && double.TryParse(tag, CultureInfo.InvariantCulture, out double val))
        {
            SliderScale.Value = val;
        }
    }

    private void ChkTopmost_Click(object sender, RoutedEventArgs e)
    {
        if (_isInitializing) return;
        bool topmost = (ChkTopmost.IsChecked == true);
        SettingsManager.Instance.UpdateTopmost(topmost);
        _mainWindow.Topmost = topmost;
    }

    private void ChkMusicReaction_Click(object sender, RoutedEventArgs e)
    {
        if (_isInitializing) return;
        bool enabled = (ChkMusicReaction.IsChecked == true);
        SettingsManager.Instance.UpdateMusicReaction(enabled);
    }

    private void ChkTypingReaction_Click(object sender, RoutedEventArgs e)
    {
        if (_isInitializing) return;
        bool enabled = (ChkTypingReaction.IsChecked == true);
        SettingsManager.Instance.UpdateTypingReaction(enabled);
    }

    private void ChkAutoSleep_Click(object sender, RoutedEventArgs e)
    {
        if (_isInitializing) return;
        bool enabled = (ChkAutoSleep.IsChecked == true);
        SettingsManager.Instance.UpdateAutoSleep(enabled);
    }

    private void ChkAutoStart_Click(object sender, RoutedEventArgs e)
    {
        if (_isInitializing) return;
        bool autoStart = (ChkAutoStart.IsChecked == true);
        SettingsManager.Instance.UpdateRunAtStartup(autoStart);
    }

    private void BtnSetMaxLevel_Click(object sender, RoutedEventArgs e)
    {
        AffectionManager.Instance.SetMaxLevel();
        UpdateStatsDisplay();
        _mainWindow.ShowNotification("👑 Тестовый режим", "Выдан максимальный 5 уровень дружбы! Все анимации открыты.");
    }

    private void BtnResetProgress_Click(object sender, RoutedEventArgs e)
    {
        var res = System.Windows.MessageBox.Show(
            "Вы действительно хотите сбросить прогресс дружбы и уровень до 1-го?",
            "Сброс прогресса дружбы",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (res == MessageBoxResult.Yes)
        {
            AffectionManager.Instance.ResetProgress();
            UpdateStatsDisplay();
            _mainWindow.ShowNotification("🔄 Сброс дружбы", "Прогресс отношений сброшен до 1 уровня.");
        }
    }

    private void BtnResetPos_Click(object sender, RoutedEventArgs e)
    {
        _mainWindow.ResetPosition();
    }

    private void BtnOpenWardrobe_Click(object sender, RoutedEventArgs e)
    {
        _mainWindow.OpenWardrobe();
    }

    private void BtnClose_Click(object sender, RoutedEventArgs e)
    {
        this.Close();
    }
}
