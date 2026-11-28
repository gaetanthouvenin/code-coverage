// ------------------------------------------------------------------------------------------------
// <copyright file="OrganizationHookViewModel.cs" company="Gaëtan Thouvenin">
//   Copyright (c) Gaëtan Thouvenin. All rights reserved.
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace CodeCoverage.Web.ViewModels.Organizations;

/// <summary>A hook of the forge connection of an organization, as its page lists it.</summary>
/// <param name="ScopeKindName">The name of what the hook covers in the resources (<c>ForgeHookScopeKind_{name}</c>).</param>
/// <param name="ScopeExternalId">The identifier the forge gives the account, the project or the repository it covers.</param>
/// <param name="State">The state of the hook, as last checked.</param>
/// <param name="ExternalId">The identifier the forge gives the hook, or <see langword="null" /> when none is known.</param>
/// <param name="LastCheckedAt">When the hook was last checked, in UTC.</param>
/// <param name="LastError">Why the forge turned it off or refused it, as recorded, or <see langword="null" />.</param>
public sealed record OrganizationHookViewModel(
  string ScopeKindName,
  string ScopeExternalId,
  OrganizationHookState State,
  string? ExternalId,
  DateTimeOffset LastCheckedAt,
  string? LastError);