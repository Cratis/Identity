// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';

/**
 * The props every access control page takes.
 */
export interface AccessControlProps {
    /** The product: its identifier, as a Guid or its text. */
    product: Guid | string;

    /** The tenant of the product. */
    tenant: string;
}

/**
 * Gets the product as a Guid.
 * @param product The product as a Guid or its text.
 * @returns The Guid.
 */
export const productOf = (product: Guid | string) => typeof product === 'string' ? Guid.parse(product) : product;
