// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

#nullable enable

namespace Forma.Xaml.Tests;

public sealed class ViewLoaderTest
{
    [Test]
    public void LegacyRegistrationIsAvailableThroughTheSharedLoader()
    {
        var services = new Services();
        FormaXamlLoader.Register<LegacyView>(
            provider => new LegacyView { Services = provider },
            (provider, view) => view.Services = provider);

        Assert.That(ViewLoader.Load<LegacyView>(services).Services, Is.SameAs(services));
        Assert.That(((LegacyView)ViewLoader.Load(typeof(LegacyView), services)).Services, Is.SameAs(services));
        var instance = new LegacyView();
        ViewLoader.Load(instance, services);
        Assert.That(instance.Services, Is.SameAs(services));
    }

    [Test]
    public void SharedRegistrationCanPopulateThroughTheLegacyLoader()
    {
        var services = new Services();
        ViewLoader.RegisterPopulate<SharedView>((provider, view) => view.Services = provider);

        var instance = new SharedView();
        FormaXamlLoader.Load(instance, services);
        Assert.That(instance.Services, Is.SameAs(services));
        Assert.That(() => ViewLoader.Load<SharedView>(), Throws.InvalidOperationException);
    }

    private sealed class LegacyView
    {
        public IServiceProvider? Services { get; set; }
    }

    private sealed class SharedView
    {
        public IServiceProvider? Services { get; set; }
    }

    private sealed class Services : IServiceProvider
    {
        public object? GetService(Type serviceType) => null;
    }
}
