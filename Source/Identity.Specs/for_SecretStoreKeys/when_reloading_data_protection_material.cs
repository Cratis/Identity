// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Xml.Linq;
using Cratis.Identity.given;

namespace Cratis.Identity.for_SecretStoreKeys;

public class when_reloading_data_protection_material : given.a_secret_store_directory
{
    const string KeyFile = "data-protection.a.xml";

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    void should_only_publish_replacement_material_with_a_fresh_id(bool freshId)
    {
        Open();
        var original = _keys.Current;
        var change = _keys.CacheExpirationToken;
        var replacement = XElement.Parse(KeyMaterial.DataProtectionKey(KeyMaterial.Now.AddDays(-1), KeyMaterial.Now.AddDays(90)));
        if (!freshId)
        {
            replacement.SetAttributeValue("id", XElement.Parse(_files[KeyFile]).Attribute("id")!.Value);
        }

        replacement.Save(Path.Combine(_directory, KeyFile));
        _keys.Reload();

        ReferenceEquals(_keys.Current, original).ShouldEqual(!freshId);
        change.IsCancellationRequested.ShouldEqual(freshId);
        _keys.CanIssueIdentityTokens.ShouldEqual(freshId);
    }
}
