using AwesomeAssertions;
using idsTool.tests.Helpers;
using System;
using System.IO;
using System.Linq;
using Xunit;

namespace idsLib.tests;

public class BuildingSmartRepoFilesTests
{
	[Fact]
	public void IdsFilesAreReturnedRecursivelyWithDefaultAuditLogic()
	{
		var root = new DirectoryInfo(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")));
		var nested = root.CreateSubdirectory("nested");
		try
		{
			var first = Path.Combine(root.FullName, "first.ids");
			var second = Path.Combine(nested.FullName, "second.ids");
			File.WriteAllText(first, "");
			File.WriteAllText(second, "");
			File.WriteAllText(Path.Combine(nested.FullName, "other.ifc"), "");

			var cases = BuildingSmartRepoFiles.GetIdsTestCaseFilesInDirectory(root).ToArray();
			cases.Select(x => root.FullName + x.File).Should().BeEquivalentTo(first, second);
			cases.Should().OnlyContain(x => x.Logic == BuildingSmartRepoFiles.AuditLogic.Default);
		}
		finally
		{
			root.Delete(true);
		}
	}

	[Fact]
	public void CertificationOutcomesDetermineLogicWithoutDuplicatingFiles()
	{
		var root = new DirectoryInfo(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")));
		var nested = root.CreateSubdirectory("nested");
		try
		{
			File.WriteAllText(Path.Combine(nested.FullName, "bad.ids"), "");
			File.WriteAllText(Path.Combine(nested.FullName, "valid.ids"), "");
			File.WriteAllText(Path.Combine(root.FullName, "unlisted.ids"), "");
			File.WriteAllText(Path.Combine(root.FullName, CertificationCases.FileName), """
				{"version":"1.0","source":"test-suite.json","cases":[
				  {"testId":"bad","ids":"nested/bad.ids","expected":"invalid_ids"},
				  {"testId":"pass","ids":"nested/valid.ids","ifc":"a.ifc","ifcSchema":"IFC4","expected":"pass"},
				  {"testId":"fail","ids":"nested/valid.ids","ifc":"b.ifc","ifcSchema":"IFC4","expected":"fail"}
				]}
				""");

			var cases = BuildingSmartRepoFiles.GetIdsTestCaseFilesInDirectory(root).ToDictionary(x => root.FullName + x.File, x => x.Logic);
			cases.Should().HaveCount(3);
			cases[Path.Combine(nested.FullName, "bad.ids")].Should().Be(BuildingSmartRepoFiles.AuditLogic.IgnoreContent | BuildingSmartRepoFiles.AuditLogic.ExpectedInvalid);
			cases[Path.Combine(nested.FullName, "valid.ids")].Should().Be(BuildingSmartRepoFiles.AuditLogic.Default);
			cases[Path.Combine(root.FullName, "unlisted.ids")].Should().Be(BuildingSmartRepoFiles.AuditLogic.Default);
		}
		finally
		{
			root.Delete(true);
		}
	}

	[Fact]
	public void InvalidOrConflictingCertificationMetadataIsReported()
	{
		var root = new DirectoryInfo(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")));
		root.Create();
		try
		{
			var manifest = Path.Combine(root.FullName, CertificationCases.FileName);
			File.WriteAllText(manifest, "{");
			Action malformed = () => BuildingSmartRepoFiles.GetIdsTestCaseFilesInDirectory(root).ToArray();
			malformed.Should().Throw<System.Text.Json.JsonException>();

			File.WriteAllText(manifest, """
				{"version":"1.0","source":"suite.json","cases":[
				  {"testId":"bad","ids":"nested/bad.ids","expected":"invalid_ids"},
				  {"testId":"good","ids":"nested/./bad.ids","ifc":"a.ifc","ifcSchema":"IFC4","expected":"pass"}
				]}
				""");
			Action conflicting = () => BuildingSmartRepoFiles.GetIdsTestCaseFilesInDirectory(root).ToArray();
			conflicting.Should().Throw<InvalidDataException>().WithMessage("*conflicting*");
		}
		finally
		{
			root.Delete(true);
		}
	}

	[Fact]
	public void MissingDirectoryProducesSkippableDefaultRow()
	{
		var missing = new DirectoryInfo(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")));
		var cases = BuildingSmartRepoFiles.GetIdsTestCaseFilesInDirectory(missing).ToArray();

		cases.Should().ContainSingle();
		cases[0].File.Should().BeEmpty();
		cases[0].Logic.Should().Be(BuildingSmartRepoFiles.AuditLogic.Default);
	}
}
