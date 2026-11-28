// ------------------------------------------------------------------------------------------------
// <copyright file="OrganizationConnectionStatus.cs" company="Gaëtan Thouvenin">
//   Copyright (c) Gaëtan Thouvenin. All rights reserved.
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace CodeCoverage.Web.ViewModels.Organizations;

/// <summary>The health of the forge connection of an organization, as its page shows it.</summary>
public enum OrganizationConnectionStatus
{
  /// <summary>The last check succeeded and the credential does not expire soon.</summary>
  Active,

  /// <summary>The last check failed: the forge refused the credential or could not be reached.</summary>
  Failing,

  /// <summary>The last check succeeded, but the credential expires soon.</summary>
  Expiring,

  /// <summary>Suspended: nothing reaches the forge through the connection.</summary>
  Suspended,
}