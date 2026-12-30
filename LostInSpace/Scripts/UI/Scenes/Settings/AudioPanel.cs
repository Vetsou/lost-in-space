using Godot;

namespace LostInSpace.Scripts.UI.Scenes.Settings;

public partial class AudioPanel : Control
{
	[Export]
	private HSlider MasterVolumeSlider { get; set; }
	[Export]
	private HSlider MusicVolumeSlider { get; set; }
	[Export]
	private HSlider SfxVolumeSlider { get; set; }

	public override void _Ready()
	{
		MasterVolumeSlider.Value = ConfigManager.Instance.GetSetting<double>(SettingsMap.Section.AUDIO, SettingsMap.Audio.MASTER_VOLUME, 100);
		MusicVolumeSlider.Value = ConfigManager.Instance.GetSetting<double>(SettingsMap.Section.AUDIO, SettingsMap.Audio.MUSIC_VOLUME, 100);
		SfxVolumeSlider.Value = ConfigManager.Instance.GetSetting<double>(SettingsMap.Section.AUDIO, SettingsMap.Audio.SFX_VOLUME, 100);
		ConfigManager.Instance.Connect(ConfigManager.SignalName.SettingChanged, Callable.From<string, string, Variant>(UpdateAudioSettings));
	}

	private static void OnMasterVolumeChanged(float value) =>
		ConfigManager.Instance.SetSetting(SettingsMap.Section.AUDIO, SettingsMap.Audio.MASTER_VOLUME, value);

	private static void OnMusicVolumeChanged(float value) =>
		ConfigManager.Instance.SetSetting(SettingsMap.Section.AUDIO, SettingsMap.Audio.MUSIC_VOLUME, value);

	private static void OnSfxVolumeChanged(float value) =>
		ConfigManager.Instance.SetSetting(SettingsMap.Section.AUDIO, SettingsMap.Audio.SFX_VOLUME, value);

	private void UpdateAudioSettings(string section, string key, Variant value)
	{
		if (section != SettingsMap.Section.AUDIO)
		{
			return;
		}

		switch (key)
		{
			case SettingsMap.Audio.MASTER_VOLUME:
				MasterVolumeSlider.Value = value.As<double>();
				break;
			case SettingsMap.Audio.MUSIC_VOLUME:
				MusicVolumeSlider.Value = value.As<double>();
				break;
			case SettingsMap.Audio.SFX_VOLUME:
				SfxVolumeSlider.Value = value.As<double>();
				break;
		}
	}
}
