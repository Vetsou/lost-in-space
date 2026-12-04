using Godot;
using LostInSpace.Scripts.Audio;
using LostInSpace.Scripts.Extensions;
using LostInSpace.Scripts.Gameplay.Platforms;
using LostInSpace.Scripts.Rendering;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using FileAccess = Godot.FileAccess;

namespace LostInSpace.Scripts.Gameplay.Data;

public class LevelStyleLoader
{
	private const string DEFAULT_STYLE_NAME = "Default";
	private readonly ShaderMaterial _defaultMaterial = ResourceLoader.Load<ShaderMaterial>("uid://cyu7m68i6lh30");
	private string GetStyleFilePath(string styleName) => $"res://Resources/Styles/{styleName}/Style.json";

	public LevelStyle LoadOrDefault(string styleName)
	{
		try
		{
			return Load(styleName);
		}
		catch (Exception e)
		{
			GD.PushError($"{e.Message}. Falling back to the default style");
			return Load(DEFAULT_STYLE_NAME);
		}
	}

	public LevelStyle Load(string styleName)
	{
		string styleFilePath = GetStyleFilePath(styleName);

		if (!FileAccess.FileExists(styleFilePath))
		{
			throw new Exception($"Style file '{styleFilePath}' does not exist");
		}

		LevelStyleData data = JsonConvert.DeserializeObject<LevelStyleData>(FileAccess.GetFileAsString(styleFilePath));
		data.Validate();

		Dictionary<PlatformType, LevelStyle.Entry> entries = [];
		foreach (PlatformType type in Enum.GetValues<PlatformType>())
		{
			entries[type] = LoadEntry(data.Platforms[type], styleFilePath.GetBaseDir(), $"Style '{styleName}', platform {type}");
		}

		return new LevelStyle(entries);
	}

	public Mesh ExtractMesh(PackedScene scene)
	{
		Node root = scene.Instantiate();
		try
		{
			MeshInstance3D instance = root as MeshInstance3D
				?? root.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>().FirstOrDefault();
			return instance?.Mesh;
		}
		finally
		{
			root.Free();
		}
	}

	private LevelStyle.Entry LoadEntry(PlatformStyleData data, string styleDir, string context)
	{
		var visual = new VisualData
		{
			Mesh = LoadMesh(ResolvePath(data.Model, styleDir, context), context),
			Material = CreateMaterial(data, styleDir, context),
			Albedo = ParseColor(data.Color, context)
		};

		var audio = new AudioData
		{
			EnterSound = LoadResourceOptional<AudioStream>(ResolvePath(data.Sounds?.OnEnter, styleDir, context), context),
			ExitSound = LoadResourceOptional<AudioStream>(ResolvePath(data.Sounds?.OnExit, styleDir, context), context)
		};

		return new LevelStyle.Entry(visual, audio);
	}

	private string ResolvePath(string path, string styleDir, string context)
	{
		if (string.IsNullOrWhiteSpace(path))
		{
			return null;
		}

		if (!path.IsRelativePath() || path.Contains(".."))
		{
			throw new Exception($"{context}: asset '{path}' must be relative to the style folder and not contain path escapes");
		}

		return styleDir.PathJoin(path).SimplifyPath();
	}

	private Mesh LoadMesh(string path, string context)
	{
		Resource resource = LoadResourceOptional<Resource>(path, context);
		Mesh mesh = resource switch
		{
			Mesh directMesh => directMesh,
			PackedScene scene => ExtractMesh(scene),
			_ => throw new Exception($"{context}: model '{path}' is neither a mesh nor a scene")
		};

		return mesh ?? throw new Exception($"{context}: model '{path}' contains no mesh");
	}

