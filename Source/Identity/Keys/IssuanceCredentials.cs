// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Microsoft.IdentityModel.Tokens;

namespace Cratis.Identity.Keys;

/// <summary>Matches transaction credentials to the live keys without narrowing the published verification ring.</summary>
internal static class IssuanceCredentials
{
    /// <summary>Matches the signer and, when required, the encrypter.</summary>
    /// <param name="signing">The transaction signer.</param>
    /// <param name="signer">The live signer.</param>
    /// <param name="encryption">The transaction encrypter.</param>
    /// <param name="encrypter">The live encrypter, or null for a signed-only token.</param>
    /// <returns>Whether the transaction can issue with these keys.</returns>
    internal static bool Match(SigningCredentials? signing, RealmKey? signer, EncryptingCredentials? encryption, RealmKey? encrypter) =>
        SigningMatches(signing, signer) && (encrypter is null ? encryption is null : EncryptsWith(encryption, encrypter));

    static bool SigningMatches(SigningCredentials? credentials, RealmKey? key) =>
        credentials is not null && key is not null && credentials.Algorithm == key.Algorithm && Matches(credentials.Key, key);

    static bool EncryptsWith(EncryptingCredentials? credentials, RealmKey key) => credentials is not null &&
        credentials.Alg == key.Algorithm && credentials.Enc == SecurityAlgorithms.Aes256CbcHmacSha512 && Matches(credentials.Key, key);

    static bool Matches(SecurityKey credential, RealmKey key) => string.Equals(credential.KeyId, key.Kid, StringComparison.OrdinalIgnoreCase) && credential switch
    {
        X509SecurityKey x509 => x509.Certificate.Equals(key.Certificate),
        ECDsaSecurityKey ec => key.Certificate.PublicKey.ExportSubjectPublicKeyInfo().AsSpan().SequenceEqual(ec.ECDsa.ExportSubjectPublicKeyInfo()),
        _ => false
    };
}
