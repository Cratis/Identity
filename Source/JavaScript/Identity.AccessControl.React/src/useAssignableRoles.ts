// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { DeclaredRoles } from '@cratis/identity.access-control/Declarations';
import { AccessControlProps, productOf } from './AccessControlProps.js';

/**
 * Gets the names of the roles that can be assigned for a product: the declared ones and Cratis Identity's own. A role for
 * the system owner is offered only in the system owner tenant, and never to machine callers.
 * @param product The product.
 * @param tenant The tenant the roles are assigned in; leave it out for roles that belong to no tenant.
 * @param forMachines Whether the roles are for machine callers, who are in no tenant.
 * @returns The names of the roles.
 */
export const useAssignableRoles = (product: AccessControlProps['product'], tenant?: string, forMachines = false) => {
    const [roles] = DeclaredRoles.use({ product: productOf(product), tenant });
    return roles.isSuccess ? roles.data.filter(role => !(forMachines && role.systemOwner)).map(role => role.name) : [];
};
