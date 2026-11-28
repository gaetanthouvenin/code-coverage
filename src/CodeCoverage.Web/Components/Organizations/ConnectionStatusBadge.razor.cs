// ------------------------------------------------------------------------------------------------
// <copyright file="ConnectionStatusBadge.razor.cs" company="Gaëtan Thouvenin">
//   Copyright (c) Gaëtan Thouvenin. All rights reserved.
// </copyright>
// ------------------------------------------------------------------------------------------------

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

using CodeCoverage.Web.Components.Ui.Icons;
using CodeCoverage.Web.Components.Ui.Models;
using CodeCoverage.Web.Resources;
using CodeCoverage.Web.ViewModels.Organizations;

namespace CodeCoverage.Web.Components.Organizations;

/// <summary>The health of a forge connection, as a badge: success when active, warning when expiring, danger otherwise.</summary>
public partial class ConnectionStatusBadge
{
  #region Parameters

  /// <summary>Gets or sets the health of the connection.</summary>
  [Parameter, EditorRequired]
  public OrganizationConnectionStatus Status { get; set; }

  #endregion

  #region Injected services

  [Inject]
  private IStringLocalizer<Common> L { get; set; } = null!;

  #endregion

  #region Properties

  private CcTone Tone =>
    Status switch
    {
      OrganizationConnectionStatus.Active => CcTone.Success,
      OrganizationConnectionStatus.Expiring => CcTone.Warning,
      var _ => CcTone.Danger,
    };

  private CcIconName IconName =>
    Status switch
    {
      OrganizationConnectionStatus.Active => CcIconName.Check,
      OrganizationConnectionStatus.Expiring => CcIconName.Clock,
      OrganizationConnectionStatus.Failing => CcIconName.Close,
      var _ => CcIconName.Alert,
    };

  #endregion
}