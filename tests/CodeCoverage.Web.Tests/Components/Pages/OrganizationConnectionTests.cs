// ------------------------------------------------------------------------------------------------
// <copyright file="OrganizationConnectionTests.cs" company="Gaëtan Thouvenin">
//   Copyright (c) Gaëtan Thouvenin. All rights reserved.
// </copyright>
// ------------------------------------------------------------------------------------------------

using Bunit;

using Mediator;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;

using CodeCoverage.Application.Configuration;
using CodeCoverage.Application.Exceptions;
using CodeCoverage.Application.Features.Connections;
using CodeCoverage.Application.Features.Connections.Commands.RotateConnectionSecret;
using CodeCoverage.Application.Features.Connections.Commands.SyncOrganizationConnection;
using CodeCoverage.Application.Features.Connections.Queries.GetOrganizationConnection;
using CodeCoverage.Application.Security;
using CodeCoverage.Domain.Connections;
using CodeCoverage.Domain.Organizations;
using CodeCoverage.Web.Components.Organizations;
using CodeCoverage.Web.Components.Pages;
using CodeCoverage.Web.Components.Ui.Models;
using CodeCoverage.Web.Components.Ui.Services;
using CodeCoverage.Web.Resources;
using CodeCoverage.Web.Tests.Support;

namespace CodeCoverage.Web.Tests.Components.Pages;

// /orgs/{forge}/{org}/connection (M7.38) against a fake sender.
public sealed class OrganizationConnectionTests : UiTestContext
{
  #region Fields

  private const string ConnectionId = "azure-devops-1";

  private const string AccountId = "8c5b2d1e-0000-4000-8000-000000000001";

  private const string ForbiddenError = "The forge refused to create the subscription (403).";

  private static readonly DateTimeOffset Now = new(2026, 11, 27, 8, 0, 0, TimeSpan.Zero);

  private readonly ISender _sender = A.Fake<ISender>();

  private readonly UrlOptions _urls = new() { ApiPublicUrl = "https://coverage-api.example.com/" };

  private ForgeConnectionSummary _summary;

  #endregion

  #region Ctors

  public OrganizationConnectionTests()
  {
    Services.AddFakeSenderRunner(_sender);
    Services.AddSingleton<TimeProvider>(new FixedTimeProvider(Now));
    Services.AddSingleton<IOptionsMonitor<UrlOptions>>(new TestOptionsMonitor<UrlOptions>(_urls));

    _summary = Summary(ForgeConnectionStatus.Active, [Hook("payments", h => h.MarkActive("9a41c2e7", Now)), Hook("data-platform", h => h.MarkActive("c52e8a10", Now))]);
    A.CallTo(() => _sender.Send(A<GetOrganizationConnectionQuery>._, A<CancellationToken>._))
     .ReturnsLazily(() => new ValueTask<ForgeConnectionSummary>(_summary));
  }

  #endregion

  #region Methods

  [Fact]
  public void Render_Active_ShouldShowTheConnectionWithoutSecret()
  {
    var cut = Render<OrganizationConnection>(Address());

    A.CallTo(() => _sender.Send(A<GetOrganizationConnectionQuery>.That.Matches(q => q.Forge == Forge.AzureDevOps && q.Login == "fabrikam"), A<CancellationToken>._))
     .MustHaveHappenedOnceExactly();
    cut.FindAll("[data-state=expiring], [data-state=failing], [data-state=suspended]").ShouldBeEmpty();
    cut.Find("[data-panel=kpis]").TextContent.ShouldContain(L("ForgeConnectionStatus_Active"));
    cut.Find("[data-panel=kpis]").TextContent.ShouldContain(L("OrganizationConnection_EveryScopeDelivers"));
    cut.Find("[data-panel=kpis]").TextContent.ShouldContain(L("OrganizationConnection_NoExpiry"));
    var details = cut.Find("[data-panel=details]").TextContent;
    details.ShouldContain(AccountId);
    details.ShouldContain("11111111-2222-3333-4444-555555555555");
    details.ShouldContain("service-principal-1");
    details.ShouldContain(ConnectionId);
    details.ShouldContain(L("ForgeConnectionKind_AzureDevOpsEntraApplication"));
    cut.Find("[data-field=receive-address]").TextContent.ShouldContain($"https://coverage-api.example.com/api/v1/azure-devops/webhooks/{ConnectionId}");
    cut.Find("[data-status=Active] [data-current]").TextContent.ShouldBe(L("OrganizationConnection_Current"));
    cut.FindAll("[data-current]").ShouldHaveSingleItem();
    cut.Find("[data-secret=credential]").TextContent.ShouldContain(L("OrganizationConnection_ManagedByInstance"));
    cut.Find("[data-secret=webhook]").TextContent.ShouldContain(L("OrganizationConnection_NoRotation"));
    cut.FindAll("[data-previous]").ShouldBeEmpty();
    cut.Markup.ShouldNotContain("protected", Case.Insensitive);
    cut.Find("a[href='orgs/azure-devops/fabrikam/connection']").TextContent.ShouldContain(L("Tab_OrgConnection"));
  }

