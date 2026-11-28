// ------------------------------------------------------------------------------------------------
// <copyright file="HookStateBadge.razor.cs" company="Gaëtan Thouvenin">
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

/// <summary>The state of a hook of a forge connection, as a badge: a forbidden hook stands out in danger.</summary>
public partial class HookStateBadge
{
  #region Parameters

  /// <summary>Gets or sets the state of the hook.</summary>
  [Parameter, EditorRequired]
  public OrganizationHookState State { get; set; }

  #endregion

  #region Injected services

  [Inject]
  private IStringLocalizer<Common> L { get; set; } = null!;

  #endregion

  #region Properties

  private CcTone Tone =>
    State switch
    {
      OrganizationHookState.Active => CcTone.Success,
      OrganizationHookState.Missing => CcTone.Warning,
      OrganizationHookState.Forbidden => CcTone.Danger,
      var _ => CcTone.Neutral,
    };

  private CcIconName IconName =>
    State switch
    {
      OrganizationHookState.Active => CcIconName.Check,
      OrganizationHookState.Missing => CcIconName.Alert,
      OrganizationHookState.Forbidden => CcIconName.Shield,
      var _ => CcIconName.Close,
    };

  #endregion
}