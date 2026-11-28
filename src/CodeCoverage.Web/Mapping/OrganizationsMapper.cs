// ------------------------------------------------------------------------------------------------
// <copyright file="OrganizationsMapper.cs" company="Gaëtan Thouvenin">
//   Copyright (c) Gaëtan Thouvenin. All rights reserved.
// </copyright>
// ------------------------------------------------------------------------------------------------

using Mediator;

using CodeCoverage.Application.Features.Connections.Commands.RotateConnectionSecret;
using CodeCoverage.Application.Features.Connections.Queries.GetOrganizationConnection;
using CodeCoverage.Application.Features.Organizations.Commands.AdmitOrganization;
using CodeCoverage.Application.Features.Organizations.Commands.CheckInstallations;
using CodeCoverage.Application.Features.Organizations.Commands.SuspendOrganization;
using CodeCoverage.Application.Features.Organizations.Queries.ListOrganizations;
using CodeCoverage.Application.Features.Organizations.Queries.ResolveGitHubAccount;
using CodeCoverage.Domain.Connections;
using CodeCoverage.Domain.Organizations;
using CodeCoverage.Web.ViewModels.Organizations;

namespace CodeCoverage.Web.Mapping;

/// <summary>Converts the organizations of the instance between the Domain and the pages.</summary>
internal static class OrganizationsMapper
{
  #region Methods

  /// <summary>Lists the organizations of the instance for the page of its administrators.</summary>
  /// <param name="sender">The request sender.</param>
  /// <param name="cancellationToken">A token to cancel the request.</param>
  /// <returns>The organizations, by login.</returns>
  /// <exception cref="ArgumentNullException"><paramref name="sender" /> is <see langword="null" />.</exception>
  public static async Task<IReadOnlyList<OrganizationRowViewModel>> GetOrganizationRowsViewModelAsync(this ISender sender, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(sender);

    var organizations = await sender.Send(new ListOrganizationsQuery(), cancellationToken).ConfigureAwait(false);

    return [.. organizations.Select(ToViewModel)];
  }

  /// <summary>Admits an account: a pending one, or one admitted directly.</summary>
  /// <param name="sender">The request sender.</param>
  /// <param name="forge">The forge segment of the address of the account.</param>
  /// <param name="login">The login of the account.</param>
  /// <param name="externalAccountId">The identifier of the account on its forge.</param>
  /// <param name="cancellationToken">A token to cancel the request.</param>
  /// <returns><see langword="true" /> once it is admitted.</returns>
  /// <exception cref="ArgumentNullException"><paramref name="sender" /> is <see langword="null" />.</exception>
  public static async Task<bool> AdmitOrganizationAsync(
    this ISender sender,
    string forge,
    string login,
    string externalAccountId,
    CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(sender);

    await sender.Send(new AdmitOrganizationCommand(ForgeOf(forge), login, externalAccountId), cancellationToken).ConfigureAwait(false);

    return true;
  }

  /// <summary>Finds a GitHub account by its login, before its admission.</summary>
  /// <param name="sender">The request sender.</param>
  /// <param name="login">The login the administrator typed.</param>
  /// <param name="cancellationToken">A token to cancel the request.</param>
  /// <returns>The account, with the identifier GitHub gives it.</returns>
  /// <exception cref="ArgumentNullException"><paramref name="sender" /> is <see langword="null" />.</exception>
  public static async Task<GitHubAccountViewModel> GetGitHubAccountViewModelAsync(this ISender sender, string login, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(sender);

    var account = await sender.Send(new ResolveGitHubAccountQuery(login), cancellationToken).ConfigureAwait(false);

    return new GitHubAccountViewModel(account.Login, account.ExternalId, account.AccountType is OrganizationAccountType.User);
  }

  /// <summary>Queues the listing of the installations of the GitHub App now.</summary>
  /// <param name="sender">The request sender.</param>
  /// <param name="cancellationToken">A token to cancel the request.</param>
  /// <returns><see langword="true" /> once the listing is queued.</returns>
  /// <exception cref="ArgumentNullException"><paramref name="sender" /> is <see langword="null" />.</exception>
  public static async Task<bool> CheckInstallationsAsync(this ISender sender, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(sender);

    await sender.Send(new CheckInstallationsCommand(), cancellationToken).ConfigureAwait(false);

    return true;
  }

  /// <summary>Suspends an organization.</summary>
  /// <param name="sender">The request sender.</param>
  /// <param name="forge">The forge segment of its address.</param>
  /// <param name="login">Its login.</param>
  /// <param name="cancellationToken">A token to cancel the request.</param>
  /// <returns><see langword="true" /> once it is suspended.</returns>
  /// <exception cref="ArgumentNullException"><paramref name="sender" /> is <see langword="null" />.</exception>
  public static async Task<bool> SuspendOrganizationAsync(this ISender sender, string forge, string login, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(sender);

    await sender.Send(new SuspendOrganizationCommand(ForgeOf(forge), login), cancellationToken).ConfigureAwait(false);

    return true;
  }

