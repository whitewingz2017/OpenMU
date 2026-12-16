// <copyright file="EclipsePhoenixUpdatePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix.Maps;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Installs the optional Eclipse Phoenix encounter on existing Season Six servers.
/// </summary>
[PlugIn]
[Display(Name = nameof(PlugInResources.EclipsePhoenixUpdatePlugIn_Name), Description = nameof(PlugInResources.EclipsePhoenixUpdatePlugIn_Description), ResourceType = typeof(PlugInResources))]
[Guid("f34c7e64-2306-43c5-a54f-7cf61df77664")]
public sealed class EclipsePhoenixUpdatePlugIn : UpdatePlugInBase
{
    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override string Name => PlugInResources.EclipsePhoenixUpdatePlugIn_Name;

    /// <inheritdoc />
    public override string Description => PlugInResources.EclipsePhoenixUpdatePlugIn_Description;

    /// <inheritdoc />
    public override bool IsMandatory => false;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 16, 0, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        var map = gameConfiguration.Maps.Single(m => m.Number == Icarus.Number && m.Discriminator == 0);
        EclipsePhoenix.Ensure(context, gameConfiguration, map);
        return ValueTask.CompletedTask;
    }
}
