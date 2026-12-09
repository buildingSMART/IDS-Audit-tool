using AwesomeAssertions;
using idsLib.tests.Helpers;
using idsTool.tests.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Xunit;

namespace idsLib.tests
{
	/// <summary>
	/// If these tests pass but the thest files are incoherent, rebuild the soluton.
	/// </summary>
	public class TestingSuiteSelfTests
	{
		[Fact]
		public void BackingTypesVariabilityTest()
		{
			var types = IdsLib.IfcSchema.SchemaInfo.AllDataTypes.Select(x=>x.BackingType).Distinct().ToList();
			var nullBacking = IdsLib.IfcSchema.SchemaInfo.AllDataTypes.Where(x => x.BackingType is null).ToList();
			types.Count.Should().Be(10);
		}

		[Fact]
		public void IdsRepositoryFileMethodsAreCoherent()
		{
			var files = BuildingSmartRepoFiles.GetIdsRepositoryTestCaseIdsFiles();
			files.Should().NotBeEmpty();
			foreach (var (path, logic) in files)
			{
				logic.Should().BeOneOf(BuildingSmartRepoFiles.AuditLogic.Default, BuildingSmartRepoFiles.AuditLogic.IgnoreContent | BuildingSmartRepoFiles.AuditLogic.ExpectedInvalid);
				if (path == "") // repository not found
					continue;
				var f = LoggerAndAuditHelpers.GetAndCheckDocumentationTestCaseFileInfo(path);
				f.Exists.Should().BeTrue($"{path} is returned from the automation code");
			}
		}
	}
}
