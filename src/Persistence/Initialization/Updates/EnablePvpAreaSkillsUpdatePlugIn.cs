// <copyright file="EnablePvpAreaSkillsUpdatePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Globalization;
using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.Persistence.Initialization.Properties;
using MUnique.OpenMU.PlugIns;

/// <summary>Enables area damage to players in existing Season 6 configurations.</summary>
[PlugIn]
[Guid("ac50f708-f103-44d6-9e49-e96e3ea48258")]
public sealed class EnablePvpAreaSkillsUpdatePlugIn : UpdatePlugInBase
{
    /// <inheritdoc />
    public override string Name => PlugInResources.ResourceManager.GetString("EnablePvpAreaSkillsUpdatePlugIn_Name", CultureInfo.CurrentUICulture)!;

    /// <inheritdoc />
    public override string Description => PlugInResources.ResourceManager.GetString("EnablePvpAreaSkillsUpdatePlugIn_Description", CultureInfo.CurrentUICulture)!;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => false;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 11, 29, 0, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        gameConfiguration.AreaSkillHitsPlayer = true;
        return ValueTask.CompletedTask;
    }
}