  // M7.38 acceptance: a forbidden hook is visible without reading the logs, with the message the forge gave.
  [Fact]
  public void Render_ForbiddenHook_ShouldShowIt()
  {
    _summary = Summary(
      ForgeConnectionStatus.Active,
      [
        Hook("payments", h => h.MarkActive("9a41c2e7", Now)),
        Hook("web-portal", h => h.MarkForbidden(ForbiddenError, Now)),
        Hook("data-platform", static _ => { }),
        Hook("legacy-tools", h => h.MarkDisabled("d70b4e19", null, Now)),
      ]
    );

    var cut = Render<OrganizationConnection>(Address());

    var forbidden = cut.Find("tr[data-hook=web-portal]");
    forbidden.GetAttribute("data-hook-state").ShouldBe("Forbidden");
    forbidden.TextContent.ShouldContain(L("ForgeHookState_Forbidden"));
    forbidden.TextContent.ShouldContain(L("ForgeHookStateHelp_Forbidden"));
    forbidden.QuerySelector("[data-field=hook-error]")!.TextContent.ShouldContain(ForbiddenError);
    cut.Find("tr[data-hook=payments]").TextContent.ShouldContain("9a41c2e7");
    cut.Find("tr[data-hook=data-platform]").TextContent.ShouldContain(L("ForgeHookState_Missing"));
    cut.Find("tr[data-hook=legacy-tools]").TextContent.ShouldContain(L("ForgeHookState_Disabled"));
    cut.Find("tr[data-hook=legacy-tools]").QuerySelector("[data-field=hook-error]").ShouldBeNull();
    cut.Find("[data-panel=kpis]").TextContent.ShouldContain("1 / 4");
    cut.Find("[data-panel=kpis]").TextContent.ShouldContain(L("OrganizationConnection_HooksToLookAt"));
  }

  [Fact]
  public void Render_Expiring_ShouldWarn()
  {
    _summary = Summary(ForgeConnectionStatus.Expiring, [], expiresAt: Now.AddDays(16.5));

    var cut = Render<OrganizationConnection>(Address());

    var banner = cut.Find("[data-state=expiring]").TextContent;
    banner.ShouldContain(L("OrganizationConnection_ExpiringTitle"));
    banner.ShouldContain(L("OrganizationConnection_DaysLeft", 17));
    cut.Find("[data-panel=kpis]").TextContent.ShouldContain(L("OrganizationConnection_DaysLeft", 17));
    cut.Find("[data-status=Expiring] [data-current]").ShouldNotBeNull();
  }

  // An expiry already past shows no day left, and an expiring connection without a known expiry shows a dash.
  [Fact]
  public void Render_ExpiringOddExpiries_ShouldStayReadable()
  {
    _summary = Summary(ForgeConnectionStatus.Expiring, [], expiresAt: Now.AddDays(-3));
    var cut = Render<OrganizationConnection>(Address());
    cut.Find("[data-state=expiring]").TextContent.ShouldContain(L("OrganizationConnection_DaysLeft", 0));

    _summary = Summary(ForgeConnectionStatus.Expiring, []);
    cut.Render(static p => p.Add(static c => c.Login, "contoso"));

    cut.WaitForAssertion(() => cut.Find("[data-state=expiring]").TextContent.ShouldContain(L("OrganizationConnection_ExpiringText", "—", "—")));
  }

