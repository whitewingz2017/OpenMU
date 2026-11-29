// <copyright file="AreaSkillSettingsUpdateTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Tests;

using Microsoft.Extensions.Logging.Abstractions;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.Persistence.Initialization.Skills;
using MUnique.OpenMU.Persistence.Initialization.Updates;
using MUnique.OpenMU.Persistence.InMemory;

/// <summary>
/// Tests that the versioned area skill settings update repairs the Hellfire, Decay
/// and Ice Storm skills on an existing database, without duplicating settings.
/// </summary>
[TestFixture]
internal class AreaSkillSettingsUpdateTest
{
    /// <summary>Fresh and upgraded Season 6 installations enable the shared PvP area hit setting.</summary>
    [Test]
    public async Task EnablesPvpAreaSkillsAsync()
    {
        var (context, configuration) = await CreateSeason6ConfigurationAsync().ConfigureAwait(false);
        using var _ = context;
        Assert.That(configuration.AreaSkillHitsPlayer, Is.True);
        foreach (var number in new[] { SkillNumber.AquaBeam, SkillNumber.Flame, SkillNumber.Twister, SkillNumber.EvilSpirit, SkillNumber.MultiShot })
        {
            Assert.That(configuration.Skills.Single(skill => skill.Number == (short)number).SkillType, Is.EqualTo(SkillType.AreaSkillAutomaticHits));
        }

        configuration.AreaSkillHitsPlayer = false;
        var update = new EnablePvpAreaSkillsUpdatePlugIn();
        Assert.That(update.IsMandatory, Is.False);
        await update.ApplyUpdateAsync(context, configuration).ConfigureAwait(false);
        await update.ApplyUpdateAsync(context, configuration).ConfigureAwait(false);
        Assert.That(configuration.AreaSkillHitsPlayer, Is.True);
    }

    /// <summary>Fresh installations use the four-projectile Multi Shot spread.</summary>
    [Test]
    public async Task FreshMultiShotUsesFourProjectilesAsync()
    {
        var (context, configuration) = await CreateSeason6ConfigurationAsync().ConfigureAwait(false);
        using var _ = context;
        AssertMultiShot(configuration);
    }

    /// <summary>Version six repairs Multi Shot and keeps existing settings on reapplication.</summary>
    /// <param name="missingSettings">Whether Multi Shot had any previous area settings.</param>
    [TestCase(false)]
    [TestCase(true)]
    public async Task VersionSixRepairsMultiShotAsync(bool missingSettings)
    {
        var (context, configuration) = await CreateSeason6ConfigurationAsync().ConfigureAwait(false);
        using var _ = context;
        var update = new AddAreaSkillSettingsUpdatePlugIn();
        var installed = (await context.GetAsync<ConfigurationUpdate>().ConfigureAwait(false)).First(e => e.Key == update.Key);
        installed.Version = 5;

        var multiShot = configuration.Skills.First(s => s.Number == (short)SkillNumber.MultiShot);
        multiShot.AreaSkillSettings!.ProjectileCount = 1;
        if (missingSettings)
        {
            multiShot.AreaSkillSettings = null;
        }

        await update.ApplyUpdateAsync(context, configuration).ConfigureAwait(false);
        AssertMultiShot(configuration);
        var settings = multiShot.AreaSkillSettings;
        await update.ApplyUpdateAsync(context, configuration).ConfigureAwait(false);
        AssertMultiShot(configuration);
        Assert.That(multiShot.AreaSkillSettings, Is.SameAs(settings));
    }

    /// <summary>Fresh installations must damage all monsters within the small Flame area.</summary>
    [Test]
    public async Task FreshFlameHasGuaranteedAreaHitAsync()
    {
        var (context, configuration) = await CreateSeason6ConfigurationAsync().ConfigureAwait(false);
        using var _ = context;
        AssertFlame(configuration);
    }

    /// <summary>An existing installation is repaired without changing other skills, twice safely.</summary>
    /// <param name="missingSettings">Whether the existing installation has no Flame area settings.</param>
    /// <param name="installedVersion">The previous version of the area settings update.</param>
    [TestCase(false, 3)]
    [TestCase(true, 3)]
    [TestCase(false, 4)]
    [TestCase(true, 4)]
    public async Task VersionFiveRepairsFlameOnlyAsync(bool missingSettings, int installedVersion)
    {
        var (context, configuration) = await CreateSeason6ConfigurationAsync().ConfigureAwait(false);
        using var _ = context;
        var update = new AddAreaSkillSettingsUpdatePlugIn();
        var installed = (await context.GetAsync<ConfigurationUpdate>().ConfigureAwait(false)).First(e => e.Key == update.Key);
        installed.Version = installedVersion;
        var flame = configuration.Skills.First(s => s.Number == (short)SkillNumber.Flame);
        flame.SkillType = SkillType.AreaSkillExplicitTarget;
        flame.AreaSkillSettings!.MaximumNumberOfHitsPerAttack = 1;
        flame.AreaSkillSettings.TargetAreaDiameter = 2;
        if (missingSettings) flame.AreaSkillSettings = null;
        var twister = configuration.Skills.First(s => s.Number == (short)SkillNumber.Twister);
        twister.Range = 19;
        await update.ApplyUpdateAsync(context, configuration).ConfigureAwait(false);
        AssertFlame(configuration);
        var count = (await context.GetAsync<AreaSkillSettings>().ConfigureAwait(false)).Count();
        await update.ApplyUpdateAsync(context, configuration).ConfigureAwait(false);
        AssertFlame(configuration);
        Assert.That(twister.Range, Is.EqualTo(19));
        Assert.That((await context.GetAsync<AreaSkillSettings>().ConfigureAwait(false)).Count(), Is.EqualTo(count));
    }

