// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { DeclaredOperations, DeclaredRoles } from '@cratis/identity.access-control/Declarations';
import { AccessControlProps, productOf } from '../AccessControlProps.js';
import { stateOf } from '../status.js';
import { RolesView } from './RolesView.js';

/**
 * The roles a product declares and what its operations require. Read only.
 */
export const RolesPage = ({ product, tenant }: AccessControlProps) => {
    const id = productOf(product);
    const [roles] = DeclaredRoles.use({ product: id, tenant });
    const [operations] = DeclaredOperations.use({ product: id });

    return (
        <RolesView
            roles={roles.isSuccess ? roles.data : []}
            operations={operations.isSuccess ? operations.data : []}
            {...stateOf(roles)} />
    );
};
