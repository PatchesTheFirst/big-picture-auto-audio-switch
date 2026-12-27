using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using BigPictureAutoAudioSwitch.Services;
using Application = System.Windows.Application;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MessageBox = System.Windows.MessageBox;
using MessageBoxButton = System.Windows.MessageBoxButton;
using MessageBoxImage = System.Windows.MessageBoxImage;

namespace BigPictureAutoAudioSwitch.ViewModels;

public partial class SettingsViewModel : ObservableObject, IDisposable
{
    private readonly ISettingsService _settingsService;
    private readonly IAudioService _audioService;
    private readonly IStartupService _startupService;
    private readonly ILoggingService _loggingService;
    private readonly ISettingsValidator _settingsValidator;
    private bool _disposed;

    // The device the user wants, kept even while it is disconnected and can't be selected
    private string? _targetDeviceId;
    private bool _isRefreshingDevices;

    [ObservableProperty]
    private ObservableCollection<AudioDevice> _devices = [];

    [ObservableProperty]
    private AudioDevice? _selectedDevice;

    [ObservableProperty]
    private bool _launchOnStartup;

    [ObservableProperty]
    private bool _showNotifications;

    [ObservableProperty]
    private bool _verboseLogging;

    [ObservableProperty]
    private bool _checkForUpdates;

    [ObservableProperty]
    private bool _hasChanges;

    [ObservableProperty]
    private bool _isLoading = true;

    [ObservableProperty]
    private bool _targetDeviceMissing;

    [ObservableProperty]
    private string? _validationError;

    public SettingsViewModel(
        ISettingsService settingsService, 
        IAudioService audioService, 
        IStartupService startupService,
        ILoggingService loggingService,
        ISettingsValidator settingsValidator)
    {
        _settingsService = settingsService;
        _audioService = audioService;
        _startupService = startupService;
        _loggingService = loggingService;
        _settingsValidator = settingsValidator;
        
        // Subscribe to device changes
        _audioService.DevicesChanged += OnDevicesChanged;
    }

    /// <summary>
    /// Initializes the view model asynchronously. Call this from the view's Loaded event.
    /// </summary>
    public async Task InitializeAsync()
    {
        IsLoading = true;
        
        try
        {
            await LoadSettingsAsync();
        }
        finally
        {
            IsLoading = false;
        }
    }

    private void OnDevicesChanged(object? sender, EventArgs e)
    {
        // Refresh devices on UI thread
        Application.Current?.Dispatcher.Invoke(RefreshDevices);
    }

    private async Task LoadSettingsAsync()
    {
        _targetDeviceId = _settingsService.Settings.TargetDeviceId;
        ReloadDevices();

        // Load other settings
        // Use IsEnabledAndValidAsync to ensure the checkbox reflects reality
        // (will be false if app was moved after enabling startup)
        LaunchOnStartup = await _startupService.IsEnabledAndValidAsync();
        ShowNotifications = _settingsService.Settings.ShowNotifications;
        VerboseLogging = _loggingService.IsVerboseLogging;
        CheckForUpdates = _settingsService.Settings.CheckForUpdates;
        
        HasChanges = false;
    }

    partial void OnSelectedDeviceChanged(AudioDevice? value)
    {
        // Reloading the list clears and restores the selection; that is not a user choice
        if (IsLoading || _isRefreshingDevices) return;

        _targetDeviceId = value?.Id;
        HasChanges = true;
    }

    partial void OnLaunchOnStartupChanged(bool value)
    {
        if (!IsLoading)
        {
            HasChanges = true;
        }
    }

    partial void OnShowNotificationsChanged(bool value)
    {
        if (!IsLoading)
        {
            HasChanges = true;
        }
    }

    partial void OnVerboseLoggingChanged(bool value)
    {
        if (!IsLoading)
        {
            HasChanges = true;
        }
    }

    partial void OnCheckForUpdatesChanged(bool value)
    {
        if (!IsLoading)
        {
            HasChanges = true;
        }
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        // Validate settings before saving
        ValidationError = null;
        var validation = _settingsValidator.ValidateTargetDevice(SelectedDevice?.Id);
        if (!validation.IsValid)
        {
            ValidationError = validation.ErrorMessage;
            MessageBox.Show(
                validation.ErrorMessage ?? "Validation failed",
                "Validation Error",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        _settingsService.Settings.TargetDeviceId = _targetDeviceId;
        _settingsService.Settings.ShowNotifications = ShowNotifications;
        _settingsService.Settings.CheckForUpdates = CheckForUpdates;
        
        // Apply verbose logging setting (this updates the level switch immediately)
        _loggingService.SetVerboseLogging(VerboseLogging);
        
        await _settingsService.SaveAsync();
        await _startupService.SetEnabledAsync(LaunchOnStartup);
        
        HasChanges = false;
        UpdateTargetDeviceMissing();
    }

    [RelayCommand]
    private void RefreshDevices() => ReloadDevices();

    /// <summary>
    /// Rebuilds the device list and selects the target device if it is available.
    /// </summary>
    private void ReloadDevices()
    {
        _isRefreshingDevices = true;
        try
        {
            Devices.Clear();
            foreach (var device in _audioService.GetPlaybackDevices())
            {
                Devices.Add(device);
            }

            SelectedDevice = Devices.FirstOrDefault(d => d.Id == _targetDeviceId);
        }
        finally
        {
            _isRefreshingDevices = false;
        }

        UpdateTargetDeviceMissing();
    }

    private void UpdateTargetDeviceMissing()
    {
        TargetDeviceMissing = SelectedDevice == null
            && !string.IsNullOrEmpty(_targetDeviceId)
            && !_audioService.DeviceExists(_targetDeviceId);
    }

    [RelayCommand]
    private void TestDevice()
    {
        if (SelectedDevice == null) return;

        var previousDefault = _audioService.GetDefaultDevice();
        _audioService.SetDefaultDevice(SelectedDevice.Id);

        MessageBox.Show(
            $"Audio switched to: {SelectedDevice.FullName}\n\nClick OK to restore your previous device.",
            "Test Device",
            MessageBoxButton.OK,
            MessageBoxImage.Information);

        if (previousDefault != null && previousDefault.Id != SelectedDevice.Id)
        {
            _audioService.SetDefaultDevice(previousDefault.Id);
        }
    }

    [RelayCommand]
    private void OpenLogsFolder()
    {
        var folder = _loggingService.GetLogsFolder();
        if (Directory.Exists(folder))
        {
            Process.Start("explorer.exe", folder);
        }
        else
        {
            MessageBox.Show(
                "The logs folder does not exist yet. Logs will be created when the application runs.",
                "Logs Folder",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        
        _audioService.DevicesChanged -= OnDevicesChanged;
        _disposed = true;
        
        GC.SuppressFinalize(this);
    }
}