    /// <summary>
    /// Audits ground-area spells for the Flame falloff issue, while preserving
    /// caster-origin falloff configured for Twister and Evil Spirit.
    /// </summary>
    [Test]
    public async Task GroundAreaDistanceFalloffAuditAsync()
    {
        var (context, configuration) = await CreateSeason6ConfigurationAsync().ConfigureAwait(false);
        using var _ = context;
        var groundSkills = configuration.Skills.Where(s => s.AreaSkillSettings?.UseTargetAreaFilter == true).ToList();
        Assert.That(groundSkills.Select(s => s.Number), Does.Contain((short)SkillNumber.Flame));
        foreach (var skill in groundSkills)
        {
            TestContext.Out.WriteLine($"Ground-area skill {skill.Number}: multiplier={skill.AreaSkillSettings!.HitChancePerDistanceMultiplier}, diameter={skill.AreaSkillSettings.TargetAreaDiameter}");
            if (skill.Number is not (short)SkillNumber.Flame and not (short)SkillNumber.FlameStrengthener and not (short)SkillNumber.FlameStrengthenerDuelMaster)
            {
                Assert.That(skill.AreaSkillSettings.HitChancePerDistanceMultiplier, Is.EqualTo(1), $"Unexpected ground falloff on skill {skill.Number}");
            }
        }

        foreach (var number in new[] { SkillNumber.Twister, SkillNumber.EvilSpirit })
        {
            var settings = configuration.Skills.First(s => s.Number == (short)number).AreaSkillSettings!;
            Assert.That(settings.UseTargetAreaFilter, Is.False);
            Assert.That(settings.HitChancePerDistanceMultiplier, Is.LessThan(1));
        }
    }

    /// <summary>
    /// Tests that the update restores missing area skill settings and the Ice Storm
    /// delay on an existing database, and that applying it twice doesn't
    /// duplicate any settings.
    /// </summary>
    [Test]
    public async Task UpdateRepairsAreaSkillSettingsAsync()
    {
        var (context, gameConfiguration) = await CreateSeason6ConfigurationAsync().ConfigureAwait(false);
        using var _ = context;
        var decay = gameConfiguration.Skills.First(s => s.Number == (short)SkillNumber.Decay);
        decay.AreaSkillSettings = null;
        var iceStorm = gameConfiguration.Skills.First(s => s.Number == (short)SkillNumber.IceStorm);
        iceStorm.AreaSkillSettings!.DelayBetweenHits = TimeSpan.FromMilliseconds(200);

        var update = new AddAreaSkillSettingsUpdatePlugIn();
        var installed = (await context.GetAsync<ConfigurationUpdate>().ConfigureAwait(false)).First(e => e.Key == update.Key);
        installed.Version = 2;
        await update.ApplyUpdateAsync(context, gameConfiguration).ConfigureAwait(false);
        var settingsCount = (await context.GetAsync<AreaSkillSettings>().ConfigureAwait(false)).Count();
        await update.ApplyUpdateAsync(context, gameConfiguration).ConfigureAwait(false);

        Assert.That(decay.AreaSkillSettings?.EffectRange, Is.EqualTo(2));
        Assert.That(iceStorm.AreaSkillSettings?.DelayBetweenHits, Is.EqualTo(TimeSpan.Zero));
        Assert.That(gameConfiguration.Skills.First(s => s.Number == (short)SkillNumber.TripleShot).AreaSkillSettings?.ProjectileCount, Is.EqualTo(3));
        Assert.That((await context.GetAsync<AreaSkillSettings>().ConfigureAwait(false)).Count(), Is.EqualTo(settingsCount));
    }

    private static void AssertMultiShot(GameConfiguration configuration)
    {
        var skill = configuration.Skills.First(s => s.Number == (short)SkillNumber.MultiShot);
        Assert.That(skill.SkillType, Is.EqualTo(SkillType.AreaSkillAutomaticHits));
        Assert.That(skill.AreaSkillSettings!.UseFrustumFilter, Is.True);
        Assert.That(skill.AreaSkillSettings.ProjectileCount, Is.EqualTo(4));
    }

    private static void AssertFlame(GameConfiguration configuration)
    {
        foreach (var skill in configuration.Skills.Where(s => s.Number is (short)SkillNumber.Flame or (short)SkillNumber.FlameStrengthener or (short)SkillNumber.FlameStrengthenerDuelMaster))
        {
            Assert.That(skill.SkillType, Is.EqualTo(SkillType.AreaSkillAutomaticHits));
            Assert.That(skill.AreaSkillSettings!.UseTargetAreaFilter, Is.True);
            Assert.That(skill.AreaSkillSettings.TargetAreaDiameter, Is.EqualTo(3));
            Assert.That(skill.AreaSkillSettings.MinimumNumberOfHitsPerTarget, Is.EqualTo(1));
            Assert.That(skill.AreaSkillSettings.MaximumNumberOfHitsPerAttack, Is.Zero);
            Assert.That(skill.AreaSkillSettings.HitChancePerDistanceMultiplier, Is.EqualTo(1));
        }
    }

    private static async Task<(IContext Context, GameConfiguration GameConfiguration)> CreateSeason6ConfigurationAsync()
    {
        var contextProvider = new InMemoryPersistenceContextProvider();
        var dataInitialization = new VersionSeasonSix.DataInitialization(contextProvider, new NullLoggerFactory());
        await dataInitialization.CreateInitialDataAsync(1, true).ConfigureAwait(false);

        var context = contextProvider.CreateNewContext();
        var gameConfiguration = (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).First();
        return (context, gameConfiguration);
    }
}
