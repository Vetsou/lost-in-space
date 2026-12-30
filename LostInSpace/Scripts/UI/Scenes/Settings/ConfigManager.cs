using Godot;
using LostInSpace.Scripts.Audio;

namespace LostInSpace.Scripts.UI.Scenes.Settings;

public partial class ConfigManager : Node
{
	[Signal]
	public delegate void SettingChangedEventHandler(string section, string key, Variant value);

	public static ConfigManager Instance { get; private set; }

	private const string SETTINGS_PATH = "user://user_settings.ini";
	private readonly ConfigFile _config = new();
	private bool _isDirty = false;

	#region DefaultSettings
	private static readonly SettingEntry[] _defaultSettings =
	[
		new(SettingsMap.Section.GENERAL, SettingsMap.General.LANGUAGE, "en"),

		new(SettingsMap.Section.AUDIO, SettingsMap.Audio.MASTER_VOLUME, 100.0f),
		new(SettingsMap.Section.AUDIO, SettingsMap.Audio.MUSIC_VOLUME, 100.0f),
		new(SettingsMap.Section.AUDIO, SettingsMap.Audio.SFX_VOLUME, 100.0f),

		new(SettingsMap.Section.VIDEO, SettingsMap.Video.SCREEN_MODE, (int)SCREEN_MODES.BORDERLESS),
		new(SettingsMap.Section.VIDEO, SettingsMap.Video.RENDERING_SCALE, 1.0f),
		new(SettingsMap.Section.VIDEO, SettingsMap.Video.VSYNC, true),
		new(SettingsMap.Section.VIDEO, SettingsMap.Video.FRAME_RATE, 60),
		new(SettingsMap.Section.VIDEO, SettingsMap.Video.ANTI_ALIASING, (int)ANTIALIASING_MODES.MSAAx4),
		new(SettingsMap.Section.VIDEO, SettingsMap.Video.BRIGHTNESS, 1.0f),

		new(SettingsMap.Section.KEYBINDS, SettingsMap.Keys.MOVE_LEFT, "A"),
		new(SettingsMap.Section.KEYBINDS, SettingsMap.Keys.MOVE_RIGHT, "D"),
		new(SettingsMap.Section.KEYBINDS, SettingsMap.Keys.MOVE_UP, "W"),
		new(SettingsMap.Section.KEYBINDS, SettingsMap.Keys.MOVE_DOWN, "S"),
		new(SettingsMap.Section.KEYBINDS, SettingsMap.Keys.PAUSE, "Escape"),
		new(SettingsMap.Section.KEYBINDS, SettingsMap.Keys.RESTART, "R")
	];
	#endregion

	#region SettingsCallbacks
	private static readonly Dictionary<(string, string), Action<Variant>> _applySettingMap = new()
	{
		[(SettingsMap.Section.AUDIO, SettingsMap.Audio.MASTER_VOLUME)] = v =>
			AudioServer.SetBusVolumeLinear(AudioBuses.MasterId, v.As<float>()),

		[(SettingsMap.Section.AUDIO, SettingsMap.Audio.MUSIC_VOLUME)] = v =>
			AudioServer.SetBusVolumeLinear(AudioBuses.MusicId, v.As<float>()),

		[(SettingsMap.Section.AUDIO, SettingsMap.Audio.SFX_VOLUME)] = v =>
			AudioServer.SetBusVolumeLinear(AudioBuses.SoundId, v.As<float>()),

		[(SettingsMap.Section.VIDEO, SettingsMap.Video.SCREEN_MODE)] = v =>
		{
			var mode = (SCREEN_MODES)v.As<int>();

			DisplayServer.WindowSetMode(mode switch
			{
				SCREEN_MODES.FULLSCREEN => DisplayServer.WindowMode.ExclusiveFullscreen,
				SCREEN_MODES.BORDERLESS => DisplayServer.WindowMode.Fullscreen,
				SCREEN_MODES.WINDOWED => DisplayServer.WindowMode.Windowed,
				_ => DisplayServer.WindowMode.Fullscreen
			});
		},

		[(SettingsMap.Section.VIDEO, SettingsMap.Video.RENDERING_SCALE)] = v =>
		{
			if (Engine.GetMainLoop() is SceneTree tree)
			{
				tree.Root.Scaling3DScale = v.As<float>();
			}
		},

		[(SettingsMap.Section.VIDEO, SettingsMap.Video.VSYNC)] = v =>
		{
			DisplayServer.VSyncMode mode = v.As<bool>() ? DisplayServer.VSyncMode.Enabled : DisplayServer.VSyncMode.Disabled;
			DisplayServer.WindowSetVsyncMode(mode);
		},

		[(SettingsMap.Section.VIDEO, SettingsMap.Video.FRAME_RATE)] = v =>
			Engine.MaxFps = v.As<int>(),

		[(SettingsMap.Section.VIDEO, SettingsMap.Video.ANTI_ALIASING)] = v =>
		{
			if (Engine.GetMainLoop() is SceneTree tree)
			{
				tree.Root.Msaa3D = (ANTIALIASING_MODES)v.As<int>() switch
				{
					ANTIALIASING_MODES.DISABLED => Viewport.Msaa.Disabled,
					ANTIALIASING_MODES.MSAAx2 => Viewport.Msaa.Msaa2X,
					ANTIALIASING_MODES.MSAAx4 => Viewport.Msaa.Msaa4X,
					ANTIALIASING_MODES.MSAAx8 => Viewport.Msaa.Msaa8X,
					_ => tree.Root.Msaa3D
				};
			}
		},

		[(SettingsMap.Section.VIDEO, SettingsMap.Video.BRIGHTNESS)] = v =>
		{
			if (Engine.GetMainLoop() is SceneTree tree)
			{
				World3D world = tree.Root.World3D;
				Godot.Environment env = world.Environment ?? world.FallbackEnvironment;

				if (env != null)
				{
					env.TonemapExposure = v.As<float>();
				}
			}
		},

		[(SettingsMap.Section.GENERAL, SettingsMap.General.LANGUAGE)] = v =>
			TranslationServer.SetLocale(((Languagues)v.As<int>()).ToString())
	};
	#endregion

