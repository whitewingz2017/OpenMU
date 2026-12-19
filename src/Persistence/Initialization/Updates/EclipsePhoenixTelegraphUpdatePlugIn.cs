// <copyright file="EclipsePhoenixTelegraphUpdatePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix.Maps;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Enables the telegraphed area attack of Eclipse Phoenix on existing Season Six servers.
/// </summary>
[PlugIn]
[Display(Name = nameof(PlugInResources.EclipsePhoenixTelegraphUpdatePlugIn_Name), Description = nameof(PlugInResources.EclipsePhoenixTelegraphUpdatePlugIn_Description), ResourceType = typeof(PlugInResources))]
[Guid("7f9f0d31-20e5-49f0-8f36-df4d5df775b8")]
public sealed class EclipsePhoenixTelegraphUpdatePlugIn : UpdatePlugInBase
{
    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override string Name => PlugInResources.EclipsePhoenixTelegraphUpdatePlugIn_Name;

    /// <inheritdoc />
    public override string Description => PlugInResources.EclipsePhoenixTelegraphUpdatePlugIn_Description;

    /// <inheritdoc />
    public override bool IsMandatory => false;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 17, 0, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        var map = gameConfiguration.Maps.Single(m => m.Number == Icarus.Number && m.Discriminator == 0);
        EclipsePhoenix.Ensure(context, gameConfiguration, map);
        return ValueTask.CompletedTask;
    }
}
