// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { AssignRoleToSystem, SystemsOf, WithdrawRoleFromSystem } from '@cratis/identity.access-control/Systems';
import { useState } from 'react';
import { AccessControlProps, productOf } from '../AccessControlProps.js';
import { stateOf } from '../status.js';
import { useAssignableRoles } from '../useAssignableRoles.js';
import { SystemsView } from './SystemsView.js';

/**
 * The roles of machine callers of a product. Only the operator sees and changes them.
 */
export const SystemsPage = ({ product }: AccessControlProps) => {
    const id = productOf(product);
    const [systems, refresh] = SystemsOf.use({ product: id });
    const roles = useAssignableRoles(product, undefined, true);
    const [assign] = AssignRoleToSystem.use();
    const [withdraw] = WithdrawRoleFromSystem.use();
    const [isBusy, setIsBusy] = useState(false);

    const run = async (command: AssignRoleToSystem | WithdrawRoleFromSystem, client: string, role: string) => {
        setIsBusy(true);
        try {
            command.product = id;
            command.client = client;
            command.role = role;
            if ((await command.execute()).isSuccess) {
                await refresh();
            }
        } finally {
            setIsBusy(false);
        }
    };

    return (
        <SystemsView
            systems={systems.isSuccess ? systems.data : []}
            roles={roles}
            isBusy={isBusy}
            {...stateOf(systems)}
            onAssign={(client, role) => void run(assign, client, role)}
            onWithdraw={(client, role) => void run(withdraw, client, role)} />
    );
};
