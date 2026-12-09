using AwesomeAssertions;
using idsTool.tests.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Xunit;

namespace idsTool.tests
{
	/// <summary>
	/// If these tests pass but the thest files are incoherent, rebuild the soluton.
	/// </summary>
	public class TestingSuiteSelfTests
	{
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
