// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { DeclaredRoles } from '@cratis/identity.access-control/Declarations';
import { AccessControlProps, productOf } from './AccessControlProps.js';

/**
 * Gets the names of the roles that can be assigned for a product: the declared ones and Cratis Identity's own.
 * @param product The product.
 * @returns The names of the roles.
 */
export const useAssignableRoles = (product: AccessControlProps['product']) => {
    const [roles] = DeclaredRoles.use({ product: productOf(product) });
    return roles.isSuccess ? roles.data.map(role => role.name) : [];
};
