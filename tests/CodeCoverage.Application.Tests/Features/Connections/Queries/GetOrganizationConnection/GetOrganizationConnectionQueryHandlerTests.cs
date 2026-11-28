// ------------------------------------------------------------------------------------------------
// <copyright file="GetOrganizationConnectionQueryHandlerTests.cs" company="Gaëtan Thouvenin">
//   Copyright (c) Gaëtan Thouvenin. All rights reserved.
// </copyright>
// ------------------------------------------------------------------------------------------------

using System.Reflection;

using CodeCoverage.Application.Exceptions;
using CodeCoverage.Application.Features.Connections;
using CodeCoverage.Application.Features.Connections.Queries.GetOrganizationConnection;
using CodeCoverage.Application.Security;
using CodeCoverage.Domain.Connections;
using CodeCoverage.Domain.Organizations;
using CodeCoverage.Domain.Ports;

namespace CodeCoverage.Application.Tests.Features.Connections.Queries.GetOrganizationConnection;

public sealed class GetOrganizationConnectionQueryHandlerTests
{
  #region Fields

  private const long OrganizationId = 42;

  private const string Login = "fabrikam";

  private const string Credential = "protected(credential-value)";

  private const string WebhookSecret = "protected(webhook-secret-value)";

  private const string PreviousWebhookSecret = "protected(previous-webhook-secret-value)";

  private static readonly DateTimeOffset Now = new(2026, 11, 20, 8, 0, 0, TimeSpan.Zero);

  private readonly IForgeConnectionRepository _connections = A.Fake<IForgeConnectionRepository>();

  private readonly IForgeHookRepository _hooks = A.Fake<IForgeHookRepository>();

  private readonly ICurrentOrganization _organization = A.Fake<ICurrentOrganization>();

  private readonly List<ForgeConnection> _listed = [];

  private readonly GetOrganizationConnectionQueryHandler _handler;

  #endregion

  #region Ctors

  public GetOrganizationConnectionQueryHandlerTests()
  {
    A.CallTo(() => _organization.Id).Returns(OrganizationId);
    A.CallTo(() => _connections.ListForOrganizationAsync(OrganizationId, A<CancellationToken>._)).ReturnsLazily(() => (IReadOnlyList<ForgeConnection>)_listed);
    _handler = new GetOrganizationConnectionQueryHandler(_connections, _hooks, _organization);
  }

  #endregion

  #region Properties

  private static CancellationToken Ct => TestContext.Current.CancellationToken;

  #endregion

  #region Methods

  // Neither the credential nor a secret of the webhooks reaches the summary, not even protected: only whether a
  // previous secret is still accepted.
  [Fact]
  public async Task Handle_Connection_ShouldNeverExposeSecrets()
  {
    var connection = Connection("azure-devops-1", Now.AddDays(-30));
    connection.RotateWebhookSecret(WebhookSecret);
    _listed.Add(connection);

    var summary = await _handler.Handle(Query(), Ct);

    summary.HasPreviousWebhookSecret.ShouldBeTrue();
    var text = summary.ToString();
    var values = typeof(ForgeConnectionSummary).GetProperties(BindingFlags.Public | BindingFlags.Instance)
                                               .Select(p => p.GetValue(summary)?.ToString() ?? string.Empty)
                                               .ToList();

    foreach (var secret in new[] { Credential, WebhookSecret, PreviousWebhookSecret, "credential-value", "webhook-secret-value" })
    {
      text.ShouldNotContain(secret);
      values.ShouldAllBe(v => !v.Contains(secret, StringComparison.Ordinal));
    }

    typeof(ForgeConnectionSummary).GetProperties().Select(static p => p.Name).ShouldAllBe(static n => !n.Contains("Protected", StringComparison.Ordinal));
  }

