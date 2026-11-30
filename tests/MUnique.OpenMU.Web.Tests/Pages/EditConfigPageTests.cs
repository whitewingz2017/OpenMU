// <copyright file="EditConfigPageTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Web.Tests.Pages;

using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.Persistence;
using MUnique.OpenMU.Persistence.InMemory;
using MUnique.OpenMU.Web.AdminPanel.Pages;
using MUnique.OpenMU.Web.Shared.Components.Modal;
using MUnique.OpenMU.Web.Shared.Services;

/// <summary>
/// Tests editing nested configuration objects.
/// </summary>
[TestFixture]
public class EditConfigPageTests
{
    /// <summary>
    /// Existing and newly added base power-ups can be opened and saved by their edit link.
    /// </summary>
    /// <param name="addAfterLookup">Whether the power-up is added after the parent has been looked up.</param>
    /// <returns>The test task.</returns>
    [TestCase(false)]
    [TestCase(true)]
    public async Task EditBasePowerUpAsync(bool addAfterLookup)
    {
        var provider = new InMemoryPersistenceContextProvider();
        using var source = new GameConfigurationDataSource(NullLogger<GameConfigurationDataSource>.Instance, provider);
        var persistenceContext = await source.GetContextAsync(default).ConfigureAwait(false);
        var configuration = persistenceContext.CreateNew<GameConfiguration>();
        var item = persistenceContext.CreateNew<ItemDefinition>();
        configuration.Items.Add(item);
        var attribute = persistenceContext.CreateNew<AttributeDefinition>();
        attribute.Designation = "Final Defense";
        configuration.Attributes.Add(attribute);
        var powerUp = persistenceContext.CreateNew<ItemBasePowerUpDefinition>();
        powerUp.TargetAttribute = attribute;
        powerUp.BaseValue = 100;
        powerUp.AggregateType = AggregateType.AddRaw;
        await source.GetOwnerAsync().ConfigureAwait(false);
        if (addAfterLookup)
        {
            Assert.That(source.Get(item.GetId()), Is.SameAs(item));
        }

        item.BasePowerUpAttributes.Add(powerUp);
        await persistenceContext.SaveChangesAsync().ConfigureAwait(false);
        var saved = false;
        ((InMemoryContext)persistenceContext).SavedChanges += (_, _) => saved = true;

        using var context = new BunitContext();
        context.Services.AddLogging();
        context.Services.AddSingleton<IPersistenceContextProvider>(provider);
        context.Services.AddSingleton<IDataSource<GameConfiguration>>(source);
        context.Services.AddScoped<IModalService, ModalService>();
        context.Services.AddToasts();
        context.Services.AddScoped<NavigationHistory>();
        context.Services.AddScoped<LoadingOverlayService>();
        context.Services.AddScoped<IChangeNotificationService, ChangeNotificationService>();
        context.Services.AddScoped<ILookupController, PersistentObjectsLookupController>();

        var page = context.Render<EditConfig>(parameters => parameters
            .Add(p => p.TypeString, typeof(ItemBasePowerUpDefinition).FullName!)
            .Add(p => p.Id, powerUp.GetId()));

        page.WaitForAssertion(() => Assert.That(page.Find("#BaseValue").GetAttribute("value"), Is.EqualTo("100")));
        Assert.That(page.Find($"a[href='edit-config/{typeof(AttributeDefinition).FullName}/{attribute.GetId()}']").TextContent, Is.EqualTo("Final Defense"));
        page.Find("#BaseValue").Change("125");
        page.Find("form").Submit();
        Assert.That(powerUp.BaseValue, Is.EqualTo(125));
        Assert.That(saved, Is.True);
    }
}
