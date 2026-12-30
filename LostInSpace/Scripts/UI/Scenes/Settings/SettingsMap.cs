namespace LostInSpace.Scripts.UI.Scenes.Settings;

public static class SettingsMap
{
	public static class Section
	{
		public const string GENERAL = "General";
		public const string AUDIO = "Audio";
		public const string VIDEO = "Video";
		public const string KEYBINDS = "Keybindings";
	}

	public static class General
	{
		public const string LANGUAGE = "language";
	}

	public static class Audio
	{
		public const string MASTER_VOLUME = "master_volume";
		public const string MUSIC_VOLUME = "music_volume";
		public const string SFX_VOLUME = "sfx_volume";
	}

	public static class Video
	{
		public const string SCREEN_MODE = "screen_mode";
		public const string RENDERING_SCALE = "rendering_scale";
		public const string FRAME_RATE = "frame_rate";
		public const string VSYNC = "vsync";
		public const string ANTI_ALIASING = "anti_aliasing";
		public const string BRIGHTNESS = "brightness";
	}

	public static class Keys
	{
		public const string MOVE_LEFT = "move_left";
		public const string MOVE_RIGHT = "move_right";
		public const string MOVE_UP = "move_up";
		public const string MOVE_DOWN = "move_down";
		public const string PAUSE = "pause";
		public const string RESTART = "restart";
	}
}
