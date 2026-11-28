// ------------------------------------------------------------------------------------------------
// <copyright file="ForgeConnectionSummaryTests.cs" company="Gaëtan Thouvenin">
//   Copyright (c) Gaëtan Thouvenin. All rights reserved.
// </copyright>
// ------------------------------------------------------------------------------------------------

using CodeCoverage.Domain.Connections;
using CodeCoverage.Domain.Organizations;

namespace CodeCoverage.Domain.Tests.Connections;

public sealed class ForgeConnectionSummaryTests
{
  #region Fields

  private static readonly DateTimeOffset Now = new(2026, 11, 20, 8, 0, 0, TimeSpan.Zero);

  #endregion

  #region Methods

  [Fact]
  public void Of_RotatedWebhookSecret_ShouldTellOnlyThatAPreviousOneIsAccepted()
  {
    var connection = Connection();
    connection.RotateWebhookSecret("protected(new)");

    var summary = ForgeConnectionSummary.Of(connection, []);

    summary.HasPreviousWebhookSecret.ShouldBeTrue();
    summary.ToString().ShouldNotContain("protected(");
  }

  [Fact]
  public void Of_NeverRotated_ShouldHaveNoPreviousWebhookSecret() => ForgeConnectionSummary.Of(Connection(), []).HasPreviousWebhookSecret.ShouldBeFalse();

  [Fact]
  public void Of_Null_ShouldThrow()
  {
    Should.Throw<ArgumentNullException>(() => ForgeConnectionSummary.Of(null!, []));
    Should.Throw<ArgumentNullException>(() => ForgeConnectionSummary.Of(Connection(), null!));
  }

  private static ForgeConnection Connection() =>
    ForgeConnection.Create(
      "azure-devops-1",
      42,
      Forge.AzureDevOps,
      ForgeConnectionKind.AzureDevOpsEntraApplication,
      "8c5b2d1e-0000-4000-8000-000000000001",
      new Uri("https://dev.azure.com/fabrikam/"),
      null,
      null,
      "protected(credential)",
      "protected(secret)",
      null,
      Now
    );

  #endregion
}
