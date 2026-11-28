// ------------------------------------------------------------------------------------------------
// <copyright file="GetOrganizationConnectionQueryHandler.cs" company="Gaëtan Thouvenin">
//   Copyright (c) Gaëtan Thouvenin. All rights reserved.
// </copyright>
// ------------------------------------------------------------------------------------------------

using Mediator;

using CodeCoverage.Application.Exceptions;
using CodeCoverage.Domain.Connections;
using CodeCoverage.Domain.Ports;

namespace CodeCoverage.Application.Features.Connections.Queries.GetOrganizationConnection;

/// <summary>Handler for the <see cref="GetOrganizationConnectionQuery" /> query.</summary>
/// <param name="connections">The connections of the organizations of the forges other than GitHub.</param>
/// <param name="hooks">The hooks the connections of the organization of the scope created at their forge.</param>
/// <param name="organization">The organization of the scope.</param>
/// <remarks>
///   The connections are read for the organization of the scope only. When it holds several of them, the one that is
///   not suspended comes first, then the most recent: the one that serves the organization now. Its secrets never leave
///   the handler: <see cref="ForgeConnectionSummary.Of" /> leaves them out.
/// </remarks>
internal sealed class GetOrganizationConnectionQueryHandler(
  IForgeConnectionRepository connections,
  IForgeHookRepository hooks,
  ICurrentOrganization organization) : IQueryHandler<GetOrganizationConnectionQuery, ForgeConnectionSummary>
{
  #region Implementation of IQueryHandler<GetOrganizationConnectionQuery,ForgeConnectionSummary>

  /// <inheritdoc />
  /// <exception cref="NotFoundException">The organization of the scope has no connection, as a GitHub organization.</exception>
  public async ValueTask<ForgeConnectionSummary> Handle(GetOrganizationConnectionQuery query, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(query);

    var listed = await connections.ListForOrganizationAsync(organization.Id, cancellationToken).ConfigureAwait(false);
    var connection = listed.OrderBy(static c => c.Status is ForgeConnectionStatus.Suspended)
                           .ThenByDescending(static c => c.ConnectedAt)
                           .FirstOrDefault();

    NotFoundException.ThrowIfNotInOrganization(connection, organization.Id);

    var found = await hooks.ListAsync(connection.Id, cancellationToken).ConfigureAwait(false);

    return ForgeConnectionSummary.Of(connection, found);
  }

  #endregion
}
