// ------------------------------------------------------------------------------------------------
// <copyright file="OrganizationConnectionViewModel.cs" company="Gaëtan Thouvenin">
//   Copyright (c) Gaëtan Thouvenin. All rights reserved.
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace CodeCoverage.Web.ViewModels.Organizations;

/// <summary>The forge connection of an organization and its hooks, as its page shows them: never a secret.</summary>
/// <param name="Id">The identifier the instance gives the connection.</param>
/// <param name="Forge">The forge segment of the addresses of the connection, e.g. <c>azure-devops</c>.</param>
/// <param name="ForgeName">The name of its forge in the resources (<c>Forge_{name}</c>).</param>
/// <param name="KindName">The name of the kind of its credential in the resources (<c>ForgeConnectionKind_{name}</c>).</param>
/// <param name="ExternalAccountId">The identifier the forge gives the account of the organization.</param>
/// <param name="BaseAddress">The address of the API of the forge for this account.</param>
/// <param name="TenantId">The directory tenant that issues the credential, or <see langword="null" />.</param>
/// <param name="ServiceAccountExternalId">The identifier of the account the credential acts as, or <see langword="null" />.</param>
/// <param name="ExpiresAt">When the credential expires, or <see langword="null" /> when the forge gives no expiry.</param>
/// <param name="Status">The health of the connection.</param>
/// <param name="ConnectedAt">When the connection was made.</param>
/// <param name="SuspendedAt">When the connection was suspended, or <see langword="null" />.</param>
/// <param name="LastCheckedAt">When the connection was last checked, or <see langword="null" /> before a first check.</param>
/// <param name="LastError">Why the last check failed, as recorded, or <see langword="null" />.</param>
/// <param name="HasPreviousWebhookSecret">Whether a previous secret of the webhooks is still accepted.</param>
/// <param name="Hooks">The hooks of the connection, as last checked.</param>
public sealed record OrganizationConnectionViewModel(
  string Id,
  string Forge,
  string ForgeName,
  string KindName,
  string ExternalAccountId,
  string BaseAddress,
  string? TenantId,
  string? ServiceAccountExternalId,
  DateTimeOffset? ExpiresAt,
  OrganizationConnectionStatus Status,
  DateTimeOffset ConnectedAt,
  DateTimeOffset? SuspendedAt,
  DateTimeOffset? LastCheckedAt,
  string? LastError,
  bool HasPreviousWebhookSecret,
  IReadOnlyList<OrganizationHookViewModel> Hooks)
{
  #region Properties

  /// <summary>Gets how many hooks deliver their events.</summary>
  public int ActiveHooks => Hooks.Count(static h => h.State is OrganizationHookState.Active);

  #endregion
}