  [Fact]
  public async Task Handle_Connection_ShouldReturnItWithItsHooks()
  {
    var connection = Connection("azure-devops-1", Now.AddDays(-30));
    connection.RecordCheck(Now, "The forge refused the credential (TF400813).", TimeSpan.FromDays(30));
    _listed.Add(connection);
    var hook = ForgeHook.Create("azure-devops-1", ForgeHookScopeKind.Project, "web-portal", Now);
    hook.MarkForbidden("The forge refused to create the subscription (403).", Now);
    A.CallTo(() => _hooks.ListAsync("azure-devops-1", A<CancellationToken>._)).Returns([hook]);

    var summary = await _handler.Handle(Query(), Ct);

    summary.Id.ShouldBe("azure-devops-1");
    summary.Forge.ShouldBe(Forge.AzureDevOps);
    summary.Kind.ShouldBe(ForgeConnectionKind.AzureDevOpsEntraApplication);
    summary.ExternalAccountId.ShouldBe("8c5b2d1e-0000-4000-8000-000000000001");
    summary.BaseAddress.ShouldBe(new Uri("https://dev.azure.com/fabrikam/"));
    summary.TenantId.ShouldBe(Guid.Parse("11111111-2222-3333-4444-555555555555"));
    summary.ServiceAccountExternalId.ShouldBe("service-account-1");
    summary.ExpiresAt.ShouldBeNull();
    summary.Status.ShouldBe(ForgeConnectionStatus.Failing);
    summary.ConnectedAt.ShouldBe(Now.AddDays(-30));
    summary.SuspendedAt.ShouldBeNull();
    summary.LastCheckedAt.ShouldBe(Now);
    summary.LastError.ShouldBe("The forge refused the credential (TF400813).");
    summary.HasPreviousWebhookSecret.ShouldBeFalse();
    summary.Hooks.ShouldHaveSingleItem().ShouldBeSameAs(hook);
  }

  // A connection that is not suspended serves the organization; among them, the most recent one.
  [Fact]
  public async Task Handle_SeveralConnections_ShouldPreferTheRecentOneNotSuspended()
  {
    var suspended = Connection("azure-devops-3", Now.AddDays(-1));
    suspended.Suspend(Now);
    _listed.Add(suspended);
    _listed.Add(Connection("azure-devops-1", Now.AddDays(-30)));
    _listed.Add(Connection("azure-devops-2", Now.AddDays(-10)));

    var summary = await _handler.Handle(Query(), Ct);

    summary.Id.ShouldBe("azure-devops-2");
  }

  [Fact]
  public async Task Handle_OnlySuspended_ShouldReturnIt()
  {
    var suspended = Connection("azure-devops-1", Now.AddDays(-30));
    suspended.Suspend(Now);
    _listed.Add(suspended);

    var summary = await _handler.Handle(Query(), Ct);

    summary.Status.ShouldBe(ForgeConnectionStatus.Suspended);
    summary.SuspendedAt.ShouldBe(Now);
  }

  // A GitHub organization has installations, never a connection: the page answers as for an organization without one.
  [Fact]
  public async Task Handle_NoConnection_ShouldBeNotFound()
  {
    var exception = await Should.ThrowAsync<NotFoundException>(async () => await _handler.Handle(new GetOrganizationConnectionQuery(Forge.GitHub, "octo-org"), Ct));

    exception.ErrorCode.ShouldBe(ConnectionErrors.NotFound);
    A.CallTo(_hooks).MustNotHaveHappened();
  }

  [Fact]
  public void Query_ShouldRequireAnOrganizationAdministrator()
  {
    var query = Query();

    query.RequiredRole.ShouldBe(OrganizationRole.Admin);
    query.ShouldBeAssignableTo<IOrganizationScoped>();
  }

  private static GetOrganizationConnectionQuery Query() => new(Forge.AzureDevOps, Login);

  private static ForgeConnection Connection(string id, DateTimeOffset connectedAt) =>
    ForgeConnection.Create(
      id,
      OrganizationId,
      Forge.AzureDevOps,
      ForgeConnectionKind.AzureDevOpsEntraApplication,
      "8c5b2d1e-0000-4000-8000-000000000001",
      new Uri("https://dev.azure.com/fabrikam/"),
      Guid.Parse("11111111-2222-3333-4444-555555555555"),
      "service-account-1",
      Credential,
      PreviousWebhookSecret,
      null,
      connectedAt
    );

  #endregion
}
