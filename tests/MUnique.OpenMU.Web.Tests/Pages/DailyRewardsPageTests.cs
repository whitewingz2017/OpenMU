// <copyright file="DailyRewardsPageTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Web.Tests.Pages;

using System.Threading;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.DailyRewards;
using MUnique.OpenMU.Persistence;
using MUnique.OpenMU.PlugIns;
using MUnique.OpenMU.Web.AdminPanel.Pages;
using MUnique.OpenMU.Web.Shared.Components;
using MUnique.OpenMU.Web.Shared.Components.Modal;
using MUnique.OpenMU.Web.Shared.Services;
using BasicModel = MUnique.OpenMU.Persistence.BasicModel;

/// <summary>Checks the daily reward package editor.</summary>
[TestFixture]
public class DailyRewardsPageTests
{
    /// <summary>Two packages for the same class save separately alongside a standalone choice.</summary>
    [Test]
    public void PackageItemsSaveAsOneChoice()
    {
        using var context = new BunitContext();
        var helm = new BasicModel.ItemDefinition { Id = Guid.NewGuid(), Group = 7, Number = 1, Name = "Custom Helm" };
        var wings = new BasicModel.ItemDefinition { Id = Guid.NewGuid(), Group = 12, Number = 1, Name = "Custom Wings" };
        var pet = new BasicModel.ItemDefinition { Id = Guid.NewGuid(), Group = 13, Number = 1, Name = "Custom Pet" };
        var elf = new BasicModel.CharacterClass { Id = Guid.NewGuid(), Number = 8, Name = "Elf" };
        var knight = new BasicModel.CharacterClass { Id = Guid.NewGuid(), Number = 4, Name = "Dark Knight" };
        var mace = new BasicModel.ItemDefinition { Id = Guid.NewGuid(), Group = 2, Number = 1, Name = "Elf Mace", QualifiedCharacters = { elf } };
        var sword = new BasicModel.ItemDefinition { Id = Guid.NewGuid(), Number = 1, Name = "Knight Sword", QualifiedCharacters = { knight } };
        var plugin = new BasicModel.PlugInConfiguration { Id = Guid.NewGuid(), TypeId = typeof(DailyRewardFeaturePlugIn).GUID };
        var configuration = new BasicModel.GameConfiguration
        {
            Items = { helm, wings, pet, mace, sword },
            CharacterClasses = { elf, knight },
            PlugInConfigurations = { plugin },
        };
        var persistence = new Mock<IContext>();
        persistence.Setup(c => c.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var source = new Mock<IDataSource<GameConfiguration>>();
        source.Setup(s => s.GetOwnerAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(configuration);
        source.Setup(s => s.GetContextAsync(It.IsAny<CancellationToken>())).ReturnsAsync(persistence.Object);
        source.Setup(s => s.Get(helm.Id)).Returns(helm);
        source.Setup(s => s.Get(wings.Id)).Returns(wings);
        source.Setup(s => s.Get(pet.Id)).Returns(pet);
        source.Setup(s => s.Get(mace.Id)).Returns(mace);
        source.Setup(s => s.Get(elf.Id)).Returns(elf);
        var provider = new Mock<IPersistenceContextProvider>();
        provider.Setup(p => p.CreateNewTypedContext(typeof(PlugInConfiguration), false, null)).Returns(persistence.Object);
        context.Services.AddSingleton(source.Object);
        context.Services.AddSingleton(new PlugInController(source.Object, Mock.Of<IModalService>(), provider.Object));
        context.Services.AddSingleton(Mock.Of<ILogger<DailyRewards>>());
        context.ComponentFactories.AddStub<Breadcrumb>();

        var page = context.Render<DailyRewards>();
        page.Find(".daily-slot").Click();
        page.Find("#daily-add-package").Click();
        Assert.That(page.Find("#daily-item-picker").HasAttribute("disabled"), Is.True);
        page.Find("#daily-new-package").Input(" Agi Elf ");
        page.Find("#daily-package-family").Change("8");
        Assert.That(page.FindAll("#daily-item-picker option[value='1']"), Is.Empty);
        page.Find("#daily-item-picker").Change("3585");
        Assert.That(page.Find("#daily-choose-one").HasAttribute("checked"), Is.True);
        page.Find(".daily-package button.btn-outline-primary").Click();
        page.Find("#daily-item-picker").Change("6145");
        Assert.That(page.Find(".daily-package").TextContent, Does.Contain(helm.Name.ValueInNeutralLanguage).And.Contain(wings.Name.ValueInNeutralLanguage));
        for (var index = 2; index < 15; index++)
        {
            page.Find(".daily-package button.btn-outline-primary").Click();
            page.Find("#daily-item-picker").Change("6145");
        }

        Assert.That(page.Find(".daily-package button.btn-outline-primary").HasAttribute("disabled"), Is.True);

        page.Find("#daily-add-package").Click();
        page.Find("#daily-new-package").Input("agi elf");
        Assert.That(page.Find("#daily-item-picker").HasAttribute("disabled"), Is.True);
        page.Find("#daily-new-package").Input("Energy Elf (Buffer)");
        page.Find("#daily-package-family").Change("8");
        page.Find("#daily-item-picker").Change("1025");
        page.FindAll(".daily-package button.btn-outline-primary")[1].Click();
        Assert.That(page.FindAll("#daily-item-picker option[value='1']"), Is.Empty);
        page.Find("#daily-item-picker").Change("3585");
        Assert.That(page.FindAll(".daily-package"), Has.Count.EqualTo(2));

        page.Find("#daily-add-item").Click();
        page.Find("#daily-item-picker").Change("6657");
        page.Find(".card-footer .btn-primary").Click();
        page.Find(".daily-actions .btn-primary").Click();

        var saved = plugin.GetConfiguration<DailyRewardSettings>(new ByDataSourceReferenceHandler(source.Object))!.GetDay(1)!;
        Assert.That(saved.ChooseOneItem, Is.True);
        var choices = saved.GetChoices();
        Assert.That(choices, Has.Length.EqualTo(3));
        Assert.That(choices[0].Select(item => item.Item), Is.EqualTo(Enumerable.Repeat(wings, 14).Prepend(helm)));
        Assert.That(choices[0].Select(item => item.PackageName), Is.All.EqualTo("Agi Elf"));
        Assert.That(choices[1].Select(item => item.Item), Is.EqualTo(new[] { mace, helm }));
        Assert.That(choices[1].Select(item => item.PackageName), Is.All.EqualTo("Energy Elf (Buffer)"));
        Assert.That(choices.Take(2).SelectMany(choice => choice).Select(item => item.ClassFamily), Is.All.SameAs(elf));
        Assert.That(choices[2].Single().Item, Is.SameAs(pet));
        Assert.That(choices[2].Single().ClassFamily, Is.Null);
    }
}
