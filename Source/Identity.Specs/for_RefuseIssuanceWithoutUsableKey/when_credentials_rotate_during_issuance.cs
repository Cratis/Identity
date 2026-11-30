// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Identity.Authorization;
using Cratis.Identity.given;
using Cratis.Identity.Keys;
using Microsoft.Extensions.Logging.Abstractions;
using OpenIddict.Abstractions;
using OpenIddict.Server;
using static OpenIddict.Abstractions.OpenIddictConstants;
using static OpenIddict.Server.OpenIddictServerEvents;

namespace Cratis.Identity.for_RefuseIssuanceWithoutUsableKey;

public class when_credentials_rotate_during_issuance : for_SecretStoreKeys.given.a_secret_store_directory
{
    [Theory]
    [InlineData(TokenTypeIdentifiers.AccessToken, false, true)]
    [InlineData(TokenTypeIdentifiers.AccessToken, true, true)]
    [InlineData(TokenTypeIdentifiers.AccessToken, true, false)]
    [InlineData(TokenTypeIdentifiers.IdentityToken, true, true)]
    public async Task should_reject_the_stale_transaction_without_removing_verification_keys(string tokenType, bool rotateSigning, bool expire)
    {
        var purpose = rotateSigning ? "signing" : "encryption";
        var end = expire ? KeyMaterial.Now.AddMinutes(1) : KeyMaterial.Now.AddDays(1);
        new StoreFiles().Pair(purpose, "a", KeyMaterial.Rsa(KeyMaterial.Now.AddHours(-1), end)).WriteTo(_directory);
        Open();
        var handler = new RefuseIssuanceWithoutUsableKey(_keys);
        var old = Transaction();
        var original = new ProcessSignInContext(old);
        await handler.HandleAsync(original);
        original.IsRejected.ShouldBeFalse();

        new StoreFiles().Pair(purpose, "next", KeyMaterial.Rsa(KeyMaterial.Now.AddMinutes(-20), KeyMaterial.Now.AddDays(10))).WriteTo(_directory);
        _time.Now = KeyMaterial.Now.AddMinutes(2);
        _keys.Reload();
        var staleSignIn = new ProcessSignInContext(old);
        var staleJwt = Token(old, tokenType);
        var current = Transaction();
        var currentJwt = Token(current, tokenType);

        await handler.HandleAsync(staleSignIn);
        await handler.HandleAsync(staleJwt);
        await handler.HandleAsync(currentJwt);

        staleSignIn.IsRejected.ShouldBeTrue();
        staleJwt.IsRejected.ShouldBeTrue();
        currentJwt.IsRejected.ShouldBeFalse();
        current.Options.SigningCredentials.Select(credential => credential.Key.KeyId).ShouldContain(old.Options.SigningCredentials[0].Key.KeyId);
    }

    static GenerateTokenContext Token(OpenIddictServerTransaction transaction, string type)
    {
        var context = new GenerateTokenContext(transaction) { TokenType = type, TokenFormat = TokenFormats.Private.JsonWebToken };
        context.SecurityTokenDescriptor.SigningCredentials = transaction.Options.SigningCredentials[0];
        context.SecurityTokenDescriptor.EncryptingCredentials = type == TokenTypeIdentifiers.IdentityToken ? null : transaction.Options.EncryptionCredentials[0];
        return context;
    }

    OpenIddictServerTransaction Transaction()
    {
        var options = new OpenIddictServerOptions();
        var configure = new ConfigureServerKeys(_keys);
        configure.Configure(options);
        configure.PostConfigure(null, options);
        return new()
        {
            EndpointType = OpenIddictServerEndpointType.Token,
            Logger = NullLogger.Instance,
            Options = options,
            Request = new OpenIddictRequest()
        };
    }
}