	private Material CreateMaterial(PlatformStyleData data, string styleDir, string context)
	{
		string shaderPath = ResolvePath(data.Shader, styleDir, context);
		bool hasParameters = data.ShaderParameters is { Count: > 0 };

		if (shaderPath == null && !hasParameters)
		{
			return _defaultMaterial;
		}

		Shader shader = LoadResourceOptional<Shader>(shaderPath, context) ?? _defaultMaterial.Shader;
		if (shader.GetMode() != Shader.Mode.Spatial)
		{
			throw new Exception($"{context}: shader '{shader.ResourcePath}' is not a spatial shader");
		}

		Dictionary<string, Variant.Type> uniforms = shader.GetShaderUniforms();
		var material = new ShaderMaterial { Shader = shader };

		if (!hasParameters)
		{
			return material;
		}

		foreach ((string name, JToken value) in data.ShaderParameters)
		{
			if (!uniforms.TryGetValue(name, out Variant.Type type))
			{
				throw new Exception($"{context}: shader '{shader.ResourcePath}' has no uniform '{name}'");
			}

			material.SetShaderParameter(name, ConvertParameter(name, value, type, styleDir, context));
		}

		return material;
	}


	private class InvalidShaderParameterException(string context, string paramName, JToken value, Variant.Type type) : Exception
	{
		public override string Message => $"{context}: parameter '{paramName}' value '{value.ToString(Formatting.None)}' is not valid for a {type} uniform";
	}

	private Variant ConvertParameter(string name, JToken value, Variant.Type type, string styleDir, string context)
	{
		float[] ReadFloats(params int[] allowedLengths)
		{
			if (value is not JArray array
				|| !allowedLengths.Contains(array.Count)
				|| array.Any(item => item.Type is not (JTokenType.Float or JTokenType.Integer)))
			{
				throw new InvalidShaderParameterException(context, name, value, type);
			}

			return array.Select(item => item.Value<float>()).ToArray();
		}

		switch (type)
		{
			case Variant.Type.Float:
				return value.Type is JTokenType.Float or JTokenType.Integer ? value.Value<float>() : throw new InvalidShaderParameterException(context, name, value, type);
			case Variant.Type.Int:
				return value.Type == JTokenType.Integer ? value.Value<int>() : throw new InvalidShaderParameterException(context, name, value, type);
			case Variant.Type.Bool:
				return value.Type == JTokenType.Boolean ? value.Value<bool>() : throw new InvalidShaderParameterException(context, name, value, type);
			case Variant.Type.Vector2:
				float[] v2 = ReadFloats(2);
				return new Vector2(v2[0], v2[1]);
			case Variant.Type.Vector3:
				float[] v3 = ReadFloats(3);
				return new Vector3(v3[0], v3[1], v3[2]);
			case Variant.Type.Vector4:
				float[] v4 = ReadFloats(4);
				return new Vector4(v4[0], v4[1], v4[2], v4[3]);
			case Variant.Type.Color:
				if (value.Type == JTokenType.String)
				{
					return ParseColor(value.Value<string>(), context);
				}

				float[] c = ReadFloats(3, 4);
				return new Color(c[0], c[1], c[2], c.Length == 4 ? c[3] : 1f);
			case Variant.Type.Object:
				return value.Type == JTokenType.String
					? LoadResourceOptional<Texture2D>(ResolvePath(value.Value<string>(), styleDir, context), context)
					: throw new InvalidShaderParameterException(context, name, value, type);
			default:
				throw new Exception($"{context}: parameter '{name}' has an unsupported uniform type {type}");
		}
	}

	private Color ParseColor(string color, string context)
	{
		if (string.IsNullOrWhiteSpace(color))
		{
			return Colors.White;
		}

		return Color.HtmlIsValid(color) ? Color.FromHtml(color) : throw new Exception($"{context}: invalid color '{color}'");
	}

	private T LoadResourceOptional<T>(string path, string context) where T : Resource
	{
		if (!ResourceLoader.Exists(path))
		{
			return null;
		}

		if (ResourceLoader.Load(path) is not T load)
		{
			throw new Exception($"{context}: asset '{path}' is not a {typeof(T).Name}");
		}

		return load;
	}
}
