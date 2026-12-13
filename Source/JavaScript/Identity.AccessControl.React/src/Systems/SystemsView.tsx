// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Button, TextInput } from '@cratis/components/Common';
import { Column, DataTableCore } from '@cratis/components/DataTables';
import { useState } from 'react';
import { labels } from '../labels.js';
import { RoleSelect } from '../RoleSelect.js';
import { LoadState, statusOf } from '../status.js';

/**
 * The roles of machine callers as the systems view shows them.
 */
export interface SystemRow {
    /** The client; empty for every machine caller. */
    client: string;

    /** The roles held. */
    roles: readonly string[];
}

/**
 * Props for {@link SystemsView}.
 */
export interface SystemsViewProps extends LoadState {
    /** The roles machine callers hold. */
    systems: readonly SystemRow[];

    /** The roles that can be assigned. */
    roles: readonly string[];

    /** Whether a change is being made. */
    isBusy?: boolean;

    /** Called to assign a role; an empty client is every machine caller. */
    onAssign: (client: string, role: string) => void;

    /** Called to withdraw a role; an empty client is every machine caller. */
    onWithdraw: (client: string, role: string) => void;
}

/**
 * Shows the roles of machine callers, and assigns and withdraws them. For the operator.
 */
export const SystemsView = ({ systems, roles, isBusy, onAssign, onWithdraw, ...state }: SystemsViewProps) => {
    const [client, setClient] = useState('');
    const [role, setRole] = useState('');
    const nameOf = (row: SystemRow) => row.client.length === 0 ? labels.systems.everyCaller : row.client;

    return (
        <section className='access-control-page' aria-labelledby='access-control-systems-title'>
            <h2 id='access-control-systems-title' className='access-control-page__title'>{labels.systems.title}</h2>
            <p>{labels.systems.description}</p>
            <form className='access-control-form' onSubmit={event => event.preventDefault()}>
                <label className='access-control-field'>
                    <span>{labels.systems.client}</span>
                    <TextInput aria-label={labels.systems.client} value={client} onChange={setClient} autoComplete='off' />
                </label>
                <RoleSelect roles={roles} value={role} onChange={setRole} label={labels.common.role} placeholder={labels.common.chooseRole} />
                <Button label={labels.common.assign} disabled={isBusy || role.length === 0} onClick={() => onAssign(client.trim(), role)} />
            </form>
            <DataTableCore<SystemRow>
                data={[...systems]}
                dataKey='client'
                status={statusOf(state)}
                emptyMessage={labels.systems.empty}
                loadingMessage={labels.common.loading}
                failureMessage={labels.common.failed}
                unauthorizedMessage={labels.common.unauthorized}>
                <Column<SystemRow> header={labels.systems.client} body={nameOf} />
                <Column<SystemRow>
                    header={labels.common.role}
                    body={row => (
                        <span className='access-control-roles'>
                            {row.roles.map(held => (
                                <Button key={held} variant='outline' size='small' label={held} aria-label={`${labels.common.withdraw} ${held} from ${nameOf(row)}`} disabled={isBusy} onClick={() => onWithdraw(row.client, held)} />
                            ))}
                        </span>
                    )} />
            </DataTableCore>
        </section>
    );
};