  // M7.38 acceptance: a failing connection is visible, its error raw as the check recorded it.
  [Fact]
  public void Render_Failing_ShouldShowTheRecordedError()
  {
    _summary = Summary(ForgeConnectionStatus.Failing, [], lastError: "The forge refused the credential (TF400813).");

    var cut = Render<OrganizationConnection>(Address());

    var banner = cut.Find("[data-state=failing]");
    banner.TextContent.ShouldContain(L("OrganizationConnection_FailingTitle"));
    banner.QuerySelector("[data-field=last-error]")!.TextContent.ShouldContain("The forge refused the credential (TF400813).");
    cut.Find("[data-status=Failing] [data-current]").ShouldNotBeNull();
  }

  [Fact]
  public void Render_FailingWithoutMessage_ShouldShowOnlyTheBanner()
  {
    _summary = Summary(ForgeConnectionStatus.Failing, []);

    var cut = Render<OrganizationConnection>(Address());

    cut.Find("[data-state=failing]").QuerySelector("[data-field=last-error]").ShouldBeNull();
  }

  // A suspended connection is still shown, with its last known states, but nothing is synchronized through it.
  [Fact]
  public void Render_Suspended_ShouldDisableTheSync()
  {
    _summary = Summary(ForgeConnectionStatus.Suspended, [], previousSecret: true);

    var cut = Render<OrganizationConnection>(Address());

    cut.Find("[data-state=suspended]").TextContent.ShouldContain(L("OrganizationConnection_SuspendedTitle"));
    cut.Find("[data-action=sync]").HasAttribute("disabled").ShouldBeTrue();
    cut.Find("[data-previous]").TextContent.ShouldBe(L("OrganizationConnection_PreviousAccepted"));
    cut.Find("[data-status=Suspended] [data-current]").ShouldNotBeNull();
  }

  // Before a first hook check, without the public address of the Api and with nothing known of the credential.
  [Fact]
  public void Render_Sparse_ShouldShowTheEmptyStates()
  {
    _urls.ApiPublicUrl = null;
    _summary = Summary(ForgeConnectionStatus.Active, [], sparse: true);

    var cut = Render<OrganizationConnection>(Address());

    cut.Find("[data-state=nohook]").TextContent.ShouldContain(L("OrganizationConnection_NoHookTitle"));
    cut.FindAll("[data-field=receive-address]").ShouldBeEmpty();
    var details = cut.Find("[data-panel=details]").TextContent;
    details.ShouldNotContain(L("OrganizationConnection_Tenant"));
    details.ShouldNotContain(L("OrganizationConnection_ServiceAccount"));
    cut.Find("[data-panel=kpis]").TextContent.ShouldContain("0 / 0");
  }

  // The tab and the page exist only for the forges with connections: a GitHub organization is not asked.
  [Fact]
  public void Render_GitHubOrganization_ShouldShowTheInaccessibleState()
  {
    var cut = Render<OrganizationConnection>(Address(forge: "github"));

    cut.Find("[data-state=missing]").TextContent.ShouldContain(L("Inaccessible_Title"));
    A.CallTo(_sender).MustNotHaveHappened();
  }

  [Fact]
  public void Tabs_GitHubOrganization_ShouldHaveNoConnectionTab()
  {
    var cut = Render<OrganizationTabs>(p => p.Add(static c => c.Forge, "github").Add(static c => c.Login, "octo-org"));

    cut.FindAll("a").Count.ShouldBe(3);
    cut.Markup.ShouldNotContain("/connection");
  }

  [Fact]
  public void Render_NoConnection_ShouldShowTheInaccessibleState()
  {
    A.CallTo(() => _sender.Send(A<GetOrganizationConnectionQuery>._, A<CancellationToken>._))
     .ThrowsAsync(new NotFoundException(ConnectionErrors.NotFound, "Missing."));

    var cut = Render<OrganizationConnection>(Address());

    cut.Find("[data-state=missing]").TextContent.ShouldContain(L("Inaccessible_Title"));
  }

