using Godot;

namespace LostInSpace.Scripts.Audio;

public static class AudioBuses
{
	public static readonly StringName Master = new("Master");
	public static readonly int MasterId = AudioServer.GetBusIndex(Master);
	public static readonly StringName Music = new("Music");
	public static readonly int MusicId = AudioServer.GetBusIndex(Music);
	public static readonly StringName Sound = new("Sound");
	public static readonly int SoundId = AudioServer.GetBusIndex(Sound);
}
