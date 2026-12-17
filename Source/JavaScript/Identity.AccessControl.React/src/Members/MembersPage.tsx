// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { AssignRoleToMember, MembersOf, WithdrawRoleFromMember } from '@cratis/identity.access-control/Members';
import { useState } from 'react';
import { AccessControlProps, productOf } from '../AccessControlProps.js';
import { memberOf } from '../memberOf.js';
import { MemberInput } from '../MemberInput.js';
import { stateOf } from '../status.js';
import { useAssignableRoles } from '../useAssignableRoles.js';
import { MembersView } from './MembersView.js';

/**
 * The members of a tenant with their roles. Assigning and withdrawing roles needs an access administrator; the backend
 * refuses everyone else and says why.
 */
export const MembersPage = ({ product, tenant }: AccessControlProps) => {
    const id = productOf(product);
    const [members, refresh] = MembersOf.use({ product: id, tenant });
    const roles = useAssignableRoles(product, tenant);
    const [assign] = AssignRoleToMember.use();
    const [withdraw] = WithdrawRoleFromMember.use();
    const [isBusy, setIsBusy] = useState(false);

    const run = async (command: AssignRoleToMember | WithdrawRoleFromMember, member: MemberInput, role: string) => {
        setIsBusy(true);
        try {
            command.product = id;
            command.tenant = tenant;
            command.member = memberOf(member);
            command.role = role;
            if ((await command.execute()).isSuccess) {
                await refresh();
            }
        } finally {
            setIsBusy(false);
        }
    };

    return (
        <MembersView
            members={members.isSuccess ? members.data : []}
            roles={roles}
            isBusy={isBusy}
            {...stateOf(members)}
            onAssign={(member, role) => void run(assign, member, role)}
            onWithdraw={(member, role) => void run(withdraw, member, role)} />
    );
};
