// ------------------------------------------------------------------------------------------------
// <copyright file="OrganizationHookState.cs" company="Gaëtan Thouvenin">
//   Copyright (c) Gaëtan Thouvenin. All rights reserved.
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace CodeCoverage.Web.ViewModels.Organizations;

/// <summary>The state of a hook of the forge connection of an organization, as last checked.</summary>
public enum OrganizationHookState
{
  /// <summary>The hook exists at the forge and delivers its events.</summary>
  Active,

  /// <summary>The hook exists at the forge, but is turned off.</summary>
  Disabled,

  /// <summary>The hook does not exist at the forge, or not yet.</summary>
  Missing,

  /// <summary>The credential of the connection has no right to read or create the hook.</summary>
  Forbidden,
}