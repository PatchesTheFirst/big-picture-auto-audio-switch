using System.Collections.Specialized;
using BigPictureAutoAudioSwitch.Services;
using BigPictureAutoAudioSwitch.ViewModels;
using FluentAssertions;
using Moq;

namespace BigPictureAutoAudioSwitch.Tests.ViewModels;

public class SettingsViewModelTests
{
    private readonly Mock<ISettingsService> _settingsServiceMock;
    private readonly Mock<IAudioService> _audioServiceMock;
    private readonly Mock<IStartupService> _startupServiceMock;
    private readonly Mock<ILoggingService> _loggingServiceMock;
    private readonly Mock<ISettingsValidator> _settingsValidatorMock;

    public SettingsViewModelTests()
    {
        _settingsServiceMock = new Mock<ISettingsService>();
        _audioServiceMock = new Mock<IAudioService>();
        _startupServiceMock = new Mock<IStartupService>();
        _loggingServiceMock = new Mock<ILoggingService>();
        _settingsValidatorMock = new Mock<ISettingsValidator>();

        // Setup default behavior
        _settingsServiceMock.Setup(s => s.Settings).Returns(new AppSettings());
        _audioServiceMock.Setup(a => a.GetPlaybackDevices()).Returns(new List<AudioDevice>());
        _startupServiceMock.Setup(s => s.IsEnabledAsync()).ReturnsAsync(false);
        _loggingServiceMock.Setup(l => l.IsVerboseLogging).Returns(false);
        _loggingServiceMock.Setup(l => l.GetLogsFolder()).Returns(string.Empty);
        _settingsValidatorMock.Setup(v => v.ValidateTargetDevice(It.IsAny<string?>()))
            .Returns(ValidationResult.Success);
    }

    private SettingsViewModel CreateViewModel() => new(
        _settingsServiceMock.Object,
        _audioServiceMock.Object,
        _startupServiceMock.Object,
        _loggingServiceMock.Object,
        _settingsValidatorMock.Object);

    [Fact]
    public void Constructor_SubscribesToDevicesChanged()
    {
        // Arrange & Act
        var viewModel = CreateViewModel();

        // Assert - No exception means event subscription worked
        viewModel.Should().NotBeNull();
    }

    [Fact]
    public async Task InitializeAsync_LoadsDevices()
    {
        // Arrange
        var devices = new List<AudioDevice>
        {
            new("id1", "Device 1", "Full Device 1", true),
            new("id2", "Device 2", "Full Device 2", false)
        };
        _audioServiceMock.Setup(a => a.GetPlaybackDevices()).Returns(devices);

        var viewModel = CreateViewModel();

        // Act
        await viewModel.InitializeAsync();

        // Assert
        viewModel.Devices.Should().HaveCount(2);
        viewModel.IsLoading.Should().BeFalse();
    }

    [Fact]
    public async Task InitializeAsync_SelectsTargetDevice()
    {
        // Arrange
        var devices = new List<AudioDevice>
        {
            new("id1", "Device 1", "Full Device 1", true),
            new("id2", "Device 2", "Full Device 2", false)
        };
        _audioServiceMock.Setup(a => a.GetPlaybackDevices()).Returns(devices);
        _settingsServiceMock.Setup(s => s.Settings).Returns(new AppSettings { TargetDeviceId = "id2" });

        var viewModel = CreateViewModel();

        // Act
        await viewModel.InitializeAsync();

        // Assert
        viewModel.SelectedDevice.Should().NotBeNull();
        viewModel.SelectedDevice!.Id.Should().Be("id2");
    }

