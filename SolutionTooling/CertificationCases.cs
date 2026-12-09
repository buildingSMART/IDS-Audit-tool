using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace idsTool.tests.Helpers;

public enum CertificationOutcome
{
	Pass,
	Fail,
	InvalidIds
}

public enum CertificationIfcSchema
{
	Ifc2X3,
	Ifc4,
	Ifc4X3Add2
}

public sealed class CertificationCase
{
	internal CertificationCase(string testId, string ids, string? ifc, CertificationIfcSchema? ifcSchema,
		CertificationOutcome expected, string? description)
	{
		TestId = testId;
		Ids = ids;
		Ifc = ifc;
		IfcSchema = ifcSchema;
		Expected = expected;
		Description = description;
	}

	public string TestId { get; }
	public string Ids { get; }
	public string? Ifc { get; }
	public CertificationIfcSchema? IfcSchema { get; }
	public CertificationOutcome Expected { get; }
	public string? Description { get; }
}

/// <summary>Reads version 1.0 certification cases; paths are relative to the JSON file.</summary>
public sealed class CertificationCases
{
	public const string FileName = "certification-cases.json";

	private CertificationCases(string? schema, string version, string source, IReadOnlyList<CertificationCase> cases)
	{
		Schema = schema;
		Version = version;
		Source = source;
		Cases = cases;
	}

	public string? Schema { get; }
	public string Version { get; }
	public string Source { get; }
	public IReadOnlyList<CertificationCase> Cases { get; }

	public static CertificationCases Load(string path) => Parse(File.ReadAllText(path));

	public static CertificationCases Parse(string json)
	{
		using var document = JsonDocument.Parse(json);
		var root = ReadObject(document.RootElement, "$", "$schema", "version", "source", "cases");
		var schema = OptionalString(root, "$schema", "$.$schema");
		var version = RequiredString(root, "version", "$.version");
		if (version != "1.0")
			throw new JsonException("$.version must be '1.0'.");
		var source = RequiredString(root, "source", "$.source");
		if (!root.TryGetValue("cases", out var array) || array.ValueKind != JsonValueKind.Array)
			throw new JsonException("$.cases is required and must be an array.");

		var cases = new List<CertificationCase>();
		foreach (var item in array.EnumerateArray())
			cases.Add(ReadCase(item, cases.Count));
		return new CertificationCases(schema, version, source, cases.AsReadOnly());
	}

	private static CertificationCase ReadCase(JsonElement element, int index)
	{
		var path = $"$.cases[{index}]";
		var properties = ReadObject(element, path, "testId", "ids", "ifc", "ifcSchema", "expected", "description");
		var testId = RequiredString(properties, "testId", path + ".testId");
		var ids = RequiredString(properties, "ids", path + ".ids");
		var ifc = OptionalString(properties, "ifc", path + ".ifc");
		var schema = OptionalString(properties, "ifcSchema", path + ".ifcSchema");
		var description = OptionalString(properties, "description", path + ".description");
		var expected = RequiredString(properties, "expected", path + ".expected") switch
		{
			"pass" => CertificationOutcome.Pass,
			"fail" => CertificationOutcome.Fail,
			"invalid_ids" => CertificationOutcome.InvalidIds,
			_ => throw new JsonException(path + ".expected must be 'pass', 'fail', or 'invalid_ids'.")
		};
		CertificationIfcSchema? ifcSchema = schema switch
		{
			null => null,
			"IFC2X3" => CertificationIfcSchema.Ifc2X3,
			"IFC4" => CertificationIfcSchema.Ifc4,
			"IFC4X3_ADD2" => CertificationIfcSchema.Ifc4X3Add2,
			_ => throw new JsonException(path + ".ifcSchema must be 'IFC2X3', 'IFC4', or 'IFC4X3_ADD2'.")
		};
		if (expected == CertificationOutcome.InvalidIds)
		{
			if (ifc != null || ifcSchema != null)
				throw new JsonException(path + " must not contain ifc or ifcSchema for invalid_ids.");
		}
		else if (ifc == null || ifcSchema == null)
			throw new JsonException(path + " must contain ifc and ifcSchema for pass or fail.");

		return new CertificationCase(testId, ids, ifc, ifcSchema, expected, description);
	}

	private static Dictionary<string, JsonElement> ReadObject(JsonElement element, string path, params string[] allowed)
	{
		if (element.ValueKind != JsonValueKind.Object)
			throw new JsonException(path + " must be an object.");
		var allowedNames = new HashSet<string>(allowed, StringComparer.Ordinal);
		var properties = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
		foreach (var property in element.EnumerateObject())
		{
			if (!allowedNames.Contains(property.Name))
				throw new JsonException(path + " contains unknown property '" + property.Name + "'.");
			if (properties.ContainsKey(property.Name))
				throw new JsonException(path + " contains duplicate property '" + property.Name + "'.");
			properties.Add(property.Name, property.Value);
		}
		return properties;
	}

	private static string RequiredString(Dictionary<string, JsonElement> properties, string name, string path)
	{
		if (!properties.TryGetValue(name, out var value))
			throw new JsonException(path + " is required.");
		return ReadString(value, path);
	}

	private static string? OptionalString(Dictionary<string, JsonElement> properties, string name, string path)
	{
		return properties.TryGetValue(name, out var value) ? ReadString(value, path) : null;
	}

	private static string ReadString(JsonElement value, string path)
	{
		if (value.ValueKind != JsonValueKind.String)
			throw new JsonException(path + " must be a string.");
		return value.GetString()!;
	}
}