  [Fact]
  public void Render_Participant_ShouldBeDenied()
  {
    A.CallTo(() => _sender.Send(A<GetOrganizationConnectionQuery>._, A<CancellationToken>._))
     .ThrowsAsync(new ForbiddenException(SecurityErrors.Forbidden, "Forbidden."));

    var cut = Render<OrganizationConnection>(Address());

    cut.Find("[data-state=denied]").TextContent.ShouldContain(L("OrganizationConnection_Denied"));
    cut.FindAll("[data-action=sync]").ShouldBeEmpty();
  }

  [Fact]
  public void Render_Failure_ShouldOfferARetry()
  {
    A.CallTo(() => _sender.Send(A<GetOrganizationConnectionQuery>._, A<CancellationToken>._))
     .ThrowsAsync(new UnprocessableEntityException(ConnectionErrors.NotConnected, "Refused."))
     .Once()
     .Then
     .ReturnsLazily(() => new ValueTask<ForgeConnectionSummary>(_summary));
    var cut = Render<OrganizationConnection>(Address());

    cut.Find("[data-state=failed] button").Click();

    cut.WaitForAssertion(() => cut.Find("[data-panel=details]"));
  }

  [Fact]
  public void Click_Sync_ShouldEnqueueAndWaitForTheAnswer()
  {
    var answer = new TaskCompletionSource<Unit>();
    A.CallTo(() => _sender.Send(A<SyncOrganizationConnectionCommand>._, A<CancellationToken>._)).Returns(new ValueTask<Unit>(answer.Task));
    var cut = Render<OrganizationConnection>(Address());

    cut.Find("[data-action=sync]").Click();

    cut.Find("[data-action=sync]").HasAttribute("disabled").ShouldBeTrue();
    cut.InvokeAsync(() => answer.SetResult(Unit.Value));
    cut.WaitForAssertion(() => cut.Find("[data-action=sync]").HasAttribute("disabled").ShouldBeFalse());
    A.CallTo(() => _sender.Send(A<SyncOrganizationConnectionCommand>.That.Matches(c => c.Forge == Forge.AzureDevOps && c.Login == "fabrikam"), A<CancellationToken>._))
     .MustHaveHappenedOnceExactly();
    Toasts().ShouldContain(t => t.Title == L("OrganizationRepositories_SyncQueued"));
  }

  [Fact]
  public void Click_Sync_Refused_ShouldShowTheRefusal()
  {
    A.CallTo(() => _sender.Send(A<SyncOrganizationConnectionCommand>._, A<CancellationToken>._))
     .ThrowsAsync(new UnprocessableEntityException(ConnectionErrors.NotConnected, "Not connected."));
    var cut = Render<OrganizationConnection>(Address());

    cut.Find("[data-action=sync]").Click();

    var toast = Toasts().ShouldHaveSingleItem();
    toast.Tone.ShouldBe(CcTone.Danger);
    toast.Message.ShouldBe(L("Connection.NotConnected"));
  }

  // The instance draws the new secret of the webhooks: nothing is typed, and the page reads the connection again.
  [Fact]
  public void Rotate_Confirmed_ShouldRotateTheWebhookSecret()
  {
    var cut = Render<OrganizationConnection>(Address());

    cut.Find("[data-action=rotate]").Click();
    cut.Find("[data-action=confirm-rotate]").Click();

    A.CallTo(
       () => _sender.Send(
         A<RotateConnectionSecretCommand>.That.Matches(c => c.Forge == Forge.AzureDevOps
                                                           && c.Login == "fabrikam"
                                                           && c.ConnectionId == ConnectionId
                                                           && c.Kind == ConnectionSecretKind.WebhookSecret
                                                           && c.Credential == null),
         A<CancellationToken>._
       )
     )
     .MustHaveHappenedOnceExactly();
    Toasts().ShouldContain(t => t.Title == L("OrganizationConnection_Rotated"));
    A.CallTo(() => _sender.Send(A<GetOrganizationConnectionQuery>._, A<CancellationToken>._)).MustHaveHappenedTwiceExactly();
    cut.FindAll("[data-action=confirm-rotate]").ShouldBeEmpty();
  }

