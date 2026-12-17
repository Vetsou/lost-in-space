using LostInSpace.Scripts.Audio;
using LostInSpace.Scripts.Gameplay.Platforms;
using LostInSpace.Scripts.Rendering;

namespace LostInSpace.Scripts.Gameplay.Data;

public class LevelStyle(Dictionary<PlatformType, LevelStyle.Entry> entries)
{
	public readonly record struct Entry(VisualData Visual, AudioData Audio);

	public VisualData GetVisualData(PlatformType type) => entries[type].Visual;
	public AudioData GetAudioData(PlatformType type) => entries[type].Audio;
}
