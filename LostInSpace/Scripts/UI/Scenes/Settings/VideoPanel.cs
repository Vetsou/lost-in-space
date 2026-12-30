using Godot;

namespace LostInSpace.Scripts.UI.Scenes.Settings;

public enum SCREEN_MODES
{
	FULLSCREEN = 0,
	BORDERLESS = 1,
	WINDOWED = 2
}

public enum ANTIALIASING_MODES
{
	DISABLED = 0,
	MSAAx2 = 1,
	MSAAx4 = 2,
	MSAAx8 = 3
}

public partial class VideoPanel : Control
{
	[Export]
	private OptionButton ScreenModeSelector { get; set; }
	[Export]
	private HSlider RenderingScaleSlider { get; set; }
	[Export]
	private Label RenderingScaleLabel { get; set; }
	[Export]
	private CheckBox VSyncToggle { get; set; }
	[Export]
	private HSlider FrameRateSlider { get; set; }
	[Export]
	private Label FrameRateLabel { get; set; }
	[Export]
	private OptionButton AAModeSelector { get; set; }
	[Export]
	private HSlider BrightnessSlider { get; set; }
	[Export]
	private Label BrightnessLabel { get; set; }

	public override void _Ready()
	{
		ScreenModeSelector.Selected = ConfigManager.Instance.GetSetting<int>(SettingsMap.Section.VIDEO, SettingsMap.Video.SCREEN_MODE, (int)SCREEN_MODES.BORDERLESS);
		RenderingScaleSlider.Value = ConfigManager.Instance.GetSetting<double>(SettingsMap.Section.VIDEO, SettingsMap.Video.RENDERING_SCALE, 1.0f);
		RenderingScaleLabel.Text = ConfigManager.Instance.GetSetting<double>(SettingsMap.Section.VIDEO, SettingsMap.Video.RENDERING_SCALE, 1.0f).ToString("F1");
		VSyncToggle.ButtonPressed = ConfigManager.Instance.GetSetting<bool>(SettingsMap.Section.VIDEO, SettingsMap.Video.VSYNC, true);
		FrameRateSlider.Value = ConfigManager.Instance.GetSetting<double>(SettingsMap.Section.VIDEO, SettingsMap.Video.FRAME_RATE, 60);
		FrameRateLabel.Text = ConfigManager.Instance.GetSetting<double>(SettingsMap.Section.VIDEO, SettingsMap.Video.FRAME_RATE, 60).ToString();
		AAModeSelector.Selected = ConfigManager.Instance.GetSetting<int>(SettingsMap.Section.VIDEO, SettingsMap.Video.ANTI_ALIASING, (int)ANTIALIASING_MODES.MSAAx4);
		BrightnessSlider.Value = ConfigManager.Instance.GetSetting<double>(SettingsMap.Section.VIDEO, SettingsMap.Video.BRIGHTNESS, 1.0f);
		BrightnessLabel.Text = ConfigManager.Instance.GetSetting<double>(SettingsMap.Section.VIDEO, SettingsMap.Video.BRIGHTNESS, 1.0f).ToString("F1");
		ConfigManager.Instance.Connect(ConfigManager.SignalName.SettingChanged, Callable.From<string, string, Variant>(UpdateVideoSettings));
	}

	private static void OnFullscreenToggled(int option) =>
		ConfigManager.Instance.SetSetting(SettingsMap.Section.VIDEO, SettingsMap.Video.SCREEN_MODE, option);

	private static void OnRenderingScaleChanged(float value) =>
		ConfigManager.Instance.SetSetting(SettingsMap.Section.VIDEO, SettingsMap.Video.RENDERING_SCALE, value);

	private static void OnVSynchanged(bool value) =>
		ConfigManager.Instance.SetSetting(SettingsMap.Section.VIDEO, SettingsMap.Video.VSYNC, value);

	private static void OnFrameRateChanged(float value) =>
		ConfigManager.Instance.SetSetting(SettingsMap.Section.VIDEO, SettingsMap.Video.FRAME_RATE, value);

	private static void OnAAChanged(int option) =>
		ConfigManager.Instance.SetSetting(SettingsMap.Section.VIDEO, SettingsMap.Video.ANTI_ALIASING, option);

	private static void OnBrightnessChanged(float value) =>
		ConfigManager.Instance.SetSetting(SettingsMap.Section.VIDEO, SettingsMap.Video.BRIGHTNESS, value);

	private void UpdateVideoSettings(string section, string key, Variant value)
	{
		if (section != SettingsMap.Section.VIDEO)
		{
			return;
		}

		switch (key)
		{
			case SettingsMap.Video.SCREEN_MODE:
				ScreenModeSelector.Selected = value.As<int>();
				break;
			case SettingsMap.Video.RENDERING_SCALE:
				RenderingScaleSlider.Value = value.As<double>();
				RenderingScaleLabel.Text = value.As<double>().ToString("F1");
				break;
			case SettingsMap.Video.VSYNC:
				VSyncToggle.ButtonPressed = value.As<bool>();
				break;
			case SettingsMap.Video.FRAME_RATE:
				FrameRateSlider.Value = value.As<double>();
				FrameRateLabel.Text = value.As<int>().ToString();
				break;
			case SettingsMap.Video.ANTI_ALIASING:
				AAModeSelector.Selected = value.As<int>();
				break;
			case SettingsMap.Video.BRIGHTNESS:
				BrightnessSlider.Value = value.As<double>();
				BrightnessLabel.Text = value.As<double>().ToString("F1");
				break;
		}

	}
}