  [Fact]
  public void Rotate_Refused_ShouldShowTheRefusal()
  {
    A.CallTo(() => _sender.Send(A<RotateConnectionSecretCommand>._, A<CancellationToken>._))
     .ThrowsAsync(new NotFoundException(ConnectionErrors.NotFound, "Missing."));
    var cut = Render<OrganizationConnection>(Address());

    cut.Find("[data-action=rotate]").Click();
    cut.Find("[data-action=confirm-rotate]").Click();

    Toasts().ShouldNotContain(t => t.Title == L("OrganizationConnection_Rotated"));
    cut.FindAll("[data-action=confirm-rotate]").ShouldBeEmpty();
  }

  [Fact]
  public void Rotate_Cancelled_ShouldRotateNothing()
  {
    var cut = Render<OrganizationConnection>(Address());

    cut.Find("[data-action=rotate]").Click();
    cut.FindAll("button").First(b => b.TextContent.Trim() == L("Action_Cancel")).Click();
    cut.FindAll("[data-action=confirm-rotate]").ShouldBeEmpty();
    cut.Find("[data-action=rotate]").Click();
    cut.Find(".cc-dialog__scrim").Click();

    cut.FindAll("[data-action=confirm-rotate]").ShouldBeEmpty();
    A.CallTo(() => _sender.Send(A<RotateConnectionSecretCommand>._, A<CancellationToken>._)).MustNotHaveHappened();
  }

  // A late answer for the first organization never shows its connection on the second.
  [Fact]
  public void Navigate_FirstLoadAnsweringLast_ShouldShowTheSecond()
  {
    var first = new TaskCompletionSource<ForgeConnectionSummary>();
    A.CallTo(() => _sender.Send(A<GetOrganizationConnectionQuery>.That.Matches(q => q.Login == "fabrikam"), A<CancellationToken>._))
     .ReturnsLazily(() => new ValueTask<ForgeConnectionSummary>(first.Task));
    var cut = Render<OrganizationConnection>(Address());

    cut.Render(static p => p.Add(static c => c.Login, "contoso"));
    cut.WaitForAssertion(() => cut.Find("[data-panel=details]").TextContent.ShouldContain("contoso"));
    var renders = cut.RenderCount;
    cut.InvokeAsync(() => first.SetResult(Summary(ForgeConnectionStatus.Failing, [])));

    cut.WaitForState(() => cut.RenderCount > renders);
    cut.FindAll("[data-state=failing]").ShouldBeEmpty();
    cut.Find("[data-panel=details]").TextContent.ShouldContain("contoso");
  }

  private static ForgeHook Hook(string scope, Action<ForgeHook> state)
  {
    var hook = ForgeHook.Create(ConnectionId, ForgeHookScopeKind.Project, scope, Now.AddHours(-6));
    state(hook);

    return hook;
  }

  private static ForgeConnectionSummary Summary(
    ForgeConnectionStatus status,
    IReadOnlyList<ForgeHook> hooks,
    DateTimeOffset? expiresAt = null,
    string? lastError = null,
    bool previousSecret = false,
    bool sparse = false) =>
    new(
      ConnectionId,
      Forge.AzureDevOps,
      ForgeConnectionKind.AzureDevOpsEntraApplication,
      AccountId,
      new Uri("https://dev.azure.com/fabrikam/"),
      sparse ? null : Guid.Parse("11111111-2222-3333-4444-555555555555"),
      sparse ? null : "service-principal-1",
      expiresAt,
      status,
      Now.AddDays(-11),
      status is ForgeConnectionStatus.Suspended ? Now.AddDays(-2) : null,
      sparse ? null : Now.AddHours(-6),
      lastError,
      previousSecret,
      hooks
    );

  private IReadOnlyList<CcToastMessage> Toasts() => Services.GetRequiredService<IToastService>().Toasts;

  private static Action<ComponentParameterCollectionBuilder<OrganizationConnection>> Address(string forge = "azure-devops", string login = "fabrikam") =>
    p => p.Add(static c => c.Forge, forge).Add(static c => c.Login, login);

  private string L(string key) => Services.GetRequiredService<IStringLocalizer<Common>>()[key];

  private string L(string key, params object[] arguments) => Services.GetRequiredService<IStringLocalizer<Common>>()[key, arguments];

  #endregion
}
