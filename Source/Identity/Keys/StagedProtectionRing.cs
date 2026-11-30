// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Xml.Linq;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.AspNetCore.DataProtection.KeyManagement.Internal;
using Microsoft.AspNetCore.DataProtection.Repositories;

namespace Cratis.Identity.Keys;

/// <summary>Validates the candidate through configured Data Protection services without accessing the published ring.</summary>
/// <param name="createManager">Creates a framework key manager bound only to the staged repository.</param>
/// <param name="resolver">The framework's default-key selection policy.</param>
internal sealed class StagedProtectionRing(Func<IXmlRepository, IKeyManager> createManager, IDefaultKeyResolver resolver)
{
    /// <summary>Verifies encryptor construction and use for the default and every retained key.</summary>
    /// <param name="candidate">The unpublished keys.</param>
    /// <param name="now">The validation time.</param>
    /// <returns>The effective default key's expiration.</returns>
    /// <exception cref="InvalidKeyMaterial">The framework cannot use the staged ring.</exception>
    public DateTimeOffset Validate(IReadOnlyList<DataProtectionKey> candidate, DateTimeOffset now)
    {
        try
        {
            var keys = createManager(new Repository(candidate)).GetAllKeys();
            if (keys.Count == candidate.Count && keys.All(CanRoundTrip))
            {
                var resolution = resolver.ResolveDefaultKeyPolicy(now, keys);
                var key = resolution.DefaultKey ?? resolution.FallbackKey;
                if (key is { IsRevoked: false } && key.ActivationDate <= now && now < key.ExpirationDate)
                {
                    return key.ExpirationDate;
                }
            }
        }
        catch (Exception)
        {
            // Framework and custom descriptor exceptions can contain key XML. Do not carry the original exception forward.
            throw UnusableRing();
        }

        throw UnusableRing();
    }

    static InvalidKeyMaterial UnusableRing() => new("data-protection.*.xml", "the Data Protection framework cannot use the staged ring");

    static bool CanRoundTrip(IKey key)
    {
        var encryptor = key.CreateEncryptor();
        if (encryptor is null)
        {
            return false;
        }

        var sample = new ArraySegment<byte>([1]);
        var ciphertext = encryptor.Encrypt(sample, sample);
        return encryptor.Decrypt(new ArraySegment<byte>(ciphertext), sample).AsSpan().SequenceEqual(sample.AsSpan());
    }

    sealed class Repository(IReadOnlyList<DataProtectionKey> candidate) : IXmlRepository
    {
        public IReadOnlyCollection<XElement> GetAllElements() => candidate.Select(key => new XElement(key.Element)).ToArray();

        public void StoreElement(XElement element, string friendlyName) => throw new DataProtectionKeysAreProvisioned();
    }
}
