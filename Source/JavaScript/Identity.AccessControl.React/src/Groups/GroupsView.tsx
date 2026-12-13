// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Button, TextInput } from '@cratis/components/Common';
import { Message, Tag } from '@cratis/components/Display';
import { useState } from 'react';
import { labels } from '../labels.js';
import { MemberFields } from '../MemberFields.js';
import { describeMember, emptyMember, isCompleteMember, MemberInput } from '../MemberInput.js';
import { RoleSelect } from '../RoleSelect.js';
import { LoadState } from '../status.js';

/**
 * A group as the groups view shows it.
 */
export interface GroupRow {
    /** The identifier of the group. */
    group: string;

    /** The name of the group. */
    name: string;

    /** The members of the group. */
    members: readonly MemberInput[];

    /** The roles the group holds. */
    roles: readonly string[];
}

/**
 * Props for {@link GroupsView}.
 */
export interface GroupsViewProps extends LoadState {
    /** The groups of the tenant. */
    groups: readonly GroupRow[];

    /** The roles that can be assigned. */
    roles: readonly string[];

    /** Whether a change is being made. */
    isBusy?: boolean;

    /** Called to define a group with a name. */
    onDefine: (name: string) => void;

    /** Called to remove a group. */
    onRemove: (group: GroupRow) => void;

    /** Called to add a member to a group. */
    onAddMember: (group: GroupRow, member: MemberInput) => void;

    /** Called to remove a member from a group. */
    onRemoveMember: (group: GroupRow, member: MemberInput) => void;

    /** Called to assign a role to a group. */
    onAssign: (group: GroupRow, role: string) => void;

    /** Called to withdraw a role from a group. */
    onWithdraw: (group: GroupRow, role: string) => void;
}

const GroupCard = ({ group, roles, isBusy, onRemove, onAddMember, onRemoveMember, onAssign, onWithdraw }: { group: GroupRow } & Omit<GroupsViewProps, 'groups' | 'onDefine'>) => {
    const [member, setMember] = useState<MemberInput>(emptyMember);
    const [role, setRole] = useState('');

    return (
        <article className='access-control-group' aria-label={group.name}>
            <header className='access-control-group__header'>
                <strong>{group.name}</strong>
                <Button variant='ghost' tone='critical' size='small' label={labels.common.remove} aria-label={`${labels.common.remove} ${group.name}`} disabled={isBusy} onClick={() => onRemove(group)} />
            </header>
            <div>
                <span>{labels.groups.roles}: </span>
                <span className='access-control-roles'>
                    {group.roles.map(held => (
                        <Button key={held} variant='outline' size='small' label={held} aria-label={`${labels.common.withdraw} ${held} from ${group.name}`} disabled={isBusy} onClick={() => onWithdraw(group, held)} />
                    ))}
                </span>
            </div>
            <form className='access-control-form' onSubmit={event => event.preventDefault()}>
                <RoleSelect roles={roles} value={role} onChange={setRole} label={labels.common.role} placeholder={labels.common.chooseRole} />
                <Button label={labels.common.assign} aria-label={`${labels.common.assign} to ${group.name}`} disabled={isBusy || role.length === 0} onClick={() => onAssign(group, role)} />
            </form>
            <div>
                <span>{labels.groups.members}: </span>
                <span className='access-control-roles'>
                    {group.members.map(held => (
                        <Tag key={`${held.identityProvider}/${held.subject}`} value={describeMember(held)} />
                    ))}
                </span>
                {group.members.map(held => (
                    <Button key={`${held.identityProvider}/${held.subject}`} variant='ghost' size='small' label={`${labels.common.remove} ${describeMember(held)}`} disabled={isBusy} onClick={() => onRemoveMember(group, held)} />
                ))}
            </div>
            <form className='access-control-form' onSubmit={event => event.preventDefault()}>
                <MemberFields value={member} onChange={setMember} />
                <Button label={labels.groups.addMember} aria-label={`${labels.groups.addMember} to ${group.name}`} disabled={isBusy || !isCompleteMember(member)} onClick={() => onAddMember(group, member)} />
            </form>
        </article>
    );
};

/**
 * Shows the groups of a tenant, and defines, removes and changes them.
 */
export const GroupsView = ({ groups, onDefine, isLoading, isUnauthorized, hasFailed, ...actions }: GroupsViewProps) => {
    const [name, setName] = useState('');

    return (
        <section className='access-control-page' aria-labelledby='access-control-groups-title'>
            <h2 id='access-control-groups-title' className='access-control-page__title'>{labels.groups.title}</h2>
            <form className='access-control-form' onSubmit={event => event.preventDefault()}>
                <label className='access-control-field'>
                    <span>{labels.groups.name}</span>
                    <TextInput aria-label={labels.groups.name} value={name} onChange={setName} autoComplete='off' />
                </label>
                <Button label={labels.groups.define} disabled={actions.isBusy || name.trim().length === 0} onClick={() => { onDefine(name.trim()); setName(''); }} />
            </form>
            {isUnauthorized && <Message severity='warn'>{labels.common.unauthorized}</Message>}
            {hasFailed && <Message severity='error'>{labels.common.failed}</Message>}
            {isLoading && <p role='status'>{labels.common.loading}</p>}
            {!isLoading && !isUnauthorized && !hasFailed && groups.length === 0 && <p>{labels.groups.empty}</p>}
            {groups.map(group => <GroupCard key={group.group} group={group} {...actions} />)}
        </section>
    );
};
