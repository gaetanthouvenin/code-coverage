// ------------------------------------------------------------------------------------------------
// <copyright file="OrganizationTabs.razor.cs" company="Gaëtan Thouvenin">
//   Copyright (c) Gaëtan Thouvenin. All rights reserved.
// </copyright>
// ------------------------------------------------------------------------------------------------

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

using CodeCoverage.Web.Components.Ui.Icons;
using CodeCoverage.Web.Components.Ui.Models;
using CodeCoverage.Web.Mapping;
using CodeCoverage.Web.Resources;

namespace CodeCoverage.Web.Components.Organizations;

/// <summary>The sections of an organization, in pill tabs, for its administrators.</summary>
/// <remarks>
///   The order of the validated mockup: the repositories, the upload tokens, the settings, then the connection, which only
///   an organization of a forge with connections has: a GitHub organization is served by the installations of the App.
/// </remarks>
public partial class OrganizationTabs
{
  #region Parameters

  /// <summary>Gets or sets the forge segment of the organization.</summary>
  [Parameter, EditorRequired]
  public string Forge { get; set; } = null!;

  /// <summary>Gets or sets the login of the organization.</summary>
  [Parameter, EditorRequired]
  public string Login { get; set; } = null!;

  #endregion

  #region Injected services

  [Inject]
  private IStringLocalizer<Common> L { get; set; } = null!;

  #endregion

  #region Properties

  private IReadOnlyList<CcNavItem> Items { get; set; } = [];

  #endregion

  #region Lifecycle

  /// <inheritdoc />
  protected override void OnParametersSet()
  {
    var root = $"orgs/{Uri.EscapeDataString(Forge)}/{Uri.EscapeDataString(Login)}";

    List<CcNavItem> items =
    [
      new CcNavItem($"{root}/repositories", L["Tab_OrgRepositories"], CcIconName.Repo),
      new CcNavItem($"{root}/upload-tokens", L["Tab_UploadTokens"], CcIconName.Key),
      new CcNavItem($"{root}/settings", L["Tab_OrgSettings"], CcIconName.Gear),
    ];

    if (OrganizationsMapper.HasConnectionPage(Forge))
    {
      items.Add(new CcNavItem($"{root}/connection", L["Tab_OrgConnection"], CcIconName.Plug));
    }

    Items = items;
  }

  #endregion
}
