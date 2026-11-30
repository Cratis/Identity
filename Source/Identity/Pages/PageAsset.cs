// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.Pages;

/// <summary>A served page asset.</summary>
/// <param name="Bytes">The content.</param>
/// <param name="ContentType">The media type.</param>
/// <param name="Version">The content hash, used in the asset path and as the ETag.</param>
internal sealed record PageAsset(byte[] Bytes, string ContentType, string Version);
