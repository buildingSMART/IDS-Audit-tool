using AwesomeAssertions;
using idsTool.tests.Helpers;
using System;
using System.IO;
using System.Text.Json;
using Xunit;

namespace idsLib.tests;

public class CertificationCasesTests
{
	[Fact]
	public void ParseReadsAllFieldsAndOutcomes()
	{
		const string json = """
			{
			  "$schema": "./certification-cases.schema.json",
			  "version": "1.0",
			  "source": "test-suite.json",
			  "cases": [
				{ "testId": "one", "ids": "a/one.ids", "ifc": "a/one.ifc", "ifcSchema": "IFC2X3", "expected": "pass", "description": "first" },
				{ "testId": "two", "ids": "a/two.ids", "ifc": "a/two.ifc", "ifcSchema": "IFC4", "expected": "fail" },
				{ "testId": "three", "ids": "a/three.ids", "ifc": "a/three.ifc", "ifcSchema": "IFC4X3_ADD2", "expected": "pass" },
				{ "testId": "four", "ids": "a/four.ids", "expected": "invalid_ids" }
			  ]
			}
			""";

		var result = CertificationCases.Parse(json);

		result.Schema.Should().Be("./certification-cases.schema.json");
		result.Version.Should().Be("1.0");
		result.Source.Should().Be("test-suite.json");
		result.Cases.Should().HaveCount(4);
		var first = result.Cases[0];
		first.TestId.Should().Be("one");
		first.Ids.Should().Be("a/one.ids");
		first.Ifc.Should().Be("a/one.ifc");
		first.IfcSchema.Should().Be(CertificationIfcSchema.Ifc2X3);
		first.Expected.Should().Be(CertificationOutcome.Pass);
		first.Description.Should().Be("first");
		result.Cases[1].Expected.Should().Be(CertificationOutcome.Fail);
		result.Cases[1].IfcSchema.Should().Be(CertificationIfcSchema.Ifc4);
		result.Cases[1].Description.Should().BeNull();
		result.Cases[2].IfcSchema.Should().Be(CertificationIfcSchema.Ifc4X3Add2);
		result.Cases[3].Expected.Should().Be(CertificationOutcome.InvalidIds);
		result.Cases[3].Ifc.Should().BeNull();
		result.Cases[3].IfcSchema.Should().BeNull();
	}

	[Theory]
	[InlineData("null")]
	[InlineData("{")]
	[InlineData("{}")]
	[InlineData("{\"version\":\"2.0\",\"source\":\"x\",\"cases\":[]}")]
	[InlineData("{\"version\":\"1.0\",\"source\":null,\"cases\":[]}")]
	[InlineData("{\"version\":\"1.0\",\"source\":\"x\",\"cases\":{},\"extra\":true}")]
	[InlineData("{\"version\":\"1.0\",\"version\":\"1.0\",\"source\":\"x\",\"cases\":[]}")]
	[InlineData("{\"version\":\"1.0\",\"source\":\"x\",\"cases\":{}}")]
	[InlineData("{\"version\":\"1.0\",\"source\":\"x\",\"cases\":[null]}")]
	[InlineData("{\"version\":\"1.0\",\"source\":\"x\",\"cases\":[{\"ids\":\"x\",\"expected\":\"invalid_ids\"}]}")]
	[InlineData("{\"version\":\"1.0\",\"source\":\"x\",\"cases\":[{\"testId\":\"t\",\"ids\":\"x\",\"expected\":\"unknown\"}]}")]
	[InlineData("{\"version\":\"1.0\",\"source\":\"x\",\"cases\":[{\"testId\":\"t\",\"ids\":\"x\",\"expected\":\"pass\"}]}")]
	[InlineData("{\"version\":\"1.0\",\"source\":\"x\",\"cases\":[{\"testId\":\"t\",\"ids\":\"x\",\"expected\":\"fail\",\"ifc\":\"a\"}]}")]
	[InlineData("{\"version\":\"1.0\",\"source\":\"x\",\"cases\":[{\"testId\":\"t\",\"ids\":\"x\",\"expected\":\"pass\",\"ifcSchema\":\"IFC4\"}]}")]
	[InlineData("{\"version\":\"1.0\",\"source\":\"x\",\"cases\":[{\"testId\":\"t\",\"ids\":\"x\",\"expected\":\"pass\",\"ifc\":\"a\",\"ifcSchema\":\"IFC5\"}]}")]
	[InlineData("{\"version\":\"1.0\",\"source\":\"x\",\"cases\":[{\"testId\":\"t\",\"ids\":\"x\",\"expected\":\"invalid_ids\",\"ifc\":\"a\"}]}")]
	[InlineData("{\"version\":\"1.0\",\"source\":\"x\",\"cases\":[{\"testId\":\"t\",\"ids\":\"x\",\"expected\":\"invalid_ids\",\"ifcSchema\":\"IFC4\"}]}")]
	[InlineData("{\"version\":\"1.0\",\"source\":\"x\",\"cases\":[{\"testId\":\"t\",\"ids\":\"x\",\"expected\":\"invalid_ids\",\"ifc\":null}]}")]
	[InlineData("{\"version\":\"1.0\",\"source\":\"x\",\"cases\":[{\"testId\":\"t\",\"ids\":\"x\",\"expected\":\"invalid_ids\",\"extra\":true}]}")]
	public void InvalidDocumentsAreRejected(string json)
	{
		Action parse = () => CertificationCases.Parse(json);
		parse.Should().Throw<JsonException>();
	}

	[Fact]
	public void ReadsCertificationCasesFromIdsRepository()
	{
		var file = BuildingSmartRepoFiles.GetDocumentation(CertificationCases.FileName, Path.Combine("ImplementersDocumentation", "TestCases"));
		Assert.SkipWhen(!file.Exists, "IDS certification cases are not available.");

		var result = CertificationCases.Load(file.FullName);
		result.Version.Should().Be("1.0");
		result.Source.Should().Be("test-suite.json");
		result.Cases.Should().NotBeEmpty();
		result.Cases.Should().OnlyContain(c => c.TestId.Length > 0 && c.Ids.Length > 0);
	}

	[Fact]
	public void LoadReadsFileAndPropagatesFileErrors()
	{
		var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".json");
		try
		{
			File.WriteAllText(path, "{\"version\":\"1.0\",\"source\":\"suite.json\",\"cases\":[]}");
			var result = CertificationCases.Load(path);
			result.Schema.Should().BeNull();
			result.Source.Should().Be("suite.json");
			result.Cases.Should().BeEmpty();
		}
		finally
		{
			File.Delete(path);
		}
		Action load = () => CertificationCases.Load(path);
		load.Should().Throw<FileNotFoundException>();
	}
}
