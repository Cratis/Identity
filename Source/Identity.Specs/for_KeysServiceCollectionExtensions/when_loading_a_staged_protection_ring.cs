// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Xml.Linq;
using Cratis.Identity.Configuration;
using Cratis.Identity.given;
using Cratis.Identity.Keys;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Cratis.Identity.for_KeysServiceCollectionExtensions;

public class when_loading_a_staged_protection_ring : for_SecretStoreKeys.given.a_secret_store_directory
{
    FixedTimeProvider _reloadTime;

    void Establish() => _reloadTime = new(DateTimeOffset.UtcNow);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void should_refuse_startup_without_an_active_usable_key(bool future)
    {
        var now = _time.GetUtcNow();
        var candidate = Generate(future ? now.AddDays(1) : now.AddDays(-1), now.AddDays(90));
        if (!future)
        {
            BreakDescriptor(candidate);
        }

        Publish("a", candidate);
        using var services = Host(_time);
        Catch.Exception(() => services.GetRequiredService<SecretStoreKeys>()).ShouldBeOfExactType<InvalidKeyMaterial>();
    }

    [Fact]
    public void should_keep_protecting_and_unprotecting_when_a_retained_key_is_unusable()
    {
        var now = _reloadTime.GetUtcNow();
        new StoreFiles()
            .Pair("signing", "a", KeyMaterial.Rsa(now.AddDays(-1), now.AddDays(90)))
            .Pair("encryption", "a", KeyMaterial.Rsa(now.AddDays(-1), now.AddDays(90)))
            .WriteTo(_directory);
        Publish("a", Generate(now.AddDays(-1), now.AddDays(90)));
        using var services = Host(_reloadTime);
        var keys = services.GetRequiredService<SecretStoreKeys>();
        var protector = services.GetRequiredService<IDataProtectionProvider>().CreateProtector("staged-spec");
        var original = protector.Protect("original");
        var retained = Generate(now.AddDays(-30), now.AddDays(-1));
        BreakDescriptor(retained);
        Publish("retained", retained);

        keys.Reload();

        services.GetRequiredService<IKeyManager>().GetAllKeys().Count.ShouldEqual(1);
        protector.Unprotect(original).ShouldEqual("original");
        protector.Unprotect(protector.Protect("after reload")).ShouldEqual("after reload");
    }

    static void BreakDescriptor(XElement candidate) => candidate.Element("descriptor")!.SetAttributeValue("deserializerType", "Missing.TestDescriptor, Missing.TestAssembly");

    XElement Generate(DateTimeOffset activation, DateTimeOffset expiration)
    {
        var directory = Directory.CreateDirectory(Path.Combine(_directory, Guid.NewGuid().ToString("N")));
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDataProtection().PersistKeysToFileSystem(directory);
        using var provider = services.BuildServiceProvider();
        provider.GetRequiredService<IKeyManager>().CreateNewKey(activation, expiration);
        return XElement.Load(directory.GetFiles("*.xml").Single().FullName);
    }

    void Publish(string name, XElement candidate) => candidate.Save(Path.Combine(_directory, $"data-protection.{name}.xml"));

    ServiceProvider Host(TimeProvider time)
    {
        var options = new IdentityOptions { SecretStore = _options };
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(time);
        services.AddSingleton(Options.Create(options));
        services.AddSecretStoreKeys(options);
        return services.BuildServiceProvider();
    }
}