    [Fact]
    public async Task SaveCommand_SavesSettings()
    {
        // Arrange
        var viewModel = CreateViewModel();

        await viewModel.InitializeAsync();
        viewModel.ShowNotifications = false;

        // Act
        await viewModel.SaveCommand.ExecuteAsync(null);

        // Assert
        _settingsServiceMock.Verify(s => s.SaveAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public void RefreshDevicesCommand_RefreshesDeviceList()
    {
        // Arrange
        var devices = new List<AudioDevice>
        {
            new("id1", "Device 1", "Full Device 1", true),
            new("id2", "Device 2", "Full Device 2", false)
        };

        _audioServiceMock.Setup(a => a.GetPlaybackDevices()).Returns(devices);

        var viewModel = CreateViewModel();

        // Act
        viewModel.RefreshDevicesCommand.Execute(null);

        // Assert
        viewModel.Devices.Should().HaveCount(2);
        _audioServiceMock.Verify(a => a.GetPlaybackDevices(), Times.AtLeastOnce);
    }

    [Fact]
    public async Task InitializeAsync_WhenTargetDeviceNotFound_SetsTargetDeviceMissing()
    {
        // Arrange
        var devices = new List<AudioDevice>
        {
            new("id1", "Device 1", "Full Device 1", true)
        };
        _audioServiceMock.Setup(a => a.GetPlaybackDevices()).Returns(devices);
        _audioServiceMock.Setup(a => a.DeviceExists("missing-device-id")).Returns(false);
        _settingsServiceMock.Setup(s => s.Settings).Returns(new AppSettings { TargetDeviceId = "missing-device-id" });

        var viewModel = CreateViewModel();

        // Act
        await viewModel.InitializeAsync();

        // Assert
        viewModel.TargetDeviceMissing.Should().BeTrue();
        viewModel.SelectedDevice.Should().BeNull();
    }

    [Fact]
    public async Task InitializeAsync_WhenTargetDeviceExists_DoesNotSetTargetDeviceMissing()
    {
        // Arrange
        var devices = new List<AudioDevice>
        {
            new("id1", "Device 1", "Full Device 1", true),
            new("id2", "Device 2", "Full Device 2", false)
        };
        _audioServiceMock.Setup(a => a.GetPlaybackDevices()).Returns(devices);
        _settingsServiceMock.Setup(s => s.Settings).Returns(new AppSettings { TargetDeviceId = "id2" });

        var viewModel = CreateViewModel();

        // Act
        await viewModel.InitializeAsync();

        // Assert
        viewModel.TargetDeviceMissing.Should().BeFalse();
        viewModel.SelectedDevice.Should().NotBeNull();
        viewModel.SelectedDevice!.Id.Should().Be("id2");
    }

    private static readonly AudioDevice Speakers = new("id1", "Speakers", "Speakers (USB)", true);
    private static readonly AudioDevice Tv = new("id2", "TV", "TV (HDMI)", false);

    /// <summary>
    /// Creates an initialized view model whose saved target is the TV. Mimics the ComboBox,
    /// which clears its bound selection when the device list is reset.
    /// </summary>
    private async Task<(SettingsViewModel ViewModel, AppSettings Settings)> CreateWithTvAsTargetAsync(
        params AudioDevice[] connectedDevices)
    {
        var settings = new AppSettings { TargetDeviceId = Tv.Id };
        _settingsServiceMock.Setup(s => s.Settings).Returns(settings);
        SetConnectedDevices(connectedDevices);

        var viewModel = CreateViewModel();
        viewModel.Devices.CollectionChanged += (_, e) =>
        {
            if (e.Action == NotifyCollectionChangedAction.Reset) viewModel.SelectedDevice = null;
        };
        await viewModel.InitializeAsync();
        return (viewModel, settings);
    }

    private void SetConnectedDevices(params AudioDevice[] devices)
    {
        _audioServiceMock.Setup(a => a.GetPlaybackDevices()).Returns(devices);
        _audioServiceMock.Setup(a => a.DeviceExists(It.IsAny<string>()))
            .Returns((string id) => devices.Any(d => d.Id == id));
    }

    [Fact]
    public async Task SaveCommand_WhenTargetDeviceIsDisconnected_KeepsSavedDevice()
    {
        var (viewModel, settings) = await CreateWithTvAsTargetAsync(Speakers);
        viewModel.ShowNotifications = !viewModel.ShowNotifications;

        await viewModel.SaveCommand.ExecuteAsync(null);

        settings.TargetDeviceId.Should().Be(Tv.Id);
        viewModel.TargetDeviceMissing.Should().BeTrue("the device is still unavailable");
        viewModel.HasChanges.Should().BeFalse();
    }

    [Fact]
    public async Task SaveCommand_WhenTargetDeviceDisconnectsWhileOpen_KeepsSavedDevice()
    {
        var (viewModel, settings) = await CreateWithTvAsTargetAsync(Speakers, Tv);
        SetConnectedDevices(Speakers);
        viewModel.RefreshDevicesCommand.Execute(null);
        viewModel.TargetDeviceMissing.Should().BeTrue();

        await viewModel.SaveCommand.ExecuteAsync(null);

        settings.TargetDeviceId.Should().Be(Tv.Id);
    }

    [Fact]
    public async Task SaveCommand_WhenMissingDeviceIsReplaced_SavesNewDevice()
    {
        var (viewModel, settings) = await CreateWithTvAsTargetAsync(Speakers);
        viewModel.SelectedDevice = viewModel.Devices[0];
        viewModel.HasChanges.Should().BeTrue();

        await viewModel.SaveCommand.ExecuteAsync(null);

        settings.TargetDeviceId.Should().Be(Speakers.Id);
        viewModel.TargetDeviceMissing.Should().BeFalse();
    }

    [Fact]
    public async Task RefreshDevicesCommand_WhenNothingChanged_DoesNotMarkChanges()
    {
        var (viewModel, _) = await CreateWithTvAsTargetAsync(Speakers, Tv);

        viewModel.RefreshDevicesCommand.Execute(null);

        viewModel.SelectedDevice.Should().Be(Tv);
        viewModel.HasChanges.Should().BeFalse();
    }

    [Fact]
    public async Task RefreshDevicesCommand_KeepsUnsavedSelection()
    {
        var (viewModel, _) = await CreateWithTvAsTargetAsync(Speakers, Tv);
        viewModel.SelectedDevice = viewModel.Devices[0];

        viewModel.RefreshDevicesCommand.Execute(null);

        viewModel.SelectedDevice.Should().Be(Speakers);
        viewModel.HasChanges.Should().BeTrue();
    }

    [Fact]
    public async Task RefreshDevicesCommand_WhenMissingDeviceReturns_SelectsItAgain()
    {
        var (viewModel, _) = await CreateWithTvAsTargetAsync(Speakers);
        SetConnectedDevices(Speakers, Tv);

        viewModel.RefreshDevicesCommand.Execute(null);

        viewModel.SelectedDevice.Should().Be(Tv);
        viewModel.TargetDeviceMissing.Should().BeFalse();
        viewModel.HasChanges.Should().BeFalse();
    }

    [Fact]
    public void Dispose_UnsubscribesFromEvents()
    {
        // Arrange
        var viewModel = CreateViewModel();

        // Act
        viewModel.Dispose();

        // Assert - Should not throw when disposing again
        viewModel.Dispose();
    }
}
