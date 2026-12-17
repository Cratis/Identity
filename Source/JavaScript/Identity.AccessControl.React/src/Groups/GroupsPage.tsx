// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import {
    AddMemberToGroup,
    AssignRoleToGroup,
    DefineGroup,
    GroupsOf,
    RemoveGroup,
    RemoveMemberFromGroup,
    WithdrawRoleFromGroup
} from '@cratis/identity.access-control/Groups';
import { useState } from 'react';
import { AccessControlProps, productOf } from '../AccessControlProps.js';
import { memberOf } from '../memberOf.js';
import { stateOf } from '../status.js';
import { useAssignableRoles } from '../useAssignableRoles.js';
import { GroupRow, GroupsView } from './GroupsView.js';

/**
 * The groups of a tenant: who is in them and which roles they hold.
 */
export const GroupsPage = ({ product, tenant }: AccessControlProps) => {
    const id = productOf(product);
    const [groups, refresh] = GroupsOf.use({ product: id, tenant });
    const roles = useAssignableRoles(product, tenant);
    const [define] = DefineGroup.use();
    const [remove] = RemoveGroup.use();
    const [addMember] = AddMemberToGroup.use();
    const [removeMember] = RemoveMemberFromGroup.use();
    const [assign] = AssignRoleToGroup.use();
    const [withdraw] = WithdrawRoleFromGroup.use();
    const [isBusy, setIsBusy] = useState(false);

    const run = async (prepare: () => { execute: () => Promise<{ isSuccess: boolean }> }) => {
        setIsBusy(true);
        try {
            if ((await prepare().execute()).isSuccess) {
                await refresh();
            }
        } finally {
            setIsBusy(false);
        }
    };

    const groupOf = (row: GroupRow) => Guid.parse(row.group);

    return (
        <GroupsView
            groups={groups.isSuccess ? groups.data.map(group => ({ ...group, group: group.group.toString() })) : []}
            roles={roles}
            isBusy={isBusy}
            {...stateOf(groups)}
            onDefine={name => void run(() => Object.assign(define, { product: id, tenant, group: Guid.create(), name }))}
            onRemove={group => void run(() => Object.assign(remove, { product: id, tenant, group: groupOf(group) }))}
            onAddMember={(group, member) => void run(() => Object.assign(addMember, { product: id, tenant, group: groupOf(group), member: memberOf(member) }))}
            onRemoveMember={(group, member) => void run(() => Object.assign(removeMember, { product: id, tenant, group: groupOf(group), member: memberOf(member) }))}
            onAssign={(group, role) => void run(() => Object.assign(assign, { product: id, tenant, group: groupOf(group), role }))}
            onWithdraw={(group, role) => void run(() => Object.assign(withdraw, { product: id, tenant, group: groupOf(group), role }))} />
    );
};