  /// <summary>Tells whether the organizations of a forge are served by a forge connection, and so have a connection page.</summary>
  /// <param name="forge">The forge segment of the address of the organization.</param>
  /// <returns>
  ///   <see langword="true" /> for a forge other than GitHub, written as the console writes it; <see langword="false" />
  ///   for GitHub, whose organizations are served by the installations of the GitHub App, and for an unknown segment.
  /// </returns>
  public static bool HasConnectionPage(string? forge) => RepositoryMapper.TryParseForge(forge, out var parsed) && parsed is not Forge.GitHub;

  /// <summary>Reads the forge connection of an organization and its hooks, for the administrators of the organization.</summary>
  /// <param name="sender">The request sender.</param>
  /// <param name="forge">The forge segment of the organization.</param>
  /// <param name="login">The login of the organization.</param>
  /// <param name="cancellationToken">A token to cancel the request.</param>
  /// <returns>
  ///   The connection, never a secret; <see langword="null" /> for a forge without connection page, GitHub included,
  ///   which is never asked.
  /// </returns>
  /// <exception cref="ArgumentNullException"><paramref name="sender" /> is <see langword="null" />.</exception>
  public static async Task<OrganizationConnectionViewModel?> GetOrganizationConnectionViewModelAsync(
    this ISender sender,
    string forge,
    string login,
    CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(sender);

    if (!HasConnectionPage(forge))
    {
      return null;
    }

    var summary = await sender.Send(new GetOrganizationConnectionQuery(ForgeOf(forge), login), cancellationToken).ConfigureAwait(false);

    return ToViewModel(summary);
  }

  /// <summary>Replaces the secret of the webhooks of a connection of an organization; the instance draws the new one.</summary>
  /// <param name="sender">The request sender.</param>
  /// <param name="forge">The forge segment of the organization.</param>
  /// <param name="login">The login of the organization.</param>
  /// <param name="connectionId">The identifier of the connection.</param>
  /// <param name="cancellationToken">A token to cancel the request.</param>
  /// <returns><see langword="true" /> once the secret is replaced; <see langword="false" /> for a forge without connection page.</returns>
  /// <remarks>
  ///   The credential of an Azure DevOps connection is the application of the instance, renewed in its settings: the page
  ///   offers no replacement of it. The hooks learn the new secret at their next daily check.
  /// </remarks>
  /// <exception cref="ArgumentNullException"><paramref name="sender" /> is <see langword="null" />.</exception>
  public static async Task<bool> RotateConnectionSecretAsync(
    this ISender sender,
    string forge,
    string login,
    string connectionId,
    CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(sender);

    if (!HasConnectionPage(forge))
    {
      return false;
    }

    var command = new RotateConnectionSecretCommand(ForgeOf(forge), login, connectionId, ConnectionSecretKind.WebhookSecret, null);

    await sender.Send(command, cancellationToken).ConfigureAwait(false);

    return true;
  }

  // The forges the page offers are the ones it listed: GitHub until M8 and M9.
  private static Forge ForgeOf(string forge) => ForgeSegments.TryParse(forge, out var parsed) ? parsed : Forge.GitHub;

  private static OrganizationRowViewModel ToViewModel(OrganizationOverview overview)
  {
    var organization = overview.Organization;

    return new OrganizationRowViewModel(
      ForgeSegments.ToSegment(organization.Forge),
      organization.Forge.ToString(),
      organization.Login,
      organization.ExternalAccountId,
      organization.AccountType is OrganizationAccountType.User,
      organization.State switch
      {
        OrganizationState.Active => OrganizationLifecycle.Active,
        OrganizationState.Suspended => OrganizationLifecycle.Suspended,
        var _ => OrganizationLifecycle.Pending,
      },
      organization.SuspensionReason?.ToString(),
      organization.AdmittedBy,
      overview.QueueDepth > 0 ? overview.QueueDepth : null
    );
  }

  // The names of the states are the same on both sides: a state added to the Domain fails here, never silently.
  private static OrganizationConnectionViewModel ToViewModel(ForgeConnectionSummary summary) =>
    new(
      summary.Id,
      ForgeSegments.ToSegment(summary.Forge),
      summary.Forge.ToString(),
      summary.Kind.ToString(),
      summary.ExternalAccountId,
      summary.BaseAddress.OriginalString,
      summary.TenantId?.ToString(),
      summary.ServiceAccountExternalId,
      summary.ExpiresAt,
      Enum.Parse<OrganizationConnectionStatus>(summary.Status.ToString()),
      summary.ConnectedAt,
      summary.SuspendedAt,
      summary.LastCheckedAt,
      summary.LastError,
      summary.HasPreviousWebhookSecret,
      [.. summary.Hooks.Select(ToViewModel)]
    );

  private static OrganizationHookViewModel ToViewModel(ForgeHook hook) =>
    new(hook.ScopeKind.ToString(), hook.ScopeExternalId, Enum.Parse<OrganizationHookState>(hook.State.ToString()), hook.ExternalId, hook.LastCheckedAt, hook.LastError);

  #endregion
}