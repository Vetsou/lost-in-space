using Godot;

namespace LostInSpace.Scripts.Extensions;

public static class ShaderExtensions
{
	public static Dictionary<string, Variant.Type> GetShaderUniforms(this Shader shader)
	{
		Dictionary<string, Variant.Type> uniforms = [];
		foreach (Variant uniform in shader.GetShaderUniformList())
		{
			Godot.Collections.Dictionary info = uniform.AsGodotDictionary();
			uniforms[info["name"].AsString()] = (Variant.Type)info["type"].AsInt32();
		}

		return uniforms;
	}
}
