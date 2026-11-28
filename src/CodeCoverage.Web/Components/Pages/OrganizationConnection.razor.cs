// ------------------------------------------------------------------------------------------------
// <copyright file="OrganizationConnection.razor.cs" company="Gaëtan Thouvenin">
//   Copyright (c) Gaëtan Thouvenin. All rights reserved.
// </copyright>
// ------------------------------------------------------------------------------------------------

using System.Globalization;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;

using CodeCoverage.Application.Configuration;
using CodeCoverage.Web.Components.Ui.Models;
using CodeCoverage.Web.Components.Ui.Services;
using CodeCoverage.Web.Mapping;
using CodeCoverage.Web.Messaging;
using CodeCoverage.Web.Resources;
using CodeCoverage.Web.ViewModels.Organizations;

namespace CodeCoverage.Web.Components.Pages;

/// <summary>
///   The forge connection of an organization: its health, its expiry, its secrets, the state of its hooks and the manual
///   synchronization. Reserved to the administrators of the organization; a participant sees the denied state, and a
///   non-member, an organization of GitHub or one with no connection, the inaccessible one. No secret is ever shown.
/// </summary>
public partial class OrganizationConnection
{
  #region Fields

  // Never a secret, not even its length: the same mask for every secret.
  private const string SecretMask = "••••••••";

  private readonly LatestRequest _latest = new();

  private bool _busy;

  private bool _rotating;

  #endregion

  #region Parameters

  /// <summary>Gets or sets the forge segment of the organization.</summary>
  [Parameter]
  public string Forge { get; set; } = null!;

  /// <summary>Gets or sets the login of the organization.</summary>
  [Parameter]
  public string Login { get; set; } = null!;

  #endregion

  #region Injected services

  [Inject]
  private UiRequestRunner Runner { get; set; } = null!;

  [Inject]
  private IToastService Toasts { get; set; } = null!;

  [Inject]
  private TimeProvider Time { get; set; } = null!;

  [Inject]
  private IOptionsMonitor<UrlOptions> Urls { get; set; } = null!;

  [Inject]
  private IStringLocalizer<Common> L { get; set; } = null!;

  #endregion

  #region Properties

  private PageState State { get; set; } = PageState.Loading;

  private OrganizationConnectionViewModel? Connection { get; set; }

  private IReadOnlyList<CcBreadcrumbItem> Crumbs { get; set; } = [];


  #endregion

  #region Lifecycle

  /// <inheritdoc />
  protected override Task OnParametersSetAsync()
  {
    Crumbs = [new CcBreadcrumbItem(Login), new CcBreadcrumbItem(L["Nav_Organization"]), new CcBreadcrumbItem(L["Tab_OrgConnection"])];

    // The connection of the previous organization goes at once: it is not the one of the new one.
    State = PageState.Loading;
    Connection = null;

    return LoadAsync();
  }

  #endregion

  #region Methods

  private string AgeOf(DateTimeOffset at) => DisplayFormatter.Age(at, Time.GetUtcNow(), L);

  private static string DateOf(DateTimeOffset? at) => at?.ToLocalTime().ToString("d", CultureInfo.CurrentCulture) ?? DisplayFormatter.Dash;

  // Whole days, rounded up, never negative: an expiry already past shows none left.
  private string DaysLeftOf(DateTimeOffset? at) =>
    at is { } expiresAt
      ? L["OrganizationConnection_DaysLeft", Math.Max(0, (int)Math.Ceiling((expiresAt - Time.GetUtcNow()).TotalDays))]
      : DisplayFormatter.Dash;

  // The route of the connection under the public address of the Api (ADR-017); unknown while that address is not set.
  private string? ReceiveAddressOf(OrganizationConnectionViewModel connection) =>
    Uri.TryCreate(Urls.CurrentValue.ApiPublicUrl, UriKind.Absolute, out var api)
      ? $"{api.AbsoluteUri.TrimEnd('/')}/api/v1/{connection.Forge}/webhooks/{connection.Id}"
      : null;

  private async Task LoadAsync()
  {
    var (forge, login) = (Forge, Login);
    var ticket = _latest.Begin();
    var result = await Runner.RunAsync((sender, ct) => sender.GetOrganizationConnectionViewModelAsync(forge, login, ct)).ConfigureAwait(true);

    // Another organization was opened since: its own load shows it.
    if (!_latest.IsLatest(ticket))
    {
      return;
    }

    (State, Connection) = result switch
    {
      { Succeeded: true, Value: { } connection } => (PageState.Ready, connection),
      { Succeeded: true } or { NotFound: true } => (PageState.Missing, null),
      { Forbidden: true } => (PageState.Denied, null),
      var _ => (PageState.Failed, Connection),
    };
  }

  // The sync only queues the job the webhooks and the daily run use: the forge is never called in the request.
  private async Task SyncAsync()
  {
    var (forge, login) = (Forge, Login);
    _busy = true;

    try
    {
      var result = await Runner.RunAsync((sender, ct) => sender.SyncOrganizationConnectionAsync(forge, login, ct)).ConfigureAwait(true);

      if (result.Succeeded)
      {
        Toasts.Show(CcTone.Success, L["OrganizationRepositories_SyncQueued"], login);
      }
    }
    finally
    {
      _busy = false;
    }
  }

  // The hooks learn the new secret at their next daily check; the previous one stays accepted until then.
  private async Task RotateAsync()
  {
    var (forge, login, id) = (Forge, Login, Connection!.Id);
    _busy = true;

    try
    {
      var result = await Runner.RunAsync((sender, ct) => sender.RotateConnectionSecretAsync(forge, login, id, ct)).ConfigureAwait(true);

      if (result.Succeeded)
      {
        Toasts.Show(CcTone.Success, L["OrganizationConnection_Rotated"], login);
      }
    }
    finally
    {
      (_busy, _rotating) = (false, false);
    }

    await LoadAsync().ConfigureAwait(true);
  }

  #endregion
}
