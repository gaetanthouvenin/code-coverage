// ------------------------------------------------------------------------------------------------
// <copyright file="OrganizationsMapperTests.cs" company="Gaëtan Thouvenin">
//   Copyright (c) Gaëtan Thouvenin. All rights reserved.
// </copyright>
// ------------------------------------------------------------------------------------------------

using Mediator;

using CodeCoverage.Web.Mapping;

namespace CodeCoverage.Web.Tests.Mapping;

public sealed class OrganizationsMapperTests
{
  #region Fields

  private readonly ISender _sender = A.Fake<ISender>();

  #endregion

  #region Properties

  private static CancellationToken Ct => TestContext.Current.CancellationToken;

  #endregion

  #region Methods

  // Only the forges with connections have a connection page, written as the console writes them.
  [Fact]
  public void HasConnectionPage_ShouldOnlyAcceptTheForgesWithConnections()
  {
    foreach (var forge in new[] { "azure-devops", "bitbucket", "gitlab" })
    {
      OrganizationsMapper.HasConnectionPage(forge).ShouldBeTrue(forge);
    }

    foreach (var forge in new[] { "github", "gh", "Azure-DevOps", "unknown", string.Empty, null })
    {
      OrganizationsMapper.HasConnectionPage(forge).ShouldBeFalse(forge);
    }
  }

  // A GitHub organization has no connection: nothing is asked, and the page answers as for an unknown one.
  [Fact]
  public async Task GetOrganizationConnectionViewModelAsync_GitHub_ShouldAskNothing()
  {
    var connection = await _sender.GetOrganizationConnectionViewModelAsync("github", "octo-org", Ct);

    connection.ShouldBeNull();
    A.CallTo(_sender).MustNotHaveHappened();
  }

  [Fact]
  public async Task RotateConnectionSecretAsync_GitHub_ShouldAskNothing()
  {
    var rotated = await _sender.RotateConnectionSecretAsync("github", "octo-org", "azure-devops-1", Ct);

    rotated.ShouldBeFalse();
    A.CallTo(_sender).MustNotHaveHappened();
  }

  [Fact]
  public async Task ConnectionMethods_NullSender_ShouldThrow()
  {
    await Should.ThrowAsync<ArgumentNullException>(() => OrganizationsMapper.GetOrganizationConnectionViewModelAsync(null!, "azure-devops", "fabrikam", Ct));
    await Should.ThrowAsync<ArgumentNullException>(() => OrganizationsMapper.RotateConnectionSecretAsync(null!, "azure-devops", "fabrikam", "azure-devops-1", Ct));
  }

  #endregion
}
