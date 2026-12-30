using Godot;

namespace LostInSpace.Scripts.UI.Scenes.Settings;

public partial class KeybindsPanel : Control
{
	[Signal]
	public delegate void RebindStateChangedEventHandler(bool active);

	[Export] private Button _moveUpButton;
	[Export] private Button _moveDownButton;
	[Export] private Button _moveLeftButton;
	[Export] private Button _moveRightButton;
	[Export] private Button _pauseButton;
	[Export] private Button _restartButton;

	private string WaitingForAction { get; set; } = null;
	private Godot.Collections.Dictionary<string, Button> _actionButtons;

	public override void _Ready()
	{
		SetProcessInput(false);

		_actionButtons = new()
		{
			{ SettingsMap.Keys.MOVE_UP, _moveUpButton },
			{ SettingsMap.Keys.MOVE_DOWN, _moveDownButton },
			{ SettingsMap.Keys.MOVE_LEFT, _moveLeftButton },
			{ SettingsMap.Keys.MOVE_RIGHT, _moveRightButton },
			{ SettingsMap.Keys.PAUSE, _pauseButton },
			{ SettingsMap.Keys.RESTART, _restartButton },
		};

		foreach (KeyValuePair<string, Button> kvp in _actionButtons)
		{
			string action = kvp.Key;
			Button button = kvp.Value;

			button.Text = ConfigManager.Instance.GetSetting<string>(SettingsMap.Section.KEYBINDS, action);
			button.Pressed += () => StartRebind(action);
		}

		ConfigManager.Instance.Connect(ConfigManager.SignalName.SettingChanged, Callable.From<string, string, Variant>(UpdateButtonText));
	}

	private void StartRebind(string action)
	{
		if (!string.IsNullOrEmpty(WaitingForAction))
		{
			return;
		}

		WaitingForAction = action;
		EmitSignal(SignalName.RebindStateChanged, true);

		Button actionButton = _actionButtons[action];
		actionButton.Text = "Press a key...";
		actionButton.Disabled = true;
		actionButton.ReleaseFocus();

		SetProcessInput(true);
	}

	public override void _Input(InputEvent @event)
	{
		if (@event is InputEventKey keyEvent && keyEvent.Pressed)
		{
			GetViewport().SetInputAsHandled();
			SetProcessInput(false);
			FinishRebind(keyEvent);
		}
	}

	private void FinishRebind(InputEventKey keyEvent)
	{
		string keyName = OS.GetKeycodeString(keyEvent.Keycode);

		foreach (string action in ConfigManager.GetSettingKeys(SettingsMap.Section.KEYBINDS))
		{
			if (action == WaitingForAction)
			{
				continue;
			}

			if (ConfigManager.Instance.GetSetting(SettingsMap.Section.KEYBINDS, action).As<string>() == keyName)
			{
				string oldKeyName = ConfigManager.Instance.GetSetting(SettingsMap.Section.KEYBINDS, WaitingForAction).As<string>();
				ConfigManager.Instance.SetSetting(SettingsMap.Section.KEYBINDS, WaitingForAction, keyName);
				ConfigManager.Instance.SetSetting(SettingsMap.Section.KEYBINDS, action, oldKeyName);
				EndRebind();
				return;
			}
		}

		ConfigManager.Instance.SetSetting(SettingsMap.Section.KEYBINDS, WaitingForAction, keyName);
		EndRebind();
	}

	private void EndRebind()
	{
		Button button = _actionButtons[WaitingForAction];
		button.Disabled = false;

		WaitingForAction = null;
		EmitSignal(SignalName.RebindStateChanged, false);
	}

	private void UpdateButtonText(string section, string key, Variant value)
	{
		if (section != SettingsMap.Section.KEYBINDS)
		{
			return;
		}

		if (!_actionButtons.TryGetValue(key, out Button button))
		{
			return;
		}

		button.Text = value.As<string>();
	}
}
