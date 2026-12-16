// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Button } from '@cratis/components/Common';
import { Column, DataTableCore } from '@cratis/components/DataTables';
import { Tag } from '@cratis/components/Display';
import { useState } from 'react';
import { labels } from '../labels.js';
import { MemberFields } from '../MemberFields.js';
import { describeMember, emptyMember, isCompleteMember, MemberInput } from '../MemberInput.js';
import { RoleSelect } from '../RoleSelect.js';
import { LoadState, statusOf } from '../status.js';

/**
 * A member as the members view shows it.
 */
export interface MemberRow {
    /** The member. */
    member: MemberInput;

    /** The roles assigned to the member directly. */
    roles: readonly string[];

    /** The roles that are effective for the member. */
    effectiveRoles: readonly string[];

    /** The name the member is shown by, when one was recorded. */
    name?: string;

    /** The email address of the member, when one was recorded. */
    email?: string;
}

/**
 * Props for {@link MembersView}.
 */
export interface MembersViewProps extends LoadState {
    /** The members of the tenant. */
    members: readonly MemberRow[];

    /** The roles that can be assigned. */
    roles: readonly string[];

    /** Whether a change is being made. */
    isBusy?: boolean;

    /** Called to assign a role to a member. */
    onAssign: (member: MemberInput, role: string) => void;

    /** Called to withdraw a role from a member. */
    onWithdraw: (member: MemberInput, role: string) => void;
}

/**
 * Shows the members of a tenant with their roles, and assigns and withdraws roles.
 */
export const MembersView = ({ members, roles, isBusy, onAssign, onWithdraw, ...state }: MembersViewProps) => {
    const [member, setMember] = useState<MemberInput>(emptyMember);
    const [role, setRole] = useState('');

    return (
        <section className='access-control-page' aria-labelledby='access-control-members-title'>
            <h2 id='access-control-members-title' className='access-control-page__title'>{labels.members.title}</h2>
            <form className='access-control-form' onSubmit={event => event.preventDefault()}>
                <MemberFields value={member} onChange={setMember} />
                <RoleSelect roles={roles} value={role} onChange={setRole} label={labels.common.role} placeholder={labels.common.chooseRole} />
                <Button
                    label={labels.common.assign}
                    disabled={isBusy || !isCompleteMember(member) || role.length === 0}
                    onClick={() => onAssign(member, role)} />
            </form>
            <DataTableCore<MemberRow>
                data={[...members]}
                dataKey='member.subject'
                status={statusOf(state)}
                emptyMessage={labels.members.empty}
                loadingMessage={labels.common.loading}
                failureMessage={labels.common.failed}
                unauthorizedMessage={labels.common.unauthorized}>
                <Column<MemberRow> header={labels.members.member} body={row => (
                    <span className='access-control-member'>
                        {row.name ? <strong>{row.name}</strong> : null}
                        {row.name ? ' ' : null}
                        <span>{row.name ? `(${describeMember(row.member)})` : describeMember(row.member)}</span>
                        {row.email ? <span className='access-control-member__email'> {row.email}</span> : null}
                    </span>
                )} />
                <Column<MemberRow>
                    header={labels.members.direct}
                    body={row => (
                        <span className='access-control-roles'>
                            {row.roles.map(held => (
                                <Button
                                    key={held}
                                    variant='outline'
                                    size='small'
                                    label={held}
                                    aria-label={`${labels.common.withdraw} ${held} from ${describeMember(row.member)}`}
                                    disabled={isBusy}
                                    onClick={() => onWithdraw(row.member, held)} />
                            ))}
                        </span>
                    )} />
                <Column<MemberRow>
                    header={labels.members.effective}
                    body={row => <span className='access-control-roles'>{row.effectiveRoles.map(held => <Tag key={held} value={held} />)}</span>} />
            </DataTableCore>
        </section>
    );
};
