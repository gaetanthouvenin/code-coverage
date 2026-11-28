// ------------------------------------------------------------------------------------------------
// <copyright file="GetOrganizationConnectionQuery.cs" company="Gaëtan Thouvenin">
//   Copyright (c) Gaëtan Thouvenin. All rights reserved.
// </copyright>
// ------------------------------------------------------------------------------------------------

using Mediator;

using CodeCoverage.Application.Security;
using CodeCoverage.Domain.Connections;
using CodeCoverage.Domain.Organizations;

namespace CodeCoverage.Application.Features.Connections.Queries.GetOrganizationConnection;

/// <summary>Reads the forge connection of an organization and the state of its hooks, without any secret.</summary>
/// <param name="Forge">The forge of the organization.</param>
/// <param name="Login">The login of the organization.</param>
/// <remarks>
///   A GitHub organization has no connection, only installations of the GitHub App: it is refused like an organization
///   with no connection (ADR-017).
/// </remarks>
public sealed record GetOrganizationConnectionQuery(Forge Forge, string Login) : IQuery<ForgeConnectionSummary>, IOrganizationScoped
{
  #region Properties

  /// <inheritdoc />
  public OrganizationRole RequiredRole => OrganizationRole.Admin;

  #endregion
}
