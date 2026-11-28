// ------------------------------------------------------------------------------------------------
// <copyright file="ForgeConnectionSummary.cs" company="Gaëtan Thouvenin">
//   Copyright (c) Gaëtan Thouvenin. All rights reserved.
// </copyright>
// ------------------------------------------------------------------------------------------------

using CodeCoverage.Domain.Organizations;

namespace CodeCoverage.Domain.Connections;

/// <summary>A forge connection of an organization and its hooks, as its administrators see it, without any secret.</summary>
/// <param name="Id">The identifier the instance gives the connection, which appears in the address of its webhooks.</param>
/// <param name="Forge">The forge of the connection, never <see cref="Organizations.Forge.GitHub" />.</param>
/// <param name="Kind">The kind of credential the connection holds.</param>
/// <param name="ExternalAccountId">The identifier the forge gives the account of the organization.</param>
/// <param name="BaseAddress">The address of the API of the forge for this account.</param>
/// <param name="TenantId">The directory tenant that issues the credential, or <see langword="null" />.</param>
/// <param name="ServiceAccountExternalId">The identifier of the account the credential acts as, or <see langword="null" />.</param>
/// <param name="ExpiresAt">When the credential expires, in UTC, or <see langword="null" /> when the forge gives no expiry.</param>
/// <param name="Status">The health of the connection.</param>
/// <param name="ConnectedAt">When the connection was made, in UTC.</param>
/// <param name="SuspendedAt">When the connection was suspended, in UTC, or <see langword="null" />.</param>
/// <param name="LastCheckedAt">When the connection was last checked, in UTC, or <see langword="null" /> before a first check.</param>
/// <param name="LastError">Why the last check failed, as recorded, or <see langword="null" />.</param>
/// <param name="HasPreviousWebhookSecret">
///   Whether a previous secret of the webhooks is still accepted, that is whether the secret was rotated at least once.
/// </param>
/// <param name="Hooks">The hooks the connection created at its forge, as last checked.</param>
/// <remarks>
///   The credential and the secrets of the webhooks never reach the summary, not even protected: only whether a previous
///   secret is still accepted is told.
/// </remarks>
public sealed record ForgeConnectionSummary(
  string Id,
  Forge Forge,
  ForgeConnectionKind Kind,
  string ExternalAccountId,
  Uri BaseAddress,
  Guid? TenantId,
  string? ServiceAccountExternalId,
  DateTimeOffset? ExpiresAt,
  ForgeConnectionStatus Status,
  DateTimeOffset ConnectedAt,
  DateTimeOffset? SuspendedAt,
  DateTimeOffset? LastCheckedAt,
  string? LastError,
  bool HasPreviousWebhookSecret,
  IReadOnlyList<ForgeHook> Hooks)
{
  #region Methods

  /// <summary>Summarizes a connection and its hooks, leaving out its secrets.</summary>
  /// <param name="connection">The connection.</param>
  /// <param name="hooks">The hooks of the connection.</param>
  /// <returns>The summary.</returns>
  /// <exception cref="ArgumentNullException">
  ///   <paramref name="connection" /> or <paramref name="hooks" /> is <see langword="null" />.
  /// </exception>
  public static ForgeConnectionSummary Of(ForgeConnection connection, IReadOnlyList<ForgeHook> hooks)
  {
    ArgumentNullException.ThrowIfNull(connection);
    ArgumentNullException.ThrowIfNull(hooks);

    return new ForgeConnectionSummary(
      connection.Id,
      connection.Forge,
      connection.Kind,
      connection.ExternalAccountId,
      connection.BaseAddress,
      connection.TenantId,
      connection.ServiceAccountExternalId,
      connection.ExpiresAt,
      connection.Status,
      connection.ConnectedAt,
      connection.SuspendedAt,
      connection.LastCheckedAt,
      connection.LastError,
      connection.WebhookSecretPreviousProtected is not null,
      hooks
    );
  }

  #endregion
}