	public override void _EnterTree()
	{
		Instance = this;
		LoadSettings();
		ApplySettings();
	}

	public override void _ExitTree()
	{
		SaveSettings();
		Instance = null;
	}

	public static IEnumerable<string> GetSettingKeys(string section) =>
		_defaultSettings.Where(entry => entry.Section == section).Select(entry => entry.Key);

	public Variant GetSetting(string section, string key, Variant defaultValue = default) =>
		_config.GetValue(section, key, defaultValue);

	public T GetSetting<[MustBeVariant] T>(string section, string key, Variant defaultValue = default) =>
		_config.GetValue(section, key, defaultValue).As<T>();

	public void SetSetting(string section, string key, Variant value)
	{
		_config.SetValue(section, key, value);
		_isDirty = true;

		ApplySetting(section, key, value);
		EmitSignal(SignalName.SettingChanged, section, key, value);
	}

	public void ResetToDefault()
	{
		SetDefaultConfig();
		SaveSettings();
		ApplySettings();
	}

	public void SaveSettings()
	{
		if (!_isDirty)
		{
			return;
		}

		Error err = _config.Save(SETTINGS_PATH);

		if (err != Error.Ok)
		{
			GD.PushError("Failed to save user settings");
		}

		_isDirty = false;
	}

	public void ApplySettings()
	{
		foreach (SettingEntry entry in _defaultSettings)
		{
			Variant value = GetSetting(entry.Section, entry.Key);
			ApplySetting(entry.Section, entry.Key, value);
		}
	}

	private void LoadSettings()
	{
		Error err = _config.Load(SETTINGS_PATH);

		if (err != Error.Ok)
		{
			SetDefaultConfig();
			SaveSettings();
		}
		else
		{
			ValidateDefaultConfig();
			SaveSettings();
		}
	}

	private void ValidateDefaultConfig()
	{
		foreach (SettingEntry entry in _defaultSettings)
		{
			if (!_config.HasSectionKey(entry.Section, entry.Key))
			{
				_config.SetValue(entry.Section, entry.Key, entry.DefaultValue);
				_isDirty = true;
			}
		}
	}

	private void SetDefaultConfig()
	{
		foreach (SettingEntry entry in _defaultSettings)
		{
			_config.SetValue(entry.Section, entry.Key, entry.DefaultValue);
			EmitSignal(SignalName.SettingChanged, entry.Section, entry.Key, entry.DefaultValue);
		}

		_isDirty = true;
	}

	private static void ApplySetting(string section, string key, Variant value)
	{
		if (_applySettingMap.TryGetValue((section, key), out Action<Variant> action))
		{
			action(value);
		}
		else if (section == SettingsMap.Section.KEYBINDS)
		{
			ApplyKeybindsSetting(key, value);
		}
		else
		{
			GD.PushWarning($"No callback for {section}:{key}");
		}
	}

	private static void ApplyKeybindsSetting(string action, Variant keyboardKey)
	{
		string keyString = keyboardKey.AsString().Replace(" ", string.Empty);
		if (!Enum.TryParse(keyString, true, out Key keyCode))
		{
			GD.PushError($"Invalid key name: {keyString}");
			return;
		}

		if (!InputMap.HasAction(action))
		{
			InputMap.AddAction(action);
		}

		InputMap.ActionEraseEvents(action);
		var ev = new InputEventKey { Keycode = keyCode };
		InputMap.ActionAddEvent(action, ev);
	}

	private readonly struct SettingEntry(string section, string key, Variant value)
	{
		public readonly string Section = section;
		public readonly string Key = key;
		public readonly Variant DefaultValue = value;
	}
}
